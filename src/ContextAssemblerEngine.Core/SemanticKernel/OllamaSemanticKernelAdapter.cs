using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace ContextAssemblerEngine.SemanticKernel;

/// <summary>
/// Exposes Ollama completion through a Semantic Kernel function.
/// </summary>
/// <remarks>
/// Project 1 uses Semantic Kernel as an orchestration adapter even though the
/// underlying HTTP implementation remains the Ollama completion adapter. This
/// demonstrates how model execution can be introduced behind a kernel function
/// without changing the context assembler or providers.
/// </remarks>
public sealed class OllamaSemanticKernelAdapter
{
    private readonly Kernel _kernel;
    private readonly ICompletionAdapter _completionAdapter;

    /// <summary>
    /// Creates a kernel containing one <c>Ollama/Complete</c> function.
    /// </summary>
    public OllamaSemanticKernelAdapter(ICompletionAdapter completionAdapter)
    {
        _completionAdapter = completionAdapter;

        _kernel = Microsoft.SemanticKernel.Kernel.CreateBuilder().Build();
        var completionFunction = KernelFunctionFactory.CreateFromMethod(
            CompletePromptAsync,
            "Complete",
            "Completes a prompt with the configured Ollama model.");
        _kernel.Plugins.AddFromFunctions("Ollama", [completionFunction]);
    }

    /// <summary>
    /// Invokes the Semantic Kernel Ollama function with the supplied prompt.
    /// </summary>
    public Task<string?> CompleteAsync(
        string prompt,
        CancellationToken cancellationToken = default)
    {
        return _kernel.InvokeAsync<string>(
            "Ollama",
            "Complete",
            new KernelArguments
            {
                ["prompt"] = prompt
            },
            cancellationToken);
    }

    [Description("Completes a prompt with Ollama.")]
    private Task<string> CompletePromptAsync(
        [Description("The assembled prompt")] string prompt,
        CancellationToken cancellationToken)
    {
        return _completionAdapter.CompleteAsync(prompt, cancellationToken);
    }
}
