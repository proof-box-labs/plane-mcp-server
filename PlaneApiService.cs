using System.Text;
using System.Text.Json;

namespace dotnet_mcp_starter;

public class PlaneApiService(IHttpClientFactory httpClientFactory, string baseUrl, string workspace, string projectId, string apiKey)
{
    private readonly string _baseUrl = baseUrl.TrimEnd('/');

    public async Task<string> GetProjectStatesAsync()
    {
        var httpClient = httpClientFactory.CreateClient();

        httpClient.DefaultRequestHeaders.Add("X-API-Key", apiKey);

        var url = $"{_baseUrl}/api/v1/workspaces/{workspace}/projects/{projectId}/states/";

        var response = await httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> CreateWorkItemAsync(string name, string description, string stateId)
    {
        var httpClient = httpClientFactory.CreateClient();

        httpClient.DefaultRequestHeaders.Add("X-API-Key", apiKey);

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
}
