using LangStudio.Application.Abstractions;
using LangStudio.Application.Services;
using LangStudio.Models;
using LangStudio.TranslationEngine;

namespace LangStudioTests.Application;

[TestClass]
public class TranslationWorkflowTests
{
    [TestMethod]
    public async Task TranslateMissingTranslationsForEntryAsync_Should_TranslateOnlyMissingTargets()
    {
        var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.Text}-{request.TargetLanguage}"));
        var workflow = CreateWorkflow(engine);
        var entry = new TranslationEntry(["en", "fr", "es"], "app.title");
        entry.UpdateTranslation("en", "Home");

        var translated = await workflow.TranslateMissingTranslationsForEntryAsync(entry);

        Assert.AreEqual(2, translated);
        Assert.AreEqual("Home-fra_Latn", entry.Translations.First(t => t.Lang == "fr").Text);
        Assert.AreEqual("Home-spa_Latn", entry.Translations.First(t => t.Lang == "es").Text);
        Assert.AreEqual(2, engine.Requests.Count);
    }

    [TestMethod]
    public async Task TranslateMissingTranslationsForEntriesAsync_Should_AggregateCounts()
    {
        var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.Text}-{request.TargetLanguage}"));
        var workflow = CreateWorkflow(engine);

        var entry1 = new TranslationEntry(["en", "fr"], "a");
        entry1.UpdateTranslation("en", "A");

        var entry2 = new TranslationEntry(["en", "es"], "b");
        entry2.UpdateTranslation("en", "B");

        var translated = await workflow.TranslateMissingTranslationsForEntriesAsync([entry1, entry2]);

        Assert.AreEqual(2, translated);
        Assert.AreEqual("A-fra_Latn", entry1.Translations.First(t => t.Lang == "fr").Text);
        Assert.AreEqual("B-spa_Latn", entry2.Translations.First(t => t.Lang == "es").Text);
    }

    private static TranslationWorkflow CreateWorkflow(ITranslationEngine engine)
    {
        return new TranslationWorkflow(
            engine,
            new NllbLanguageCodeMapper(),
            new PreferredEnglishTranslationSourceResolver());
    }

    private sealed class FakeTranslationEngine : ITranslationEngine
    {
        private readonly Func<TranslationRequest, CancellationToken, Task<string>> translate;

        public FakeTranslationEngine(Func<TranslationRequest, CancellationToken, Task<string>> translate)
        {
            this.translate = translate;
        }

        public List<TranslationRequest> Requests { get; } = [];

        public Task<IReadOnlyCollection<string>> GetSupportedLanguagesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<string>>([]);

        public async Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            var translated = await translate(request, cancellationToken);
            return new TranslationResult(translated, request.SourceLanguage, request.TargetLanguage, "fake");
        }
    }
}
