using DotNet.RAG.Application.Chunking;

namespace DotNet.RAG.Infrastructure.Chunking;

public sealed class SlidingWindowTextChunker(ITokenizer tokenizer) : ITextChunker
{
    public IReadOnlyList<TextChunk> Chunk(Guid documentId, string text, TextChunkingOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(options);
        if (documentId == Guid.Empty)
            throw new ArgumentException("Document ID is required.", nameof(documentId));
        if (!options.IsValid)
            throw new ArgumentException("Chunking options are invalid.", nameof(options));

        var tokens = tokenizer.Encode(text);
        if (tokens.Count == 0)
            return [];

        ValidateTokenOffsets(tokens, text.Length);

        var chunks = new List<TextChunk>();
        var start = 0;
        while (start < tokens.Count)
        {
            var windowStart = start;
            var maxEnd = Math.Min(start + options.MaxTokensPerChunk, tokens.Count);
            var end = tokens.Count - start <= options.MaxTokensPerChunk
                ? tokens.Count
                : SelectBoundary(text, tokens, start, maxEnd, options);

            var chunk = CreateChunk(documentId, text, tokens, start, end, chunks.Count);
            while (chunk.TokenCount > options.MaxTokensPerChunk && end > start + 1)
            {
                end--;
                chunk = CreateChunk(documentId, text, tokens, start, end, chunks.Count);
            }

            if (chunk.TokenCount > options.MaxTokensPerChunk)
                throw new InvalidOperationException("The tokenizer produced a chunk larger than the configured maximum.");

            chunks.Add(chunk);
            if (end == tokens.Count)
                break;

            start = end - options.OverlapTokens;
            if (start <= windowStart)
                throw new InvalidOperationException("Chunking failed to advance the token window.");
        }

        MergeSmallTrailingChunk(text, chunks, options);
        return chunks;
    }

    private TextChunk CreateChunk(
        Guid documentId,
        string text,
        IReadOnlyList<EncodedTextToken> tokens,
        int start,
        int end,
        int chunkIndex)
    {
        var startOffset = start == 0 ? 0 : tokens[start].StartOffset;
        var endOffset = end == tokens.Count ? text.Length : tokens[end].StartOffset;
        var content = text[startOffset..endOffset];
        return new TextChunk(
            documentId,
            chunkIndex,
            content,
            tokenizer.CountTokens(content),
            startOffset,
            endOffset);
    }

    private static int SelectBoundary(
        string text,
        IReadOnlyList<EncodedTextToken> tokens,
        int start,
        int maxEnd,
        TextChunkingOptions options)
    {
        var minimumEnd = start + Math.Max(1, Math.Max(options.MinTokensPerChunk, options.OverlapTokens + 1));
        minimumEnd = Math.Min(minimumEnd, maxEnd);

        for (var end = maxEnd; end >= minimumEnd; end--)
            if (IsParagraphBoundary(text, tokens, end))
                return end;

        for (var end = maxEnd; end >= minimumEnd; end--)
            if (IsSentenceBoundary(text, tokens, end))
                return end;

        for (var end = maxEnd; end >= minimumEnd; end--)
            if (IsWordBoundary(text, tokens, end))
                return end;

        return maxEnd;
    }

    private static bool IsParagraphBoundary(string text, IReadOnlyList<EncodedTextToken> tokens, int end)
    {
        if (end >= tokens.Count)
            return false;

        var lineBreaks = 0;
        for (var index = tokens[end].StartOffset - 1; index >= 0; index--)
        {
            var current = text[index];
            if (current == '\n')
            {
                lineBreaks++;
                if (lineBreaks == 2)
                    return true;
            }
            else if (!char.IsWhiteSpace(current))
            {
                break;
            }
        }

        return false;
    }

    private static bool IsSentenceBoundary(string text, IReadOnlyList<EncodedTextToken> tokens, int end)
    {
        if (end >= tokens.Count)
            return false;

        var index = tokens[end].StartOffset - 1;
        while (index >= 0 && (char.IsWhiteSpace(text[index]) || IsClosingPunctuation(text[index])))
            index--;

        return index >= 0 && text[index] is '.' or '!' or '?' or '\u3002' or '\uff01' or '\uff1f';
    }

    private static bool IsClosingPunctuation(char value) =>
        value is '"' or '\'' or ')' or ']' or '}' or '\u2019' or '\u201d';

    private static bool IsWordBoundary(string text, IReadOnlyList<EncodedTextToken> tokens, int end)
    {
        if (end >= tokens.Count)
            return false;

        var left = tokens[end - 1].EndOffset - 1;
        var right = tokens[end].StartOffset;
        if (right > left + 1)
            return true;
        if (left < 0 || right >= text.Length)
            return true;

        return !(char.IsLetterOrDigit(text[left]) && char.IsLetterOrDigit(text[right]));
    }

    private TextChunk CreateMergedChunk(string text, TextChunk chunk)
    {
        var content = text[chunk.StartOffset..];
        return chunk with
        {
            Content = content,
            TokenCount = tokenizer.CountTokens(content),
            EndOffset = text.Length
        };
    }

    private void MergeSmallTrailingChunk(string text, List<TextChunk> chunks, TextChunkingOptions options)
    {
        if (chunks.Count < 2 || chunks[^1].TokenCount >= options.MinTokensPerChunk)
            return;

        var previous = CreateMergedChunk(text, chunks[^2]);
        if (previous.TokenCount <= options.MaxTokensPerChunk)
        {
            chunks[^2] = previous;
            chunks.RemoveAt(chunks.Count - 1);
        }
    }

    private static void ValidateTokenOffsets(IReadOnlyList<EncodedTextToken> tokens, int textLength)
    {
        var previousEnd = 0;
        foreach (var token in tokens)
        {
            if (token.StartOffset < previousEnd ||
                token.EndOffset <= token.StartOffset ||
                token.EndOffset > textLength)
            {
                throw new InvalidOperationException("The tokenizer returned invalid text offsets.");
            }

            previousEnd = token.EndOffset;
        }
    }
}
