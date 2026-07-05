namespace Plane.Core;

/// <summary>Connection settings for the Plane API, resolved once at startup.</summary>
public sealed record PlaneOptions
{
    public required string ApiKey { get; init; }
    public required string BaseUrl { get; init; }
    public required string Workspace { get; init; }
    public required string ProjectId { get; init; }
}
