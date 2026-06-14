using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace dotnet_mcp_starter;

[McpServerToolType]
public class PlaneTools
{
    [McpServerTool, Description(@"Get all possible statuses that a work item could be created in.
    These statuses denote where a work item would would be in a typical kanban flow.
    The state ids returned can be used with other tools such as creating work items.")]
    public static async Task<string> GetAllWorkItemStatuses(PlaneApiService planeApiService)
    {
        return await planeApiService.GetProjectStatesAsync();
    }

    [McpServerTool, Description(@"This tool allows for the creation of new work items in Plane, in the given state.")]
    public static async Task<string> CreateWorkItem(PlaneApiService planeApiService,
    [Description("The title or main headline for the work item - keep it brief.")] string name,
    [Description("The detailed description of the work to be done, where applicable include acceptance criteria.")] string description,
    [Description("The state or status id of the work item, derived from the GetAllWorkItemStatuses tool.")] string stateId)
    {
        var workItem = await planeApiService.CreateWorkItemAsync(name, description, stateId);

        return JsonSerializer.Serialize(workItem);
    }
}