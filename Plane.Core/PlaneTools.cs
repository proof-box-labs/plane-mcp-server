using System.ComponentModel;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace Plane.Core;

[McpServerToolType, Description("Tools for interacting with work items in Plane.")]
public class PlaneTools
{
    [McpServerTool, Description("Create a new work item in Plane. Read the plane://states resource first to resolve the correct stateId.")]
    public static async Task<string> CreateWorkItem(
        PlaneApiService planeApiService,
        ILogger<PlaneTools> logger,
        [Description("The title or main headline for the work item - keep it brief.")] string name,
        [Description("The detailed description of the work to be done, where applicable include acceptance criteria.")] string description,
        [Description("The state ID from the plane://states resource.")] string stateId)
    {
        logger.LogInformation("Tool: CreateWorkItem called with Name={Name}, StateId={StateId}", name, stateId);
        try
        {
            var result = await planeApiService.CreateWorkItemAsync(name, description, stateId);
            logger.LogInformation("Tool: CreateWorkItem succeeded for Name={Name}", name);
            return result;
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Tool: CreateWorkItem HTTP error: {StatusCode}", ex.StatusCode);
            return $"API error: {ex.StatusCode} — {ex.Message}";
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tool: CreateWorkItem unexpected error");
            return $"Error: {ex.Message}";
        }
    }

    [McpServerTool, Description("Update a work item's name, description, or state.")]
    public static async Task<string> UpdateWorkItem(
        PlaneApiService svc,
        ILogger<PlaneTools> logger,
        [Description("Work item ID")] string id,
        [Description("New state ID from the plane://states resource (optional)")] string? stateId = null,
        [Description("New name (optional)")] string? name = null,
        [Description("New description (optional)")] string? description = null)
    {
        logger.LogInformation("Tool: UpdateWorkItem called for Id={Id}", id);
        try
        {
            var result = await svc.UpdateWorkItemAsync(id, stateId, name, description);
            logger.LogInformation("Tool: UpdateWorkItem succeeded for Id={Id}", id);
            return result;
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Tool: UpdateWorkItem HTTP error for Id={Id}: {StatusCode}", id, ex.StatusCode);
            return $"API error: {ex.StatusCode} — {ex.Message}";
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tool: UpdateWorkItem unexpected error for Id={Id}", id);
            return $"Error: {ex.Message}";
        }
    }

    [McpServerTool, Description("Delete a work item by its ID.")]
    public static async Task<string> DeleteWorkItem(
        PlaneApiService planeApiService,
        ILogger<PlaneTools> logger,
        [Description("The ID of the work item to delete.")] string id)
    {
        logger.LogInformation("Tool: DeleteWorkItem called for Id={Id}", id);
        try
        {
            await planeApiService.DeleteWorkItemAsync(id);
            logger.LogInformation("Tool: DeleteWorkItem succeeded for Id={Id}", id);
            return $"Work item {id} deleted successfully.";
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Tool: DeleteWorkItem HTTP error for Id={Id}: {StatusCode}", id, ex.StatusCode);
            return $"API error: {ex.StatusCode} — {ex.Message}";
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tool: DeleteWorkItem unexpected error for Id={Id}", id);
            return $"Error: {ex.Message}";
        }
    }
}
