using System.Text.RegularExpressions;
using DotNet.RAG.Application.Chunking;
using DotNet.RAG.Infrastructure.Chunking;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Chunking;

[TestFixture]
public sealed class SlidingWindowTextChunkerTests
{
    private static readonly Guid DocumentId = Guid.NewGuid();

    [Test]
    public void EmptyAndWhitespaceInputProduceNoChunks()
    {
        var chunker = CreateChunker();

        Assert.Multiple(() =>
        {
            Assert.That(chunker.Chunk(DocumentId, string.Empty, Options()), Is.Empty);
            Assert.That(chunker.Chunk(DocumentId, " \r\n\t ", Options()), Is.Empty);
        });
    }

    [Test]
    public void ShortTextProducesOneChunkWithFullOffsets()
    {
        const string text = "  hello world \n";
        var chunk = CreateChunker().Chunk(DocumentId, text, Options()).Single();

        Assert.Multiple(() =>
        {
            Assert.That(chunk.Content, Is.EqualTo(text));
            Assert.That(chunk.TokenCount, Is.EqualTo(2));
            Assert.That(chunk.StartOffset, Is.Zero);
            Assert.That(chunk.EndOffset, Is.EqualTo(text.Length));
        });
    }

    [Test]
    public void LargeTextRespectsTokenLimitAndOverlapsByConfiguredTokens()
    {
        var words = Enumerable.Range(0, 27).Select(index => $"word{index}").ToArray();
        var text = string.Join(' ', words);
        var chunks = CreateChunker().Chunk(DocumentId, text, Options(max: 7, overlap: 2, min: 2));
        var spans = Regex.Matches(text, @"\S+").Cast<Match>().ToArray();

        Assert.That(chunks.Count, Is.GreaterThan(1));
        Assert.That(chunks.All(chunk => chunk.TokenCount <= 7), Is.True);
        for (var index = 1; index < chunks.Count; index++)
        {
            var previous = TokenIndexesFor(chunks[index - 1], spans);
            var current = TokenIndexesFor(chunks[index], spans);
            Assert.That(previous.Intersect(current).Count(), Is.EqualTo(2));
        }

        AssertContentCoverage(text, chunks);
    }

    [Test]
    public void ParagraphAndSentenceBoundariesArePreferred()
    {
        const string paragraphText = "one two three\n\nfour five six seven eight";
        const string sentenceText = "one two three. four five six seven eight";
        var chunker = CreateChunker();

        var paragraphChunks = chunker.Chunk(DocumentId, paragraphText, Options(max: 5, overlap: 1, min: 1));
        var sentenceChunks = chunker.Chunk(DocumentId, sentenceText, Options(max: 5, overlap: 1, min: 1));

        Assert.That(paragraphChunks[0].Content, Does.Contain("\n\n"));
        Assert.That(paragraphChunks[0].TokenCount, Is.EqualTo(3));
        Assert.That(sentenceChunks[0].Content, Does.EndWith(". "));
        Assert.That(sentenceChunks[0].TokenCount, Is.EqualTo(3));
    }

    [Test]
    public void LargeParagraphAndSentenceFallBackToWordOrTokenBoundaries()
    {
        var paragraphText = string.Join(' ', Enumerable.Repeat("word", 12));
        var sentenceText = string.Join(' ', Enumerable.Repeat("word", 12)) + ".";
        var chunker = CreateChunker();

        foreach (var text in new[] { paragraphText, sentenceText })
        {
            var chunks = chunker.Chunk(DocumentId, text, Options(max: 4, overlap: 1, min: 1));
            Assert.That(chunks.All(chunk => chunk.TokenCount <= 4), Is.True);
            AssertContentCoverage(text, chunks);
        }
    }

    [Test]
    public void SmallTrailingFragmentIsKeptWhenMergingWouldExceedTheMaximum()
    {
        const string text = "one two three four five six seven eight nine ten";
        var chunks = CreateChunker().Chunk(DocumentId, text, Options(max: 5, overlap: 1, min: 4));

        Assert.That(chunks[^1].TokenCount, Is.LessThan(4));
        Assert.That(chunks.All(chunk => chunk.TokenCount <= 5), Is.True);
        AssertContentCoverage(text, chunks);
    }

    [Test]
    public void UnicodeTextKeepsExactOriginalOffsetsAndContent()
    {
        const string text = "こんにちは 世界。 Привет мир! مرحبا بالعالم 😀";
        var chunks = CreateChunker().Chunk(DocumentId, text, Options(max: 3, overlap: 1, min: 1));

        Assert.That(chunks.All(chunk => text.Substring(chunk.StartOffset, chunk.EndOffset - chunk.StartOffset) == chunk.Content), Is.True);
        AssertContentCoverage(text, chunks);
    }

    [Test]
    public void InvalidConfigurationIsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateChunker().Chunk(DocumentId, "text", Options(max: 2, overlap: 2, min: 0)));
    }

    [Test]
    public void OpenAiTokenizerCountsAndDecodesItsEncodedTokens()
    {
        const string text = "Hello, 世界! 😀";
        var tokenizer = new OpenAiTextTokenizer();
        var tokens = tokenizer.Encode(text);

        Assert.Multiple(() =>
        {
            Assert.That(tokenizer.CountTokens(text), Is.EqualTo(tokens.Count));
            Assert.That(tokenizer.Decode(tokens), Is.EqualTo(text));
            Assert.That(tokens.All(token => token.StartOffset >= 0 && token.EndOffset <= text.Length), Is.True);
        });
    }

    [Test]
    public void OpenAiTokenizerEnforcesConfiguredLimitForGeneratedChunks()
    {
        var text = string.Join(' ', Enumerable.Repeat("Internationalization tokenization multilingual 😀", 24));
        var tokenizer = new OpenAiTextTokenizer();
        var chunker = new SlidingWindowTextChunker(tokenizer);
        var chunks = chunker.Chunk(DocumentId, text, Options(max: 24, overlap: 5, min: 5));

        Assert.That(chunks.Count, Is.GreaterThan(1));
        Assert.That(chunks.All(chunk => chunk.TokenCount == tokenizer.CountTokens(chunk.Content) && chunk.TokenCount <= 24), Is.True);
        AssertContentCoverage(text, chunks);
    }

    private static SlidingWindowTextChunker CreateChunker() => new(new WordTokenizer());

    private static TextChunkingOptions Options(int max = 10, int overlap = 2, int min = 1) =>
        new() { MaxTokensPerChunk = max, OverlapTokens = overlap, MinTokensPerChunk = min };

    private static HashSet<int> TokenIndexesFor(TextChunk chunk, Match[] tokens) =>
        tokens.Select((token, index) => (token, index))
            .Where(item => item.token.Index >= chunk.StartOffset && item.token.Index < chunk.EndOffset)
            .Select(item => item.index)
            .ToHashSet();

    private static void AssertContentCoverage(string text, IReadOnlyList<TextChunk> chunks)
    {
        var coveredUntil = 0;
        foreach (var chunk in chunks)
        {
            Assert.That(chunk.StartOffset, Is.LessThanOrEqualTo(coveredUntil));
            Assert.That(chunk.Content, Is.EqualTo(text[chunk.StartOffset..chunk.EndOffset]));
            coveredUntil = Math.Max(coveredUntil, chunk.EndOffset);
        }

        Assert.That(coveredUntil, Is.EqualTo(text.Length));
    }

    private sealed class WordTokenizer : ITokenizer
    {
        private static readonly Regex TokenPattern = new(@"\S+", RegexOptions.Compiled);

        public int CountTokens(string text) => TokenPattern.Matches(text).Count;

        public IReadOnlyList<EncodedTextToken> Encode(string text) =>
            TokenPattern.Matches(text).Cast<Match>()
                .Select((match, index) => new EncodedTextToken(index, match.Index, match.Index + match.Length))
                .ToArray();

        public string Decode(IReadOnlyList<EncodedTextToken> tokens) => string.Join(' ', tokens.Select(token => token.Id));
    }
}
