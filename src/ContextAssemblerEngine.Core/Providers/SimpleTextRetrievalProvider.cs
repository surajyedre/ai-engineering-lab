namespace ContextAssemblerEngine.Providers;

/// <summary>
/// Performs a small in-process retrieval example over plain-text documents.
/// </summary>
/// <remarks>
/// The provider counts how many query terms occur in each document. This
/// intentionally simple lexical score makes retrieval behavior observable
/// while learning the provider and ranking contracts. Replace or supplement
/// this with BM25, embeddings, or a database-backed provider for production use.
/// </remarks>
public sealed class SimpleTextRetrievalProvider : IContextProvider
{
    private readonly IReadOnlyList<RetrievalDocument> _documents;

    /// <summary>Creates the provider with the documents that can be retrieved.</summary>
    public SimpleTextRetrievalProvider(IEnumerable<RetrievalDocument> documents)
    {
        _documents = documents.ToList();
    }

    public string Name => "SimpleTextRetrieval";

    /// <inheritdoc />
    /// <remarks>
    /// Matching documents are converted to Retrieval chunks and ordered by
    /// lexical relevance. The assembler applies the final category and token
    /// budget, so this provider does not need to know the model context size.
    /// </remarks>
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

    /// <summary>A plain-text document that can participate in the demo retrieval.</summary>
    public sealed record RetrievalDocument(
        string Text,
        DateTimeOffset? Timestamp = null);
}
