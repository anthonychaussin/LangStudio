using LangStudio.Helpers;

namespace LangStudioTests.Helpers
{
    [TestClass]
    public class NllbLanguageCodeMapperTests
    {
        [TestMethod]
        [DataRow("fr", "fra_Latn")]
        [DataRow("en", "eng_Latn")]
        [DataRow("de", "deu_Latn")]
        [DataRow("ja", "jpn_Jpan")]
        [DataRow("ar", "arb_Arab")]
        [DataRow("ru", "rus_Cyrl")]
        [DataRow("pt", "por_Latn")]
        public void ToEngineLanguageCode_Should_MapBaseIsoCodes(string input, string expected)
        {
            var mapped = NllbLanguageCodeMapper.ToEngineLanguageCode(input);
            Assert.AreEqual(expected, mapped);
        }

        [TestMethod]
        [DataRow("fr-FR", "fra_Latn")]
        [DataRow("en-US", "eng_Latn")]
        [DataRow("pt-BR", "por_Latn")]
        [DataRow("zh-Hans", "zho_Hans")]
        [DataRow("zh-Hant", "zho_Hant")]
        [DataRow("sr-Latn", "srp_Latn")]
        [DataRow("sr-Cyrl", "srp_Cyrl")]
        [DataRow("pa-Guru", "pan_Guru")]
        public void ToEngineLanguageCode_Should_MapRegionalAndScriptCodes(string input, string expected)
        {
            var mapped = NllbLanguageCodeMapper.ToEngineLanguageCode(input);
            Assert.AreEqual(expected, mapped);
        }

        [TestMethod]
        public void ToEngineLanguageCode_Should_KeepFloresCodeAsIs()
        {
            var mapped = NllbLanguageCodeMapper.ToEngineLanguageCode("fra_Latn");
            Assert.AreEqual("fra_Latn", mapped);
        }

        [TestMethod]
        public void ToEngineLanguageCode_Should_KeepUnknownCodeAsIs()
        {
            var mapped = NllbLanguageCodeMapper.ToEngineLanguageCode("xx-YY");
            Assert.AreEqual("xx-YY", mapped);
        }
    }
}
