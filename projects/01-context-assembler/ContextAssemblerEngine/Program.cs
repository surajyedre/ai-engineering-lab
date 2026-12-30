using ContextAssemblerEngine;
using ContextAssemblerEngine.Assembly;
using ContextAssemblerEngine.Budgeting;
using ContextAssemblerEngine.Providers;
using ContextAssemblerEngine.SemanticKernel;
using ContextAssemblerEngine.Tokenization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.ML.Tokenizers;

// This executable is the runnable demonstration for Project 1. The reusable
// implementation lives in src/ContextAssemblerEngine.Core; this file wires
// configuration, providers, token counting, budget assembly, and Ollama.

// Host.CreateApplicationBuilder supplies dependency injection and reads
// appsettings.json. Keeping configuration here allows the shared library to
// remain reusable without depending on a particular application configuration.
var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddJsonFile(
    Path.Combine(AppContext.BaseDirectory, "appsettings.json"),
    optional: false);

// Ollama settings are kept in appsettings.json so users can change the endpoint,
// model, or timeout without rebuilding. qwen2.5:1.5b is the local default
// because it runs reliably on machines with limited memory.
var ollamaBaseUrl = builder.Configuration["Ollama:BaseUrl"]!;
var ollamaModel = builder.Configuration["Ollama:Model"]!;
var ollamaTimeout = TimeSpan.FromSeconds(
    builder.Configuration.GetValue<int>("Ollama:TimeoutSeconds"));
var contextWindow = builder.Configuration.GetValue<int>("Context:WindowTokens");
var reservedResponse = builder.Configuration.GetValue<int>(
    "Context:ReservedResponseTokens");
var dataDirectory = Path.Combine(AppContext.BaseDirectory, "data");

// Token counting is registered as an interface so the assembler can receive
// model-compatible counts while remaining independent of this tokenizer.
builder.Services.AddSingleton<ITokenCounter>(_ =>
    new MicrosoftMlTokenCounter(TiktokenTokenizer.CreateForModel("gpt-4o")));

// Providers are registered as IContextProvider instances. ContextAssembler
// asks every provider concurrently and combines the returned chunks.
builder.Services.AddSingleton<IContextProvider>(_ =>
    new FileBackedMemoryProvider(Path.Combine(dataDirectory, "memory.json")));
builder.Services.AddSingleton<IContextProvider>(_ =>
    new SimpleTextRetrievalProvider(LoadRetrievalDocuments(
        Path.Combine(dataDirectory, "retrieval"))));
builder.Services.AddSingleton<IContextProvider>(_ =>
    new StaticProvider(
        "System",
        "You are a helpful .NET assistant. Prefer concise, correct examples.",
        ContextPriority.Critical,
        ContextCategory.System));

// ICompletionAdapter is the small model boundary used by Ollama and Semantic
// Kernel. The concrete HttpClient owns endpoint and timeout behavior.
builder.Services.AddSingleton<ICompletionAdapter>(_ =>
    new OllamaCompletionAdapter(
        new HttpClient
        {
            BaseAddress = new Uri(ollamaBaseUrl),
            Timeout = ollamaTimeout
        },
        ollamaModel));
builder.Services.AddSingleton<OllamaSemanticKernelAdapter>();

// ContextAssembler receives all providers and the token counter through
// dependency injection. Its provider timeout prevents one slow source from
// blocking the complete request indefinitely.
builder.Services.AddSingleton<ContextAssembler>(serviceProvider =>
    new ContextAssembler(
        serviceProvider.GetServices<IContextProvider>(),
        serviceProvider.GetRequiredService<ITokenCounter>().Count,
        TimeSpan.FromSeconds(5)));

using var host = builder.Build();

var assembler = host.Services.GetRequiredService<ContextAssembler>();
var policy = new ContextBudgetPolicy(contextWindow, reservedResponse);
const string UserQuery = "How do I stream values in C#?";
var result = await assembler.AssembleAsync(UserQuery, policy);

Console.WriteLine("=== FINAL PROMPT ===");
Console.WriteLine(result.Prompt);
Console.WriteLine();
Console.WriteLine("=== DYNAMIC BUDGET TRACE ===");
Console.WriteLine($"Context window: {result.Budget.ContextWindowTokens}");
Console.WriteLine($"Reserved for answer: {result.Budget.ReservedResponseTokens}");
Console.WriteLine($"Available prompt budget: {result.Budget.AvailableContextTokens}");
Console.WriteLine($"Mandatory tokens: {result.Budget.MandatoryTokens}");
Console.WriteLine($"Optional tokens: {result.Budget.OptionalTokens}");
Console.WriteLine($"Used context: {result.UsedContextTokens}");

Console.WriteLine();
Console.WriteLine("=== PROVIDER OUTCOMES ===");
foreach (var provider in result.ProviderOutcomes)
{
    var status = provider.Succeeded ? "ok" : "failed";
    Console.WriteLine(
        $"{provider.ProviderName}: {status}, chunks={provider.ChunkCount}, " +
        $"duration={provider.Duration.TotalMilliseconds:0} ms" +
        (provider.Error is null ? "" : $", error={provider.Error}"));
}

Console.WriteLine();
Console.WriteLine("=== OLLAMA COMPLETION VIA SEMANTIC KERNEL ===");
try
{
    // Semantic Kernel invokes the Ollama adapter as a named function. This
    // demonstrates orchestration through Kernel without coupling the assembler
    // to Ollama or to a specific model SDK.
    var semanticKernel =
        host.Services.GetRequiredService<OllamaSemanticKernelAdapter>();
    Console.WriteLine(await semanticKernel.CompleteAsync(result.Prompt));
}
catch (HttpRequestException exception)
{
    Console.WriteLine($"Ollama completion unavailable: {exception.Message}");
}
catch (OperationCanceledException)
{
    Console.WriteLine("Ollama completion timed out.");
}

static IEnumerable<SimpleTextRetrievalProvider.RetrievalDocument> LoadRetrievalDocuments(
    string directory)
{
    // The demo uses local .txt files instead of a database. Missing data is
    // returned as an empty collection, allowing the rest of the pipeline to run.
    if (!Directory.Exists(directory))
    {
        return [];
    }

    return Directory.EnumerateFiles(directory, "*.txt")
        .Select(path => new SimpleTextRetrievalProvider.RetrievalDocument(
            File.ReadAllText(path),
            File.GetLastWriteTimeUtc(path)));
}
