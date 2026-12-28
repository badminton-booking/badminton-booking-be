using System.Security.Cryptography;
using be_rallyhubv2.application.common;

namespace be_rallyhubv2.application.features.identity;

public sealed class VerificationCodeSender(IPostCommitActionQueue queue, ITokenService tokenService, IVerificationCodeStore store, IEmailSender emailSender)
{

    public const int ResendIntervalMs = 60_000;
    public const int MaxSends = 10;
    public const int SendWindowMs = 86_400_000; //24h
    public const int MaxAttempts = 5;
    public const int CodeLifetimeMs = 900_000;

    public void SendAfterCommit(string email)
    {
        queue.Enqueue(async ct =>
        {
            var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");

            var codeHash = tokenService.HashToken($"{email}:{code}");

            var outcome = await store.IssueAsync(email, codeHash, ct);
            if (outcome != IssueOutcome.Issued)
                return;

            await emailSender.SendAsync(BuildEmail(email, code), ct);
        });
    }

    public async Task<IssueOutcome> ResendAsync(string email, CancellationToken cancellationToken)
    {
        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");

        var codeHash = tokenService.HashToken($"{email}:{code}");

        var outcome = await store.IssueAsync(email, codeHash, cancellationToken);

        if (outcome == IssueOutcome.Issued)
            queue.Enqueue(ct => emailSender.SendAsync(BuildEmail(email, code), ct));

        return outcome;

    }

    private static EmailMessage BuildEmail(string email, string code) => new(
        email,
        "Mã xác thực tài khoản RallyHub",
        $"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f4f4f4;padding:40px 16px;font-family:Helvetica,Arial,sans-serif;">
          <tr><td align="center">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:480px;background:#fff;border:1px solid #e5e5e5;">
              <tr><td align="center" style="background:#000;padding:24px;color:#fff;font-size:18px;font-weight:bold;letter-spacing:6px;">
                RALLYHUB
              </td></tr>
              <tr><td style="padding:40px 32px;color:#111;">
                <h1 style="margin:0 0 16px;font-size:22px;font-weight:600;">Xác thực email của bạn</h1>
                <p style="margin:0 0 28px;font-size:15px;line-height:1.6;color:#555;">Chào bạn, hãy nhập mã dưới đây để hoàn tất đăng ký tài khoản.</p>
                <div style="border:1px solid #000;padding:20px;text-align:center;font-size:34px;font-weight:bold;letter-spacing:12px;">{code}</div>
                <p style="margin:16px 0 0;font-size:13px;text-align:center;color:#777;">Mã có hiệu lực trong 15 phút.</p>
              </td></tr>
              <tr><td style="padding:20px 32px;border-top:1px solid #e5e5e5;font-size:12px;line-height:1.6;color:#999;">
                Nếu bạn không yêu cầu mã này, hãy bỏ qua email. Không chia sẻ mã với bất kỳ ai.
              </td></tr>
            </table>
          </td></tr>
        </table>
        """);

    public async Task<IssueOutcome> SendResetCodeAsync(string email, CancellationToken cancellationToken)
    {
        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
        var codeHash = tokenService.HashToken($"{email}:{code}");
        var outcome = await store.IssueResetAsync(email, codeHash, cancellationToken);

        if (outcome == IssueOutcome.Issued)
            queue.Enqueue(ct => emailSender.SendAsync(BuildResetEmail(email, code), ct));

        return outcome;
    }

    private static EmailMessage BuildResetEmail(string email, string code) => new(
        email,
        "Mã đặt lại mật khẩu RallyHub",
        $"""
        <div style="font-family:Helvetica,Arial,sans-serif;max-width:480px;margin:auto;padding:24px;">
          <h1 style="font-size:22px;">Đặt lại mật khẩu RallyHub</h1>
          <p>Nhập mã dưới đây để đặt lại mật khẩu của bạn.</p>
          <p style="font-size:34px;font-weight:bold;letter-spacing:8px;text-align:center;">{code}</p>
          <p>Mã có hiệu lực trong 15 phút.</p>
          <p>Nếu bạn không yêu cầu đặt lại mật khẩu, hãy bỏ qua email này. Không chia sẻ mã với bất kỳ ai.</p>
        </div>
        """);
    
}
