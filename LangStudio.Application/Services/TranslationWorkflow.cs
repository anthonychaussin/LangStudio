using LangStudio.Application.Abstractions;
using LangStudio.Models;
using LangStudio.TranslationEngine;

namespace LangStudio.Application.Services;

public sealed class TranslationWorkflow : ITranslationWorkflow
{
    private readonly ITranslationEngine translationEngine;
    private readonly ILanguageCodeMapper languageCodeMapper;
    private readonly ITranslationSourceResolver sourceResolver;

    public TranslationWorkflow(
        ITranslationEngine translationEngine,
        ILanguageCodeMapper languageCodeMapper,
        ITranslationSourceResolver sourceResolver)
    {
        this.translationEngine = translationEngine ?? throw new ArgumentNullException(nameof(translationEngine));
        this.languageCodeMapper = languageCodeMapper ?? throw new ArgumentNullException(nameof(languageCodeMapper));
        this.sourceResolver = sourceResolver ?? throw new ArgumentNullException(nameof(sourceResolver));
    }

    public async Task<int> TranslateMissingTranslationsForEntryAsync(TranslationEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var source = sourceResolver.FindSourceTranslation(entry);
        if (source is null)
        {
            return 0;
        }

        var translatedCount = 0;
        foreach (var target in entry.Translations.Where(t => string.IsNullOrWhiteSpace(t.Text) && !string.IsNullOrWhiteSpace(t.Lang)))
        {
            var result = await translationEngine.TranslateAsync(
                new TranslationRequest(
                    source.Text,
                    languageCodeMapper.ToEngineLanguageCode(source.Lang),
                    languageCodeMapper.ToEngineLanguageCode(target.Lang)),
                cancellationToken).ConfigureAwait(false);

            target.Text = result.Text;
            translatedCount++;
        }

        return translatedCount;
    }

    public async Task<int> TranslateMissingTranslationsForEntriesAsync(IEnumerable<TranslationEntry> entries, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var translatedCount = 0;
        foreach (var entry in entries)
        {
            translatedCount += await TranslateMissingTranslationsForEntryAsync(entry, cancellationToken).ConfigureAwait(false);
        }

        return translatedCount;
    }
}
