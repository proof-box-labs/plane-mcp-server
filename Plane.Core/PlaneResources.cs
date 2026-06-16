using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Plane.Core;

[McpServerResourceType, Description("Resources for interacting with work items in Plane.")]
public static class PlaneResources
{
    [McpServerResource(UriTemplate = "plane://states", Name = "All States", MimeType = "application/json")]
    public static async Task<string> GetAllStates(PlaneApiService svc)
        => await svc.GetProjectStatesAsync();

    [McpServerResource(UriTemplate = "plane://work-items", Name = "All Work Items", MimeType = "application/json")]
    public static async Task<string> GetAllWorkItems(PlaneApiService svc)
        => await svc.GetWorkItemsAsync();

    [McpServerResource(UriTemplate = "plane://work-items/{id}", Name = "Work Item by ID", MimeType = "application/json")]
    public static async Task<string> GetWorkItemById(PlaneApiService svc, string id)
        => await svc.GetWorkItemByIdAsync(id);
}