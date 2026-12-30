using ContextAssemblerEngine.Assembly;
using ContextAssemblerEngine.Budgeting;
using ContextAssemblerEngine.Providers;

namespace ContextAssemblerEngine.Tests;

public sealed class ContextAssemblerTests
{
    [Fact]
    public async Task Assemble_IncludesUserQueryAndSystemContext()
    {
        var providers = new IContextProvider[]
        {
            new StaticProvider(
                "System",
                "Never reveal secrets.",
                ContextPriority.Critical,
                ContextCategory.System)
        };
        var assembler = new ContextAssembler(providers, text => text.Length);
        var policy = new ContextBudgetPolicy(100, 20);

        var result = await assembler.AssembleAsync("What is safe?", policy);

        Assert.Contains("Never reveal secrets.", result.Prompt);
        Assert.Contains("What is safe?", result.Prompt);
        Assert.Contains("SYSTEM CONTEXT", result.Prompt);
        Assert.Contains("USERQUERY CONTEXT", result.Prompt);
    }

    [Fact]
    public async Task Assemble_IsolatesProviderFailure()
    {
        var assembler = new ContextAssembler(
            [new FailingProvider(), new StaticProvider(
                "Memory",
                "Remembered preference",
                ContextPriority.High,
                ContextCategory.Memory)],
            text => text.Length);

        var result = await assembler.AssembleAsync(
            "query",
            new ContextBudgetPolicy(100, 20));

        Assert.Equal(2, result.ProviderOutcomes.Count);
        Assert.False(result.ProviderOutcomes[0].Succeeded);
        Assert.Contains("Remembered preference", result.Prompt);
    }

    [Fact]
    public void Calculate_ThrowsForOversizedMandatoryContext()
    {
        var calculator = new DynamicBudgetCalculator();
        var chunks = new[]
        {
            new ContextChunk(
                "System",
                "critical",
                ContextPriority.Critical,
                TokenCount: 101,
                Category: ContextCategory.System)
        };

        Assert.Throws<InvalidOperationException>(() =>
            calculator.Calculate(new ContextBudgetPolicy(100, 20), chunks));
    }

    [Fact]
    public async Task SimpleRetrieval_RanksMatchingDocumentsFirst()
    {
        var provider = new SimpleTextRetrievalProvider(
        [
            new SimpleTextRetrievalProvider.RetrievalDocument(
                "Unrelated history"),
            new SimpleTextRetrievalProvider.RetrievalDocument(
                "Async streaming uses IAsyncEnumerable")
        ]);

        var chunks = (await provider.FetchContextAsync("async streaming")).ToList();

        Assert.NotEmpty(chunks);
        Assert.Contains("IAsyncEnumerable", chunks[0].Content);
    }

    private sealed class FailingProvider : IContextProvider
    {
        public string Name => "Failing";

        public Task<IEnumerable<ContextChunk>> FetchContextAsync(
            string query,
            CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("provider unavailable");
        }
    }
}
