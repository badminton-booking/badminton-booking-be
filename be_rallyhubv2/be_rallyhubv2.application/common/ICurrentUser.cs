namespace be_rallyhubv2.application.common;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
}