using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using Org.BouncyCastle.Cms;
using StackExchange.Redis;

namespace be_rallyhubv2.infrastructure.services;

public sealed class RedisVerificationCodeStore(IConnectionMultiplexer redis, RedisGuard guard, TimeProvider timeProvider) : IVerificationCodeStore
{
    private const string IssueScript = """                                                                                                        
          local key, now = KEYS[1], tonumber(ARGV[1])                                                                                               
                                                                                                                                                    
          local first = tonumber(redis.call('HGET', key, 'first'))                                                                                  
          if first and now - first >= tonumber(ARGV[5]) then                                                                                        
              redis.call('DEL', key)                                                                                                                
              first = nil                                                                                                                           
          end                                                                                                                                       
                                                                                                                                                    
          local last = tonumber(redis.call('HGET', key, 'last'))                                                                                    
          if last and now - last < tonumber(ARGV[3]) then return 'TooSoon' end                                                                      
                                                                                                                                                    
          local count = tonumber(redis.call('HGET', key, 'count')) or 0                                                                             
          if count >= tonumber(ARGV[4]) then return 'TooMany' end                                                                                   
                                                                                                                                                    
          redis.call('HSET', key, 'hash', ARGV[2], 'sentAt', now, 'attempts', 0,                                                                    
                     'state', 'active', 'last', now, 'count', count + 1)                                                                            
          if not first then                                                                                                                         
              redis.call('HSET', key, 'first', now)                                                                                                    
              redis.call('PEXPIRE', key, ARGV[5])                                                                                                   
          elseif redis.call('PTTL', key) < tonumber(ARGV[6]) then
              -- Cửa sổ 24 giờ sắp hết: giữ key đủ hạn của mã vừa gửi
              redis.call('PEXPIRE', key, ARGV[6])
          end                                                                                                                                       
          return 'Issued'                                                                                                                           
          """;

    private const string AttemptScript = """                                                                                                                              
          local key, now = KEYS[1], tonumber(ARGV[1])                                                                                                                       
                                                                                                                                                                            
          if redis.call('EXISTS', key) == 0 then return 'NoCode' end                                                                                                        
                                                                                                                                                                            
          local state = redis.call('HGET', key, 'state')                                                                                                                    
          if state == 'used' then return 'AlreadyUsed' end                                                                                                                  
                                                                                                                                                                            
          if ARGV[3] ~= '1' or redis.call('HGET', key, 'hash') ~= ARGV[2] then                                                                                              
              if redis.call('HINCRBY', key, 'attempts', 1) >= tonumber(ARGV[4]) then                                                                                        
                  redis.call('HSET', key, 'state', 'cancelled')                                                                                                             
              end                                                                                                                                                           
              return 'Wrong'                                                                                                                                                
          end                                                                                                                                                               
                                                                                                                                                                            
          if state == 'cancelled' or now - tonumber(redis.call('HGET', key, 'sentAt')) > tonumber(ARGV[5]) then                                                             
              return 'Expired'                                                                                                                                              
          end                                                                                                                                                               
                                                                                                                                                                            
          redis.call('HSET', key, 'state', 'used')                                                                                                                          
          return 'Verified'                                                                                                                                                 
          """;

    // Reset phải so mã trước khi xét trạng thái đã dùng (R10).
    private const string AttemptResetScript = """
        local key, now = KEYS[1], tonumber(ARGV[1])
        if redis.call('EXISTS', key) == 0 then return 'NoCode' end

        if redis.call('HGET', key, 'hash') ~= ARGV[2] then
            if redis.call('HINCRBY', key, 'attempts', 1) >= tonumber(ARGV[3]) then
                redis.call('HSET', key, 'state', 'cancelled')
            end
            return 'Wrong'
        end

        local state = redis.call('HGET', key, 'state')
        if state == 'used' then return 'AlreadyUsed' end
        if state == 'cancelled' or now - tonumber(redis.call('HGET', key, 'sentAt')) > tonumber(ARGV[4]) then
            return 'Expired'
        end

        redis.call('HSET', key, 'state', 'used')
        return 'Verified'
        """;

    public Task<IssueOutcome> IssueAsync(string email, string codeHash, CancellationToken cancellationToken)
        => IssueByKeyAsync($"rallyhub:verify:{email}", codeHash, cancellationToken);

    public Task<IssueOutcome> IssueResetAsync(string email, string codeHash, CancellationToken cancellationToken)
        => IssueByKeyAsync($"rallyhub:reset:{email}", codeHash, cancellationToken);

    private async Task<IssueOutcome> IssueByKeyAsync(RedisKey key, string codeHash, CancellationToken cancellationToken)
    {
        RedisKey[] keys = [key];
        RedisValue[] args =
        [
            timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),//agr1
            codeHash,//agr2
            VerificationCodeSender.ResendIntervalMs,//agr3
            VerificationCodeSender.MaxSends,//agr4
            VerificationCodeSender.SendWindowMs,//agr5
            VerificationCodeSender.CodeLifetimeMs//agr6
        ];

        try
        {
            var result = await guard.ExecuteAsync(
                x => redis.GetDatabase().ScriptEvaluateAsync(IssueScript, keys, args), cancellationToken);

            return (string?)result == "Issued" ? IssueOutcome.Issued : IssueOutcome.Denied;
        }
        catch (RedisUnavailableException e)
        {
            throw new VerificationStoreUnavailableException("Redis is unavailable", e);
        }
    }

    public async Task<CodeAttemptOutcome> AttemptAsync(string email, string codeHash, bool passwordOk, CancellationToken cancellationToken)
    {
        RedisKey[] keys = [$"rallyhub:verify:{email}"];
        RedisValue[] args =
        [
            timeProvider.GetUtcNow().ToUnixTimeMilliseconds(), // ARGV[1]                                                                                                  
              codeHash,                                          // ARGV[2]                                                                                                  
              passwordOk,                                        // ARGV[3]: '1' hoặc '0'                                                                                    
              VerificationCodeSender.MaxAttempts,                // ARGV[4]                                                                                                  
              VerificationCodeSender.CodeLifetimeMs              // ARGV[5]                                                                                                  
        ];

        try
        {
            var result = await guard.ExecuteAsync(
                x => redis.GetDatabase().ScriptEvaluateAsync(AttemptScript, keys, args), cancellationToken);

            return Enum.Parse<CodeAttemptOutcome>((string)result!);
        }
        catch (RedisUnavailableException e)
        {
            throw new VerificationStoreUnavailableException("Redis is unavailable", e);
        }
    }

    public async Task<CodeAttemptOutcome> AttemptResetAsync(string email, string codeHash,
        CancellationToken cancellationToken)
    {
        RedisKey[] keys = [$"rallyhub:reset:{email}"];
        RedisValue[] args =
        [
            timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),
            codeHash,
            VerificationCodeSender.MaxAttempts,
            VerificationCodeSender.CodeLifetimeMs
        ];

        try
        {
            var result = await guard.ExecuteAsync(
                x => redis.GetDatabase().ScriptEvaluateAsync(AttemptResetScript, keys, args), cancellationToken);
            return Enum.Parse<CodeAttemptOutcome>((string)result!);
        }
        catch (RedisUnavailableException e)
        {
            throw new VerificationStoreUnavailableException("Redis is unavailable", e);
        }
    }

    public async Task EnsureAvailableAsync(CancellationToken cancellationToken)
    {
        try
        {
            await guard.ExecuteAsync(x => redis.GetDatabase().PingAsync(), cancellationToken);
        }
        catch (RedisUnavailableException ex)
        {
            throw new VerificationStoreUnavailableException("Verification code store is unavailable", ex);
        }

    }

}
