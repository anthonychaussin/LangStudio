using LangStudio.Application.Abstractions;
using LangStudio.Models;

namespace LangStudio.Application.Services;

public sealed class PreferredEnglishTranslationSourceResolver : ITranslationSourceResolver
{
    public TranslationLine? FindSourceTranslation(TranslationEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var populatedTranslations = entry.Translations.Where(t =>
            !string.IsNullOrWhiteSpace(t.Lang) &&
            !string.IsNullOrWhiteSpace(t.Text));

        var englishSource = populatedTranslations.FirstOrDefault(t => IsEnglishLanguageCode(t.Lang));
        if (englishSource is not null)
        {
            return englishSource;
        }

        return populatedTranslations.FirstOrDefault();
    }

    private static bool IsEnglishLanguageCode(string languageCode)
    {
        var trimmedCode = languageCode.Trim();
        if (trimmedCode.Equals("eng_Latn", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var normalized = trimmedCode.Replace('_', '-');
        return normalized.Equals("en", StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith("en-", StringComparison.OrdinalIgnoreCase);
    }
}
