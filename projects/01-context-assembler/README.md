# Context Assembler Engine

A .NET 8 playground for learning how AI prompts are assembled under a token budget.

## Start here

Run the console application:

```powershell
dotnet run --project .\ContextAssemblerEngine\ContextAssemblerEngine.csproj
```

The first implemented concept is dynamic token budgeting.

## Folder map

- `Assembly/` - assembles providers, chunks, and budget decisions into a prompt.
- `Budgeting/` - owns budget policies and demand-aware category allocation.
- `Providers/` - supplies context. `StaticProvider` is a learning provider.
- `Models.cs` - shared priorities, categories, chunks, and provider interface.

## Recommended source-reading order

Read and understand the files in this order:

1. [Models.cs](ContextAssemblerEngine/Models.cs) - shared context types.
2. [Providers/StaticProvider.cs](ContextAssemblerEngine/Providers/StaticProvider.cs) -
   the simplest source of context chunks.
3. [Budgeting/ContextBudgetPolicy.cs](ContextAssemblerEngine/Budgeting/ContextBudgetPolicy.cs) -
   model context limits and category weights.
4. [Budgeting/DynamicBudgetCalculator.cs](ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs) -
   mandatory-context validation and optional-category allocation.
5. [Assembly/ContextAssembler.cs](ContextAssemblerEngine/Assembly/ContextAssembler.cs) -
   provider orchestration, chunk selection, and prompt formatting.
6. [Program.cs](ContextAssemblerEngine/Program.cs) - runnable experiments and budget output.

Each file begins with comments describing its role and the file that should be
read before it. Inline comments explain the important budgeting steps.

## Dynamic budgeting concepts

1. `ContextWindowTokens` is the model's total context limit.
2. `ReservedResponseTokens` is removed before prompt assembly.
3. Critical chunks and the user query are mandatory.
4. Optional chunks are allocated according to category weight and actual demand.
5. Empty categories release unused tokens to categories that still have content.
6. Critical context that cannot fit throws an explicit overflow error.

In `Program.cs`, experiments are marked with comments. Try changing the
context window, response reservation, provider priorities, relevance scores,
and category weights.

## Implemented stages

- Priority-based context injection
- File-backed memory provider
- Simple text retrieval provider
- Provider failure isolation and timeout handling
- Cancellation-aware provider execution
- Ollama completion adapter
- Microsoft Semantic Kernel orchestration
- Model-aware token counting through Microsoft.ML.Tokenizers
- Budget, overflow, provider, retrieval, and formatting tests

The reusable context assembly, budgeting, provider, tokenization, Ollama, and
Semantic Kernel integration lives in
[`src/ContextAssemblerEngine.Core`](../../src/ContextAssemblerEngine.Core).
This runnable project consumes that shared library.

## How the new pieces fit together

- `data/memory.json` is a small, editable JSON list of remembered facts.
  Each item needs `text`; `relevance` and `timestamp` are optional.
- `data/retrieval/*.txt` contains local documents. `SimpleTextRetrievalProvider`
  performs a basic term-match score, so it is a learning replacement for
  BM25 or embedding retrieval rather than a production search engine.
- `appsettings.json` controls the Ollama endpoint/model, HTTP timeout, model
  context window, and response reservation. Restart the demo after changing it.
- `ContextAssembler` asks all registered providers for context, counts chunks,
  applies mandatory and optional budgets, and produces both a prompt and a
  trace. Provider failures are reported instead of aborting healthy providers.
- `OllamaCompletionAdapter` translates prompts to Ollama's local
  `/api/generate` endpoint. `OllamaSemanticKernelAdapter` exposes that adapter
  as a Semantic Kernel function for orchestration experiments.
- `MicrosoftMlTokenCounter` adapts Microsoft.ML.Tokenizers to the shared
  `ITokenCounter` contract. Replace the tokenizer only if the target model
  requires a different vocabulary.

## Experiments to try

1. Change `Ollama:Model` to another installed model, then run the demo.
   Compare answer quality and startup time. Use `ollama list` to see installed
   models before changing this value.
2. Reduce `Ollama:TimeoutSeconds` to observe timeout handling. Increase it
   again if local CPU inference needs more time.
3. Change `Context:WindowTokens` and `ReservedResponseTokens`. Watch the budget
   trace to see how the available prompt and optional budget change.
4. Edit `data/memory.json` and add a second fact. The memory provider filters
   facts by the current query, so include words related to the demo query.
5. Add another `.txt` file under `data/retrieval/`. Query for its unique words
   and observe whether it is ranked before the existing document.
6. Change provider priority/relevance in `Program.cs` or in provider data.
   Compare selected and dropped chunks in the final trace.
7. Register a temporary failing provider or use a bad Ollama endpoint. Confirm
   that provider outcomes are reported and the rest of the assembly continues.
8. Replace `qwen2.5:1.5b` with a different Ollama model and compare token usage,
   answer quality, memory use, and latency. Keep the model and tokenizer
   compatible with the target deployment.

Run the test project:

```powershell
dotnet test .\projects\01-context-assembler\ContextAssemblerEngine.Tests\ContextAssemblerEngine.Tests.csproj
```

The demo reads memory and retrieval data from `data/` under the built
`ContextAssemblerEngine` project. Ollama must be running at
`http://localhost:11434` with `qwen2.5:1.5b` available. This smaller model
is used because it runs reliably on machines with limited memory.

## Documentation

- [FAQ: basic, intermediate, and advanced concepts](docs/FAQ.md)
