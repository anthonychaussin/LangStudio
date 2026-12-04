using LangStudio.TranslationEngine;

namespace LangStudioTests.TranslationEngine
{
    [TestClass]
    public class NllbTranslationEngineOptionsTests
    {
        [TestMethod]
        public void Options_Should_UseDefaultModel()
        {
            var options = new NllbTranslationEngineOptions();

            Assert.AreEqual("facebook/nllb-200-distilled-600M", options.Model);
        }

        [TestMethod]
        public void Options_Should_UseEmptySupportedLanguagesByDefault()
        {
            var options = new NllbTranslationEngineOptions();

            Assert.IsNotNull(options.SupportedLanguages);
            Assert.AreEqual(0, options.SupportedLanguages.Count);
        }

        [TestMethod]
        public void Options_Should_HaveNullLocalTranslatorByDefault()
        {
            var options = new NllbTranslationEngineOptions();

            Assert.IsNull(options.LocalTranslateAsync);
        }
    }
}
