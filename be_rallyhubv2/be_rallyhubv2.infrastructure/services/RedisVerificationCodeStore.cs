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
          end                                                                                                                                       
          return 'Issued'                                                                                                                           
          """;

    public async Task<IssueOutcome> IssueAsync(string email, string codeHash, CancellationToken cancellationToken)
    {
        RedisKey[] keys = [$"rallyhub:verify:{email}"];
        RedisValue[] args =
        [
            timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),//agr1
            codeHash,//agr2
            VerificationCodeSender.ResendIntervalMs,//agr3
            VerificationCodeSender.MaxSends,//agr4
            VerificationCodeSender.SendWindowMs//agr5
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