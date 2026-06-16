using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Plane.Core;

[McpServerToolType, Description("Tools for interacting with work items in Plane.")]
public class PlaneTools
{
    [McpServerTool, Description("Create a new work item in Plane. Read the plane://states resource first to resolve the correct stateId.")]
    public static async Task<string> CreateWorkItem(
        PlaneApiService planeApiService,
        [Description("The title or main headline for the work item - keep it brief.")] string name,
        [Description("The detailed description of the work to be done, where applicable include acceptance criteria.")] string description,
        [Description("The state ID from the plane://states resource.")] string stateId)
    {
        try   { return await planeApiService.CreateWorkItemAsync(name, description, stateId); }
        catch (HttpRequestException ex) { return $"API error: {ex.StatusCode} — {ex.Message}"; }
        catch (Exception ex)            { return $"Error: {ex.Message}"; }
    }

    [McpServerTool, Description("Update a work item's name, description, or state.")]
    public static async Task<string> UpdateWorkItem(
        PlaneApiService svc,
        [Description("Work item ID")] string id,
        [Description("New state ID from the plane://states resource (optional)")] string? stateId = null,
        [Description("New name (optional)")] string? name = null,
        [Description("New description (optional)")] string? description = null)
    {
        try   { return await svc.UpdateWorkItemAsync(id, stateId, name, description); }
        catch (HttpRequestException ex) { return $"API error: {ex.StatusCode} — {ex.Message}"; }
        catch (Exception ex)            { return $"Error: {ex.Message}"; }
    }

    [McpServerTool, Description("Delete a work item by its ID.")]
    public static async Task<string> DeleteWorkItem(
        PlaneApiService planeApiService,
        [Description("The ID of the work item to delete.")] string id)
    {
        try
        {
            await planeApiService.DeleteWorkItemAsync(id);
            return $"Work item {id} deleted successfully.";
        }
        catch (HttpRequestException ex) { return $"API error: {ex.StatusCode} — {ex.Message}"; }
        catch (Exception ex)            { return $"Error: {ex.Message}"; }
    }
}
