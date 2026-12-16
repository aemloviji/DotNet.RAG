namespace DotNet.RAG.Application.Chunking;

public interface ITokenizer
{
    int CountTokens(string text);
    IReadOnlyList<EncodedTextToken> Encode(string text);
    string Decode(IReadOnlyList<EncodedTextToken> tokens);
}
