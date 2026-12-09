namespace be_rallyhubv2.application.common;

public interface ICacheable
{
    public string CacheKey { get; }
    public int CacheMinutes { get; }
}