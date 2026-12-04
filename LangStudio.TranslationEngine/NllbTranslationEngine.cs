namespace LangStudio.TranslationEngine;

public sealed class NllbTranslationEngine : ITranslationEngine
{
    private readonly NllbTranslationEngineOptions options;

    public NllbTranslationEngine(NllbTranslationEngineOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<IReadOnlyCollection<string>> GetSupportedLanguagesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(options.SupportedLanguages);
    }

    public async Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);

        if (options.LocalTranslateAsync is null)
        {
            throw new TranslationEngineException("Local translator delegate is not configured.");
        }

        return new TranslationResult(
            await options.LocalTranslateAsync(request, cancellationToken).ConfigureAwait(false),
            request.SourceLanguage,
            request.TargetLanguage,
            options.Model);
    }

    private static void ValidateRequest(TranslationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            throw new ArgumentException("Translation text cannot be empty.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.SourceLanguage))
        {
            throw new ArgumentException("Source language cannot be empty.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.TargetLanguage))
        {
            throw new ArgumentException("Target language cannot be empty.", nameof(request));
        }
    }
}
