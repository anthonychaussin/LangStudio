namespace LangStudio.TranslationEngine;

public interface ITranslationEngine
{
    Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<string>> GetSupportedLanguagesAsync(CancellationToken cancellationToken = default);
}
