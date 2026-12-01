using be_rallyhubv2.infrastructure.authentication;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.tests.unit.infrastructure;

public class GoogleTokenVerifierTests
{
    private static GoogleTokenVerifier Create(string clientId)
        => new(Options.Create(new GoogleOptions { ClientId = clientId }), NullLogger<GoogleTokenVerifier>.Instance);

    [Fact]
    public async Task Without_a_client_id_google_sign_in_is_disabled()
        => Assert.Null(await Create("").VerifyAsync("anything", default));

    [Fact]
    public async Task A_garbage_token_is_rejected()
        => Assert.Null(await Create("test.apps.googleusercontent.com").VerifyAsync("not-a-token", default));
}