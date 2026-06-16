using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Plane.Core;

public static class PlanePrompts
{
    [McpServerPrompt, Description("File a bug with automatic state lookup.")]
    public static string CreateBugReport(
        [Description("Short bug title")] string title,
        [Description("Steps to reproduce")] string steps)
        => $"Call GetProjectStatesAsync method, find the state named 'Bug' or 'Backlog', "
         + $"then call CreateWorkItem with name='{title}' and description='{steps}'.";

    [McpServerPrompt, Description("Generate a standup summary of in-progress items.")]
    public static string SprintStandup()
        => "Read the resource plane://work-items, filter to items whose state name contains "
         + "'Progress' or 'Review', and return a bullet-point standup summary.";
}