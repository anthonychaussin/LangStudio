using LangStudio.Models;

namespace LangStudio.Application.Abstractions;

public interface ITranslationWorkflow
{
    Task<int> TranslateMissingTranslationsForEntryAsync(TranslationEntry entry, CancellationToken cancellationToken = default);

    Task<int> TranslateMissingTranslationsForEntriesAsync(IEnumerable<TranslationEntry> entries, CancellationToken cancellationToken = default);
}
