using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ContextAssemblerEngine.Providers;

/// <summary>
/// Converts the model-independent <see cref="ICompletionAdapter"/> contract
/// into Ollama's local HTTP generate API.
/// </summary>
/// <remarks>
/// The adapter owns only transport and response handling. Callers provide the
/// assembled prompt and model name, making it usable by Semantic Kernel or
/// directly from application code.
/// </remarks>
public sealed class OllamaCompletionAdapter : ICompletionAdapter
{
    private readonly HttpClient _httpClient;
    private readonly string _model;

    /// <summary>
    /// Creates an adapter for an Ollama endpoint and model.
    /// The HttpClient should have the Ollama base address and a suitable timeout.
    /// </summary>
    public OllamaCompletionAdapter(
        HttpClient httpClient,
        string model)
    {
        _httpClient = httpClient;
        _model = model;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Posts a non-streaming request to <c>/api/generate</c>. Ollama's response
    /// field is mapped to the common completion result used by the application.
    /// </remarks>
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
