using be_rallyhubv2.application.common;

namespace be_rallyhubv2.application.features.identity;

public static class Query
{
    public sealed record GetMe: IQuery<Response.UserInfo>;
}