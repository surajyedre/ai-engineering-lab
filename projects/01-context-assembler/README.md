# Context Assembler Engine

A .NET 10 playground for learning how AI prompts are assembled under a token budget.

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

## Concept-wise source-reading order

Start with the concepts in this order. Within each concept, read the files
listed from top to bottom. The project can be understood without reading every
implementation detail immediately.

### 1. Shared context language

1. [Models.cs](../../src/ContextAssemblerEngine.Core/Models.cs) -
   understand `ContextChunk`, priorities, categories, `IContextProvider`,
   `ITokenCounter`, provider outcomes, and completion adapter contracts.
2. [StaticProvider.cs](../../src/ContextAssemblerEngine.Core/Providers/StaticProvider.cs) -
   the smallest provider: it creates one fixed chunk and explains how providers
   supply context without knowing budgets.

### 2. Token and model context concepts

1. [MicrosoftMlTokenCounter.cs](../../src/ContextAssemblerEngine.Core/Tokenization/MicrosoftMlTokenCounter.cs) -
   adapts Microsoft.ML.Tokenizers to the shared `ITokenCounter` interface.
2. [ContextBudgetPolicy.cs](../../src/ContextAssemblerEngine.Core/Budgeting/ContextBudgetPolicy.cs) -
   learns the model context window, reserved answer space, available prompt
   space, and relative category weights.
3. [appsettings.json](ContextAssemblerEngine/appsettings.json) -
   see the concrete model and context values used by the runnable demo.

### 3. Budget calculation

1. [DynamicBudgetCalculator.cs](../../src/ContextAssemblerEngine.Core/Budgeting/DynamicBudgetCalculator.cs) -
   understand mandatory-context validation, optional demand, category shares,
   and unused-token redistribution.
2. [ContextBudgetPolicy.cs](../../src/ContextAssemblerEngine.Core/Budgeting/ContextBudgetPolicy.cs) -
   revisit this after the calculator if weight or available-budget behavior is
   unclear.

### 4. Provider implementations

1. [StaticProvider.cs](../../src/ContextAssemblerEngine.Core/Providers/StaticProvider.cs) -
   fixed context for learning.
2. [FileBackedMemoryProvider.cs](../../src/ContextAssemblerEngine.Core/Providers/FileBackedMemoryProvider.cs) -
   JSON-backed memory and simple filtering.
3. [SimpleTextRetrievalProvider.cs](../../src/ContextAssemblerEngine.Core/Providers/SimpleTextRetrievalProvider.cs) -
   simple term matching and relevance ordering.
4. [OllamaCompletionAdapter.cs](../../src/ContextAssemblerEngine.Core/Providers/OllamaCompletionAdapter.cs) -
   HTTP translation from the model-independent completion contract to Ollama.

### 5. Assembly and selection

1. [ContextAssembler.cs](../../src/ContextAssemblerEngine.Core/Assembly/ContextAssembler.cs) -
   provider orchestration, provider outcome collection, token counting, budget
   calculation, chunk selection, dropping, and prompt formatting.
2. [ContextAssemblerTests.cs](ContextAssemblerEngine.Tests/ContextAssemblerTests.cs) -
   see small examples of mandatory context, provider failure isolation,
   overflow rejection, and retrieval ranking.

### 6. Runnable application and model orchestration

1. [Program.cs](ContextAssemblerEngine/Program.cs) -
   dependency injection, configuration, provider registration, budget
   assembly, diagnostics, and Ollama invocation.
2. [OllamaSemanticKernelAdapter.cs](../../src/ContextAssemblerEngine.Core/SemanticKernel/OllamaSemanticKernelAdapter.cs) -
   expose Ollama completion as a Semantic Kernel function.

### 7. Data and documentation

1. [memory.json](ContextAssemblerEngine/data/memory.json) -
   example remembered facts.
2. [async-streaming.txt](ContextAssemblerEngine/data/retrieval/async-streaming.txt) -
   example retrieval document.
3. [FAQ.md](docs/FAQ.md) -
   basic, intermediate, and advanced conceptual explanations.

Read [Models.cs](../../src/ContextAssemblerEngine.Core/Models.cs) first if this
is your first AI-engineering project. Read [ContextAssembler.cs](../../src/ContextAssemblerEngine.Core/Assembly/ContextAssembler.cs)
and [DynamicBudgetCalculator.cs](../../src/ContextAssemblerEngine.Core/Budgeting/DynamicBudgetCalculator.cs)
next when you want to follow a request from provider output to final prompt.

## Debugging process

Use this order when behavior is wrong. Start with the first layer that can
produce the observed symptom; do not change several settings at once.

### 1. Confirm the executable and configuration

1. Run from the project directory or with the full project path.
2. Confirm `appsettings.json` is copied to the build output and contains valid
   JSON. JSON files do not support comments.
3. Verify `Ollama:BaseUrl`, `Ollama:Model`, `Context:WindowTokens`, and
   `ReservedResponseTokens`.
4. Run `ollama list` and confirm the configured model is installed.
5. Confirm Ollama is running and reachable at the configured URL.

### 2. Debug provider input and outcomes

1. Look at `=== PROVIDER OUTCOMES ===`.
2. A provider marked `failed` may have thrown, been cancelled, or exceeded
   `ContextAssembler`'s provider timeout.
3. Check provider exceptions in `ProviderOutcome.Error`.
4. For memory, confirm `data/memory.json` exists in the build output and has
   valid `text`, `relevance`, and `timestamp` values.
5. For retrieval, confirm the query contains words that occur in a `.txt`
   file under `data/retrieval/`.
6. A provider returning zero chunks is not necessarily an error; it may simply
   have no matching context.

### 3. Debug token and budget decisions

1. Check `MandatoryTokens`: critical system context and the user query must
   fit inside `AvailableContextTokens`.
2. If the assembler throws “Mandatory context requires ...”, either the
   critical text is too large or `ReservedResponseTokens` leaves too little
   room. Lower mandatory text or increase `ContextWindowTokens`.
3. Check `OptionalTokens` and each category's `DemandTokens`,
   `AllocatedTokens`, and `Weight`.
4. A category can have demand but receive no allocation if another category
   uses the available budget or if its weight is zero.
5. Empty categories should release unused budget, but whole chunks are never
   split. A chunk may be dropped if it is larger than the remaining category
   allocation.
6. Reproduce budget issues with a test using small explicit token counts rather
   than the Ollama model.

### 4. Debug selection and prompt formatting

1. Compare `SelectedChunks` and `DroppedChunks` with the budget trace.
2. Verify priority, relevance, timestamp, and category for each chunk.
3. Remember that priority and category are different concepts:
   priority describes importance; category describes purpose.
4. Check `=== FINAL PROMPT ===` for missing system instructions, query text,
   memory, or retrieval.
5. If the prompt looks correct but the answer is wrong, move to model/Ollama
   debugging rather than changing the assembler.

### 5. Debug Ollama and Semantic Kernel

1. Test Ollama directly: `ollama run qwen2.5:1.5b "Say hello"`.
2. Check `ollama ps` for a currently loaded model and CPU/memory pressure.
3. Check the Ollama HTTP endpoint and model name from `appsettings.json`.
4. If an HTTP 500 occurs, check Ollama logs and available memory.
5. If the request times out, increase `Ollama:TimeoutSeconds` or use a smaller
   model. The local model may need several minutes on CPU-only machines.
6. Confirm the completion adapter receives the expected assembled prompt.
7. Keep Ollama transport failures separate from Semantic Kernel orchestration:
   first test the Ollama adapter, then test the Semantic Kernel function.

### 6. Debug tests

1. Run only the test project:
   `dotnet test .\projects\01-context-assembler\ContextAssemblerEngine.Tests\ContextAssemblerEngine.Tests.csproj`
2. Read the failing assertion and identify whether it concerns prompt text,
   provider outcomes, overflow behavior, or ranking.
3. For deterministic failures, use explicit token counts and static providers.
   Avoid Ollama in unit tests so failures are not caused by local hardware.
4. Add a focused test before fixing a new behavior. Keep one test for one
   observable behavior.

## Common symptoms

- **No memory appears**: check the JSON file path, JSON shape, query terms,
  relevance, and provider outcome.
- **No retrieval appears**: check document location, query terms, minimum
  term match, provider outcome, and retrieval allocation.
- **Critical context overflow**: reduce mandatory text or increase the
  available prompt budget; do not silently drop critical chunks.
- **Optional chunk dropped**: compare whole-chunk token count with category
  allocation and available category budget.
- **Ollama times out**: local CPU speed, model size, memory pressure, and
  timeout settings may all be factors.
- **Ollama 500 or startup failure**: inspect Ollama logs and free memory;
  try a smaller installed model.
- **Build ambiguity or duplicate types**: confirm the runnable project
  references `src/ContextAssemblerEngine.Core` instead of containing copied
  reusable files.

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
