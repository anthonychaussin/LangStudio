namespace LangStudio.TranslationEngine;

public sealed record TranslationResult(
    string Text,
    string SourceLanguage,
    string TargetLanguage,
    string Model);
