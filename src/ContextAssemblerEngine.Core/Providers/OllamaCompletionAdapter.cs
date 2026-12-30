using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ContextAssemblerEngine.Providers;

public sealed class OllamaCompletionAdapter : ICompletionAdapter
{
    private readonly HttpClient _httpClient;
    private readonly string _model;

    public OllamaCompletionAdapter(
        HttpClient httpClient,
        string model)
    {
        _httpClient = httpClient;
        _model = model;
    }

    public async Task<string> CompleteAsync(
        string prompt,
        CancellationToken cancellationToken = default)
    {
        var request = new
        {
            model = _model,
            prompt,
            stream = false
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "/api/generate",
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<OllamaResponse>(
            cancellationToken: cancellationToken);
        return result?.Response ?? string.Empty;
    }

    private sealed record OllamaResponse(
        [property: JsonPropertyName("response")] string? Response);
}
