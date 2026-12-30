namespace ContextAssemblerEngine.Providers;

public sealed class SimpleTextRetrievalProvider : IContextProvider
{
    private readonly IReadOnlyList<RetrievalDocument> _documents;

    public SimpleTextRetrievalProvider(IEnumerable<RetrievalDocument> documents)
    {
        _documents = documents.ToList();
    }

    public string Name => "SimpleTextRetrieval";

    public Task<IEnumerable<ContextChunk>> FetchContextAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(term => term.Trim('?', '.', ',', '!', ':'))
            .Where(term => term.Length > 2)
            .ToArray();

        var chunks = _documents
            .Select(document => new
            {
                Document = document,
                Score = terms.Length == 0
                    ? 0
                    : terms.Count(term =>
                        document.Text.Contains(term, StringComparison.OrdinalIgnoreCase))
                        / (double)terms.Length
            })
            .Where(item => item.Score > 0)
            .OrderByDescending(item => item.Score)
            .Select(item => new ContextChunk(
                Name,
                item.Document.Text,
                ContextPriority.Medium,
                Category: ContextCategory.Retrieval,
                Relevance: item.Score,
                Timestamp: item.Document.Timestamp))
            .ToArray();

        return Task.FromResult<IEnumerable<ContextChunk>>(chunks);
    }

    public sealed record RetrievalDocument(
        string Text,
        DateTimeOffset? Timestamp = null);
}
