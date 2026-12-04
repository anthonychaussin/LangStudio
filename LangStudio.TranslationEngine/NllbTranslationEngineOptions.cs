namespace LangStudio.TranslationEngine;

public sealed class NllbTranslationEngineOptions
{
    public string Model { get; init; } = "facebook/nllb-200-distilled-600M";

    public IReadOnlyCollection<string> SupportedLanguages { get; init; } = [];

    public Func<TranslationRequest, CancellationToken, Task<string>>? LocalTranslateAsync { get; init; }
}
