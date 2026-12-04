using LangStudio.Application.Services;
using LangStudio.Models;

namespace LangStudioTests.Application;

[TestClass]
public class PreferredEnglishTranslationSourceResolverTests
{
    [TestMethod]
    public void FindSourceTranslation_Should_PreferEnglish_WhenAvailable()
    {
        var resolver = new PreferredEnglishTranslationSourceResolver();
        var entry = new TranslationEntry(["fr", "en", "es"], "app.title");
        entry.UpdateTranslation("fr", "Bonjour");
        entry.UpdateTranslation("en", "Hello");

        var source = resolver.FindSourceTranslation(entry);

        Assert.IsNotNull(source);
        Assert.AreEqual("en", source.Lang);
        Assert.AreEqual("Hello", source.Text);
    }

    [TestMethod]
    public void FindSourceTranslation_Should_FallbackToFirstPopulated_WhenEnglishMissing()
    {
        var resolver = new PreferredEnglishTranslationSourceResolver();
        var entry = new TranslationEntry(["fr", "es"], "app.title");
        entry.UpdateTranslation("fr", "Bonjour");

        var source = resolver.FindSourceTranslation(entry);

        Assert.IsNotNull(source);
        Assert.AreEqual("fr", source.Lang);
        Assert.AreEqual("Bonjour", source.Text);
    }
}
