using System.Text.Json;

namespace ContextAssemblerEngine.Providers;

public sealed class FileBackedMemoryProvider : IContextProvider
{
    private readonly string _filePath;

    public FileBackedMemoryProvider(string filePath)
    {
        _filePath = filePath;
    }

    public string Name => "FileMemory";

    public async Task<IEnumerable<ContextChunk>> FetchContextAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            return Array.Empty<ContextChunk>();
        }

        await using var stream = File.OpenRead(_filePath);
        var items = await JsonSerializer.DeserializeAsync<List<MemoryItem>>(
            stream,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            },
            cancellationToken) ?? [];

        return items
            .Where(item => string.IsNullOrWhiteSpace(query) ||
                          item.Text.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(item => new ContextChunk(
                Name,
                item.Text,
                ContextPriority.High,
                Category: ContextCategory.Memory,
                Relevance: item.Relevance,
                Timestamp: item.Timestamp));
    }

    private sealed class MemoryItem
    {
        public string Text { get; init; } = string.Empty;
        public double Relevance { get; init; } = 0.5;
        public DateTimeOffset? Timestamp { get; init; }
    }
}
