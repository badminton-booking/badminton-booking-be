using be_rallyhubv2.application.common;

namespace be_rallyhubv2.application.features.platform;

public static class PlatformErrors
{
    public static readonly Error SearchTooLong = Error.Validation("Platform.SearchTooLong");
    public static readonly Error ValueRequired = Error.Validation("Platform.ValueRequired");
    
    public static readonly Error ConfigNotFound = Error.NotFound("Platform.ConfigNotFound");
    public static readonly Error ValueOutOfRange = Error.Validation("Platform.ValueOutOfRange");
    
}