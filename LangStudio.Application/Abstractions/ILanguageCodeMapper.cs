namespace LangStudio.Application.Abstractions;

public interface ILanguageCodeMapper
{
    string ToEngineLanguageCode(string languageCode);
}
