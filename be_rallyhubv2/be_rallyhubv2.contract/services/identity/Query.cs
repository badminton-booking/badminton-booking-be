using be_rallyhubv2.contract.abstractions.messages;

namespace be_rallyhubv2.contract.services.identity;

public static class Query
{
    public sealed record GetMe: IQuery<Response.UserInfo>;
}