namespace LangStudio.TranslationEngine;

public sealed class TranslationEngineException : Exception
{
    public TranslationEngineException(string message, Exception? innerException = null)
        : base(message, innerException) { }
}
