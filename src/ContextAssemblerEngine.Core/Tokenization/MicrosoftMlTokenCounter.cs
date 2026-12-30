using Microsoft.ML.Tokenizers;

namespace ContextAssemblerEngine.Tokenization;

/// <summary>
/// Counts tokens using Microsoft.ML.Tokenizers and exposes the result through
/// the model-independent <see cref="ITokenCounter"/> contract.
/// </summary>
/// <remarks>
/// The tokenizer supplied by the caller determines the vocabulary used for
/// counting. The assembler itself does not depend on this implementation,
/// allowing a model-specific tokenizer to be substituted later.
/// </remarks>
public sealed class MicrosoftMlTokenCounter : ITokenCounter
{
    private readonly Tokenizer _tokenizer;

    /// <summary>Creates a counter from an initialized tokenizer.</summary>
    public MicrosoftMlTokenCounter(Tokenizer tokenizer)
    {
        _tokenizer = tokenizer;
    }

    /// <summary>
    /// Returns the token count for <paramref name="text"/>. Empty text is
    /// counted as one token to keep chunk budgeting conservative and consistent.
    /// </summary>
    public int Count(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Math.Max(1, _tokenizer.CountTokens(text));
    }
}
