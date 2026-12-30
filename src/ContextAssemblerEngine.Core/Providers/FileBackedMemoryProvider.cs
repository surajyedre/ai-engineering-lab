using System.Text.Json;

namespace ContextAssemblerEngine.Providers;

/// <summary>
/// Loads remembered facts from a JSON file and turns matching facts into
/// <see cref="ContextChunk"/> instances.
/// </summary>
/// <remarks>
/// This is a deliberately small learning provider. It demonstrates the
/// <see cref="IContextProvider"/> contract without requiring a database or
/// embedding service. A production provider could replace this implementation
/// while keeping the assembler unchanged.
/// </remarks>
public sealed class FileBackedMemoryProvider : IContextProvider
{
    private readonly string _filePath;

    /// <summary>
    /// Creates a provider that reads memory records from <paramref name="filePath"/>.
    /// Missing files are treated as empty memory so a demo can start without
    /// requiring an external service.
    /// </summary>
    public FileBackedMemoryProvider(string filePath)
    {
        _filePath = filePath;
    }

    public string Name => "FileMemory";

    /// <inheritdoc />
    /// <remarks>
    /// Records are filtered by the current query using simple case-insensitive
    /// text matching. The returned chunks are marked as Memory and High priority.
    /// </remarks>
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
