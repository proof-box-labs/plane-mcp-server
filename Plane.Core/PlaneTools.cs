using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace Plane.Core;

[McpServerToolType, Description("Tools for managing work items in Plane.")]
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

    [McpServerTool, Description("Create multiple work items in bulk, reporting progress after each one is created. Read the plane://states resource first to resolve the correct stateId.")]
    public static async Task<string> BulkCreateWorkItems(
        PlaneApiService svc,
        ILogger<PlaneTools> logger,
        IProgress<ProgressNotificationValue> progress,
        [Description("Comma-separated list of work item names to create.")] string names,
        [Description("State ID from the plane://states resource applied to every item.")] string stateId,
        [Description("Description applied to every item (optional).")] string description = "",
        CancellationToken ct = default)
    {
        var items = names.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        logger.LogInformation("Tool: BulkCreateWorkItems called for {Count} items, StateId={StateId}", items.Length, stateId);

        var created = 0;
        var failed  = new List<string>();

        foreach (var name in items)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await svc.CreateWorkItemAsync(name, description, stateId);
                created++;
                logger.LogInformation("Tool: BulkCreateWorkItems created {Created}/{Total} — {Name}", created, items.Length, name);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Tool: BulkCreateWorkItems failed for {Name}", name);
                failed.Add(name);
            }

            // Report progress after every item (success or failure)
            var totalProcessed = created + failed.Count;
            progress.Report(new() { Progress = totalProcessed, Total = items.Length, Message = name });
        }

        return failed.Count == 0
            ? $"Created {created} work items."
            : $"Created {created} work items. Failed: {string.Join(", ", failed)}.";
    }

    [McpServerTool, Description("Create a work item and auto-generate its description using AI sampling (the server asks the connected client's LLM to write the description).")]
    public static async Task<string> AutoDescribeWorkItem(
        PlaneApiService svc,
        McpServer server,
        ILogger<PlaneTools> logger,
        [Description("Short title for the work item.")] string name,
        [Description("State ID from the plane://states resource.")] string stateId,
        CancellationToken ct = default)
    {
        logger.LogInformation("Tool: AutoDescribeWorkItem sampling description for Name={Name}", name);

        CreateMessageResult sample;
        try
        {
            sample = await server.SampleAsync(new CreateMessageRequestParams
            {
                Messages =
                [
                    new SamplingMessage
                    {
                        Role    = Role.User,
                        Content = [new TextContentBlock
                        {
                            Text = $"Write a concise 2-sentence description for a software work item titled: \"{name}\". " +
                                   "Focus on what needs to be done and why. No bullet points."
                        }]
                    }
                ],
                MaxTokens = 150,
                SystemPrompt = "You write short, clear descriptions for project management work items."
            }, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tool: AutoDescribeWorkItem sampling failed for Name={Name}", name);
            return $"Sampling error: {ex.Message}";
        }

        // Content is a list; grab the first TextContentBlock for the generated text
        var description = sample.Content
            .OfType<TextContentBlock>()
            .FirstOrDefault()?.Text ?? string.Empty;

        logger.LogInformation("Tool: AutoDescribeWorkItem sampled description for Name={Name}: {Desc}", name, description);

        try
        {
            var result = await svc.CreateWorkItemAsync(name, description, stateId);
            logger.LogInformation("Tool: AutoDescribeWorkItem work item created for Name={Name}", name);
            return result;
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Tool: AutoDescribeWorkItem HTTP error: {StatusCode}", ex.StatusCode);
            return $"API error: {ex.StatusCode} — {ex.Message}";
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tool: AutoDescribeWorkItem unexpected error for Name={Name}", name);
            return $"Error: {ex.Message}";
        }
    }

    [McpServerTool, Description("Update a work item's name, description, or state. Read the plane://states resource first to resolve the correct stateId.")]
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