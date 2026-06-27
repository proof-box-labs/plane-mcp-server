using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;

namespace Plane.Core;

[McpServerResourceType, Description("Resources for managing work items in Plane.")]
public class PlaneResources
{
    [McpServerResource(UriTemplate = "plane://states", Name = "All States", MimeType = "application/json")]
    public static async Task<string> GetAllStates(PlaneApiService svc, ILogger<PlaneResources> logger)
    {
        logger.LogDebug("Resource: plane://states requested");
        var json = await svc.GetProjectStatesAsync();
        var states = JsonDocument.Parse(json)
            .RootElement.GetProperty("results")
            .EnumerateArray()
            .Select(s => new
            {
                id = s.GetProperty("id").GetString(),
                name = s.GetProperty("name").GetString(),
                color = s.TryGetProperty("color", out var c) ? c.GetString() : null,
            })
            .ToList();
        logger.LogDebug("Resource: plane://states returned {Count} states", states.Count);
        return JsonSerializer.Serialize(states);
    }

    [McpServerResource(UriTemplate = "plane://work-items", Name = "All Work Items", MimeType = "application/json")]
    public static async Task<string> GetAllWorkItems(PlaneApiService svc, ILogger<PlaneResources> logger)
    {
        logger.LogDebug("Resource: plane://work-items requested");
        var json = await svc.GetWorkItemsAsync();
        var items = JsonDocument.Parse(json)
            .RootElement.GetProperty("results")
            .EnumerateArray()
            .Select(i => new
            {
                id = i.GetProperty("id").GetString(),
                name = i.GetProperty("name").GetString(),
                state = i.GetProperty("state").GetString(),
                description = i.TryGetProperty("description_stripped", out var d) ? d.GetString() : null,
            })
            .ToList();
        logger.LogDebug("Resource: plane://work-items returned {Count} items", items.Count);
        return JsonSerializer.Serialize(items);
    }

    [McpServerResource(UriTemplate = "plane://work-items/{id}", Name = "Work Item by ID", MimeType = "application/json")]
    public static async Task<string> GetWorkItemById(PlaneApiService svc, ILogger<PlaneResources> logger, string id)
    {
        logger.LogDebug("Resource: plane://work-items/{Id} requested", id);
        var json = await svc.GetWorkItemByIdAsync(id);
        var i = JsonDocument.Parse(json).RootElement;
        var shaped = new
        {
            id = i.GetProperty("id").GetString(),
            name = i.GetProperty("name").GetString(),
            state = i.GetProperty("state").GetString(),
            description = i.TryGetProperty("description_stripped", out var d) ? d.GetString() : null,
        };
        return JsonSerializer.Serialize(shaped);
    }
}
