using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;

namespace Plane.Core;

[McpServerPromptType, Description("Plane prompts for common tasks.")]
public class PlanePrompts
{
    [McpServerPrompt, Description("File a bug with automatic state lookup.")]
    public static async Task<string> CreateBug(
        PlaneApiService svc,
        ILogger<PlanePrompts> logger,
        [Description("Short bug title")] string title,
        [Description("Steps to reproduce")] string steps)
    {
        logger.LogInformation("Prompt: CreateBug called for Title={Title}", title);

        var json = await svc.GetProjectStatesAsync();
        var results = JsonDocument.Parse(json).RootElement.GetProperty("results");

        string? stateId = null;
        foreach (var state in results.EnumerateArray())
        {
            var name = state.GetProperty("name").GetString() ?? "";
            if (name.Contains("Bug", StringComparison.OrdinalIgnoreCase))
            {
                stateId = state.GetProperty("id").GetString();
                break;
            }
        }

        if (stateId is null)
        {
            var names = results.EnumerateArray()
                .Select(s => s.GetProperty("name").GetString())
                .Where(n => n is not null);
            logger.LogWarning("Prompt: No 'Bug' state found. Available states: {States}", string.Join(", ", names));
            return $"No 'Bug' state found. Available states: {string.Join(", ", names)}. "
                 + $"Call CreateWorkItem manually with the appropriate stateId for title='{title}'.";
        }

        logger.LogInformation("Prompt: CreateBug resolved Bug stateId={StateId}", stateId);
        return $"Call CreateWorkItem mcp tool with name='{title}', "
             + $"description='{steps}', "
             + $"stateId='{stateId}'.";
    }

    [McpServerPrompt, Description("Generate a standup summary of in-progress and under-review work items.")]
    public static async Task<string> SprintStandup(PlaneApiService svc, ILogger<PlanePrompts> logger)
    {
        logger.LogInformation("Prompt: SprintStandup called");

        var statesJson = await svc.GetProjectStatesAsync();
        var workItemsJson = await svc.GetWorkItemsAsync();

        var stateNames = JsonDocument.Parse(statesJson)
            .RootElement.GetProperty("results")
            .EnumerateArray()
            .ToDictionary(
                s => s.GetProperty("id").GetString()!,
                s => s.GetProperty("name").GetString()!);

        var activeItems = JsonDocument.Parse(workItemsJson)
            .RootElement.GetProperty("results")
            .EnumerateArray()
            .Select(i => new
            {
                name = i.GetProperty("name").GetString(),
                stateName = stateNames.GetValueOrDefault(i.GetProperty("state").GetString() ?? "", "Unknown"),
            })
            .Where(i => i.stateName.Contains("Progress", StringComparison.OrdinalIgnoreCase)
                     || i.stateName.Contains("Review", StringComparison.OrdinalIgnoreCase))
            .ToList();

        logger.LogInformation("Prompt: SprintStandup found {Count} active item(s)", activeItems.Count);

        if (activeItems.Count == 0)
            return "No items currently in progress or under review.";

        var bullets = activeItems.Select(i => $"- [{i.stateName}] {i.name}");
        return "Here is the current sprint standup:\n" + string.Join("\n", bullets);
    }
}
