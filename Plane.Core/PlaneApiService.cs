using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Plane.Core;

public class PlaneApiService(IHttpClientFactory httpClientFactory, string baseUrl, string workspace, string projectId, string apiKey)
{
    private readonly string _baseUrl = baseUrl.TrimEnd('/');

    public async Task<string> GetProjectStatesAsync()
    {
        var url = $"{_baseUrl}/api/v1/workspaces/{workspace}/projects/{projectId}/states/";

        var response = await CreateClient().GetAsync(url);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    #region Work Items
    public async Task<string> GetWorkItemsAsync()
    {
        var url = $"{_baseUrl}/api/v1/workspaces/{workspace}/projects/{projectId}/work-items/";

        var response = await CreateClient().GetAsync(url);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> GetWorkItemByIdAsync(string id)
    {
        var url = $"{_baseUrl}/api/v1/workspaces/{workspace}/projects/{projectId}/work-items/{id}/";

        var response = await CreateClient().GetAsync(url);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> CreateWorkItemAsync(string name, string description, string stateId)
    {
        var httpClient = CreateClient();

        var url = $"{_baseUrl}/api/v1/workspaces/{workspace}/projects/{projectId}/work-items/";

        var requestBody = new
        {
            name,
            description_html = $"<p>{description}</p>",
            state = stateId
        };

        var jsonContent = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        var response = await httpClient.PostAsync(url, content);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> UpdateWorkItemAsync(string id, string? stateId, string? name)
    {
        var body = new Dictionary<string, object>();

        if (stateId is not null) 
            body["state"] = stateId;
        if (name is not null) 
            body["name"]  = name;

        var httpClient = CreateClient();

        var url = $"{_baseUrl}/api/v1/workspaces/{workspace}/projects/{projectId}/work-items/{id}/";

        var res = await httpClient.PatchAsJsonAsync(url, body);
        res.EnsureSuccessStatusCode();

        return await res.Content.ReadAsStringAsync();
    }
    #endregion Work Items
    public async Task DeleteWorkItemAsync(string id)
    {
        var url = $"{_baseUrl}/api/v1/workspaces/{workspace}/projects/{projectId}/work-items/{id}/";

        var response = await CreateClient().DeleteAsync(url);
        response.EnsureSuccessStatusCode();
    }

    private HttpClient CreateClient()
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.Add("X-API-Key", apiKey);
        return httpClient;
    }
}
