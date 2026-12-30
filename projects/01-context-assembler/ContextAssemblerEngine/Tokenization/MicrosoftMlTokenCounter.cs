using Microsoft.ML.Tokenizers;

namespace ContextAssemblerEngine.Tokenization;

public sealed class MicrosoftMlTokenCounter : ITokenCounter
{
    private readonly Tokenizer _tokenizer;

    public MicrosoftMlTokenCounter(Tokenizer tokenizer)
    {
        _tokenizer = tokenizer;
    }

    public int Count(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Math.Max(1, _tokenizer.CountTokens(text));
    }
}
