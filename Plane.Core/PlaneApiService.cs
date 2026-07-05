using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Plane.Core;

public class PlaneApiService(IHttpClientFactory httpClientFactory,
    PlaneOptions options,
    ILogger<PlaneApiService> logger)
{
    private readonly string _baseUrl = options.BaseUrl.TrimEnd('/');
    private readonly string _workspace = options.Workspace;
    private readonly string _projectId = options.ProjectId;

    public async Task<string> GetProjectStatesAsync()
    {
        var url = $"{_baseUrl}/api/v1/workspaces/{_workspace}/projects/{_projectId}/states/";
        logger.LogDebug("Fetching project states from {Url}", url);

        var response = await CreateClient().GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        logger.LogDebug("Received {Length} bytes for project states", json.Length);
        return json;
    }

    #region Work Items

    public async Task<string> GetWorkItemsAsync()
    {
        var allItems = new List<JsonElement>();
        var url = $"{_baseUrl}/api/v1/workspaces/{_workspace}/projects/{_projectId}/work-items/?per_page=100";
        var page = 1;

        logger.LogInformation("Fetching all work items (paginated)");

        while (url is not null)
        {
            logger.LogDebug("Fetching work items page {Page} from {Url}", page, url);

            var response = await CreateClient().GetAsync(url);
            response.EnsureSuccessStatusCode();

            var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;

            var pageItems = root.GetProperty("results").EnumerateArray().ToList();
            foreach (var item in pageItems)
                allItems.Add(item.Clone());

            logger.LogDebug("Page {Page} returned {Count} items", page, pageItems.Count);

            url = root.TryGetProperty("next", out var next) && next.ValueKind == JsonValueKind.String
                ? next.GetString()
                : null;
            page++;
        }

        logger.LogInformation("Fetched {Total} work items across {Pages} page(s)", allItems.Count, page - 1);
        return JsonSerializer.Serialize(new { results = allItems });
    }

    public async Task<string> GetWorkItemByIdAsync(string id)
    {
        var url = $"{_baseUrl}/api/v1/workspaces/{_workspace}/projects/{_projectId}/work-items/{id}/";
        logger.LogDebug("Fetching work item {Id}", id);

        var response = await CreateClient().GetAsync(url);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> CreateWorkItemAsync(string name, string description, string stateId)
    {
        var url = $"{_baseUrl}/api/v1/workspaces/{_workspace}/projects/{_projectId}/work-items/";
        logger.LogInformation("Creating work item: Name={Name}, StateId={StateId}", name, stateId);

        var requestBody = new
        {
            name,
            description_html = $"<p>{WebUtility.HtmlEncode(description)}</p>",
            state = stateId
        };

        var jsonContent = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        var response = await CreateClient().PostAsync(url, content);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadAsStringAsync();
        logger.LogInformation("Work item created successfully: Name={Name}", name);
        return result;
    }

    public async Task<string> UpdateWorkItemAsync(string id, string? stateId, string? name, string? description = null)
    {
        var body = new Dictionary<string, object>();

        if (stateId is not null) body["state"] = stateId;
        if (name is not null) body["name"] = name;
        if (description is not null) body["description_html"] = $"<p>{WebUtility.HtmlEncode(description)}</p>";

        logger.LogInformation("Updating work item {Id}: fields=[{Fields}]", id, string.Join(", ", body.Keys));

        var url = $"{_baseUrl}/api/v1/workspaces/{_workspace}/projects/{_projectId}/work-items/{id}/";

        var res = await CreateClient().PatchAsJsonAsync(url, body);
        res.EnsureSuccessStatusCode();

        var result = await res.Content.ReadAsStringAsync();
        logger.LogInformation("Work item {Id} updated successfully", id);
        return result;
    }

    public async Task DeleteWorkItemAsync(string id)
    {
        var url = $"{_baseUrl}/api/v1/workspaces/{_workspace}/projects/{_projectId}/work-items/{id}/";
        logger.LogInformation("Deleting work item {Id}", id);

        var response = await CreateClient().DeleteAsync(url);
        response.EnsureSuccessStatusCode();

        logger.LogInformation("Work item {Id} deleted successfully", id);
    }

    #endregion Work Items

    private HttpClient CreateClient()
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.Add("X-API-Key", options.ApiKey);
        return httpClient;
    }
}
