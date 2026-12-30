using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace ContextAssemblerEngine.SemanticKernel;

public sealed class OllamaSemanticKernelAdapter
{
    private readonly Kernel _kernel;
    private readonly ICompletionAdapter _completionAdapter;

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
