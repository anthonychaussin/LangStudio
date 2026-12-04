using LangStudio.Models;

namespace LangStudio.Application.Abstractions;

public interface ITranslationSourceResolver
{
    TranslationLine? FindSourceTranslation(TranslationEntry entry);
}
