using DotNet.RAG.Application.Chunking;
using Microsoft.ML.Tokenizers;

namespace DotNet.RAG.Infrastructure.Chunking;

public sealed class OpenAiTextTokenizer : ITokenizer
{
    private readonly Tokenizer _tokenizer = TiktokenTokenizer.CreateForModel("text-embedding-3-small");

    public int CountTokens(string text) => _tokenizer.EncodeToIds(text).Count;

    public IReadOnlyList<EncodedTextToken> Encode(string text) =>
        _tokenizer.EncodeToTokens(text, out _)
            .Select(token => new EncodedTextToken(token.Id, token.Offset.Start.Value, token.Offset.End.Value))
            .ToArray();

    public string Decode(IReadOnlyList<EncodedTextToken> tokens) =>
        _tokenizer.Decode(tokens.Select(token => token.Id).ToArray());
}
