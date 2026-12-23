using System.Text.RegularExpressions;
using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.services;
using be_rallyhubv2.tests.unit.behaviors;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.tests.unit.features.identity;

public class RegisterTests
{
    private const string Password = "caulong123";

    private readonly FakeUserRepository _users = new();
    private readonly FakeRoleRepository _roles = new();
    private readonly FakeVerificationCodeStore _store = new();
    private readonly CapturingEmailSender _emails = new();
    private readonly PostCommitActionQueue _queue = new(new ListLogger<PostCommitActionQueue>());

    private readonly Pbkdf2PasswordHasher _hasher = new(Options.Create(
        new PasswordHashingOptions { Pepper = "test-pepper-test-pepper", Iterations = 10_000 }));

    private Task<Result> RegisterAsync(string email, string fullName = "Nguyễn Văn An")
    {
        var sender = new VerificationCodeSender(_queue, new FakeTokenService(), _store, _emails);
        var handler = new RegisterHandler(_users, _hasher, sender, _store, _roles);

        return handler.Handle(new RegisterCommand(email, Password, fullName), default);
    }

    public static TheoryData<string, string, string, string, string> InvalidInputs => new()
    {
        { "", Password, "An", "Email", "Identity.EmailRequired" },
        { "an@", Password, "An", "Email", "Identity.EmailInvalid" },
        { new string('a', 311) + "@gmail.com", Password, "An", "Email", "Identity.EmailInvalid" },
        { "an@gmail.com", "", "An", "Password", "Identity.PasswordRequired" },
        { "an@gmail.com", Password, "   ", "FullName", "Identity.FullNameInvalid" },
        { "an@gmail.com", Password, new string('a', 151), "FullName", "Identity.FullNameInvalid" }
    };

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T01")]
    [MemberData(nameof(InvalidInputs))]
    public void Invalid_input_reports_exactly_one_error_on_the_field(
        string email, string password, string fullName, string property, string code)
    {
        var result = new RegisterValidator().Validate(new RegisterCommand(email, password, fullName));

        var error = Assert.Single(result.Errors);
        Assert.Equal((property, code), (error.PropertyName, error.ErrorCode));
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T02")]
    [InlineData("cau1")]
    [InlineData("12345678")]
    [InlineData("abcdefgh")]
    [InlineData("đđđđđđđ1")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa1")]
    public void Weak_password_is_rejected(string password)
    {
        var result = new RegisterValidator().Validate(new RegisterCommand("an@gmail.com", password, "An"));

        Assert.Equal("Identity.PasswordWeak", Assert.Single(result.Errors).ErrorCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T02")]
    public void Valid_boundaries_pass_validation()
    {
        var validator = new RegisterValidator();

        Assert.True(validator.Validate(new RegisterCommand("an@gmail.com", "caulong1", "An")).IsValid);
        Assert.True(validator.Validate(new RegisterCommand("an@gmail.com", new string('a', 127) + "1", "An")).IsValid);
        Assert.True(validator.Validate(new RegisterCommand(" An@Gmail.com ", "caulong1", "  An  ")).IsValid);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T03")]
    public async Task New_email_creates_an_unverified_customer_with_normalized_data()
    {
        var result = await RegisterAsync(" An@Gmail.com ", "  Nguyễn Văn An  ");

        Assert.True(result.IsSuccess);
        var user = Assert.Single(_users.Added);
        Assert.Equal("an@gmail.com", user.Email);
        Assert.Equal(UserStatus.NotVerified, user.Status);
        Assert.NotEqual(Password, user.PasswordHash);
        Assert.True(_hasher.Verify(Password, user.PasswordHash!));
        Assert.Equal("Nguyễn Văn An", user.Profile!.FullName);
        Assert.Equal(_roles.Customer.Id, Assert.Single(user.UserRoles).RoleId);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T04")]
    [InlineData(UserStatus.NotVerified, true, "Identity.EmailTaken")]
    [InlineData(UserStatus.Verified, true, "Identity.EmailTaken")]
    [InlineData(UserStatus.Verified, false, "Identity.EmailTaken")] // tài khoản Google, không có mật khẩu
    [InlineData(UserStatus.Banned, true, "Identity.RegistrationBanned")]
    public async Task Existing_account_is_rejected_without_writing_anything(UserStatus status, bool hasPassword, string code)
    {
        _users.Existing.Add(new User { Email = "an@gmail.com", Status = status, PasswordHash = hasPassword ? "x" : null });

        var result = await RegisterAsync("an@gmail.com");
        await _queue.RunAllAsync(default);

        Assert.Equal(code, Assert.Single(result.Errors).Code);
        Assert.Empty(_users.Added);
        Assert.Empty(_store.Issued);
        Assert.Empty(_emails.Sent);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T05")]
    public async Task Unavailable_store_stops_before_any_account_check()
    {
        _store.Down = true;
        _users.Existing.Add(new User { Email = "an@gmail.com" });

        await Assert.ThrowsAsync<VerificationStoreUnavailableException>(() => RegisterAsync("an@gmail.com"));
        await _queue.RunAllAsync(default);

        Assert.Equal(0, _users.EmailLookups);
        Assert.Empty(_users.Added);
        Assert.Empty(_emails.Sent);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T06")]
    public async Task Code_is_stored_and_emailed_only_when_the_queue_runs()
    {
        await RegisterAsync(" An@Gmail.com ");
        Assert.Empty(_store.Issued);
        Assert.Empty(_emails.Sent);

        await _queue.RunAllAsync(default);

        var email = Assert.Single(_emails.Sent);
        Assert.Equal("an@gmail.com", email.To);
        Assert.Equal("Mã xác thực tài khoản RallyHub", email.Subject);
        Assert.Contains("15 phút", email.HtmlBody);
        var code = Regex.Match(email.HtmlBody, @"(?<![#\d])\d{6}(?!\d)").Value;
        Assert.Equal(("an@gmail.com", $"hash(an@gmail.com:{code})"), Assert.Single(_store.Issued));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T06")]
    public async Task Failed_email_does_not_throw_and_still_counts_as_a_send()
    {
        _emails.Fail = true;
        await RegisterAsync("an@gmail.com");

        await _queue.RunAllAsync(default);

        Assert.Single(_store.Issued);
    }
}
