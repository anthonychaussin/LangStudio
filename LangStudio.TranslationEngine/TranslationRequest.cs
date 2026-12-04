namespace LangStudio.TranslationEngine;

public sealed record TranslationRequest(
    string Text,
    string SourceLanguage,
    string TargetLanguage);
