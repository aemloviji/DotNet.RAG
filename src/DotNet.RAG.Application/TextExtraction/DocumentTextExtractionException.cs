public sealed class DocumentTextExtractionException : Exception
{
    public DocumentTextExtractionException(string message, Exception? innerException = null)
        : base(message, innerException) { }
}
