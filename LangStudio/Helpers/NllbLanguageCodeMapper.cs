using LangStudio.Application.Abstractions;

namespace LangStudio.Helpers
{
    public static class NllbLanguageCodeMapper
    {
        private static readonly ILanguageCodeMapper Mapper = new LangStudio.Application.Services.NllbLanguageCodeMapper();

        public static string ToEngineLanguageCode(string languageCode)
            => Mapper.ToEngineLanguageCode(languageCode);
    }
}
