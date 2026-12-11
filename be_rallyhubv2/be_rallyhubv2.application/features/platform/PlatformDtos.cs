using System.Text.Json;

namespace be_rallyhubv2.application.features.platform;

public sealed record UpdatePlatformConfigRequest(int? Value);

public sealed record PlatformConfigResponse(string Key, JsonElement Value, DateTimeOffset UpdatedAt);