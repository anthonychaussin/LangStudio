using LangStudio.Models;
using LangStudio.TranslationEngine;
using LangStudio.ViewModel;

namespace LangStudio.ViewModel.Tests
{
    [TestClass]
    public class MainViewModelTranslationTests
    {
        [TestMethod]
        public async Task TranslateSelectedEntryCommand_Should_FillMissingTranslations_ForSelectedNode()
        {
            var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.Text}-{request.TargetLanguage}"));
            var vm = CreateViewModel(engine);
            var entry = new TranslationEntry(["en", "fr", "es"], "app.title");
            entry.UpdateTranslation("en", "Hello");
            vm.Entries.Add(entry);
            vm.SelectedNode = new TranslationNode { Name = "title", Entry = entry };

            await vm.TranslateSelectedEntryCommand.ExecuteAsync(null);

            Assert.AreEqual("Hello", entry.Translations.First(t => t.Lang == "en").Text);
            Assert.AreEqual("Hello-fra_Latn", entry.Translations.First(t => t.Lang == "fr").Text);
            Assert.AreEqual("Hello-spa_Latn", entry.Translations.First(t => t.Lang == "es").Text);
            Assert.AreEqual(2, engine.Requests.Count);
        }

        [TestMethod]
        public async Task TranslateSelectedEntryCommand_Should_DoNothing_WhenNoSourceText()
        {
            var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.Text}-{request.TargetLanguage}"));
            var vm = CreateViewModel(engine);
            var entry = new TranslationEntry(["en", "fr"], "app.title");
            vm.Entries.Add(entry);
            vm.SelectedNode = new TranslationNode { Name = "title", Entry = entry };

            await vm.TranslateSelectedEntryCommand.ExecuteAsync(null);

            Assert.AreEqual(string.Empty, entry.Translations.First(t => t.Lang == "en").Text);
            Assert.AreEqual(string.Empty, entry.Translations.First(t => t.Lang == "fr").Text);
            Assert.AreEqual(0, engine.Requests.Count);
        }

        [TestMethod]
        public async Task TranslateSelectedEntryCommand_Should_UseExistingValue_NotKey()
        {
            var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.Text}-{request.TargetLanguage}"));
            var vm = CreateViewModel(engine);
            var entry = new TranslationEntry(["en", "fr"], "app.title");
            entry.UpdateTranslation("en", "Home");
            vm.Entries.Add(entry);
            vm.SelectedNode = new TranslationNode { Name = "title", Entry = entry };

            await vm.TranslateSelectedEntryCommand.ExecuteAsync(null);

            Assert.AreEqual(1, engine.Requests.Count);
            Assert.AreEqual("Home", engine.Requests[0].Text);
            Assert.AreNotEqual("app.title", engine.Requests[0].Text);
        }

        [TestMethod]
        public async Task TranslateMissingEntriesCommand_Should_FillAllMissingTranslations()
        {
            var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.Text}-{request.TargetLanguage}"));
            var vm = CreateViewModel(engine);

            var entry1 = new TranslationEntry(["en", "fr", "es"], "app.title");
            entry1.UpdateTranslation("en", "Hello");
            vm.Entries.Add(entry1);

            var entry2 = new TranslationEntry(["en", "fr", "es"], "app.subtitle");
            entry2.UpdateTranslation("fr", "Sous titre");
            vm.Entries.Add(entry2);

            await vm.TranslateMissingEntriesCommand.ExecuteAsync(null);

            Assert.AreEqual("Hello-fra_Latn", entry1.Translations.First(t => t.Lang == "fr").Text);
            Assert.AreEqual("Hello-spa_Latn", entry1.Translations.First(t => t.Lang == "es").Text);
            Assert.AreEqual("Sous titre-eng_Latn", entry2.Translations.First(t => t.Lang == "en").Text);
            Assert.AreEqual("Sous titre-spa_Latn", entry2.Translations.First(t => t.Lang == "es").Text);
            Assert.AreEqual(4, engine.Requests.Count);
        }

        [TestMethod]
        public async Task TranslateSelectedEntryCommand_Should_MapRegionalCodes_ToEngineCodes()
        {
            var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.SourceLanguage}->{request.TargetLanguage}"));
            var vm = CreateViewModel(engine);
            var entry = new TranslationEntry(["en-US", "fr-FR"], "app.title");
            entry.UpdateTranslation("en-US", "Home");
            vm.Entries.Add(entry);
            vm.SelectedNode = new TranslationNode { Name = "title", Entry = entry };

            await vm.TranslateSelectedEntryCommand.ExecuteAsync(null);

            Assert.AreEqual("eng_Latn->fra_Latn", entry.Translations.First(t => t.Lang == "fr-FR").Text);
        }

        [TestMethod]
        public async Task TranslateSelectedEntryCommand_Should_PreferEnglishValueAsSource_WhenAvailable()
        {
            var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.Text}|{request.SourceLanguage}|{request.TargetLanguage}"));
            var vm = CreateViewModel(engine);
            var entry = new TranslationEntry(["fr", "en", "es"], "app.title");
            entry.UpdateTranslation("fr", "Bonjour");
            entry.UpdateTranslation("en", "Hello");
            vm.Entries.Add(entry);
            vm.SelectedNode = new TranslationNode { Name = "title", Entry = entry };

            await vm.TranslateSelectedEntryCommand.ExecuteAsync(null);

            Assert.AreEqual(1, engine.Requests.Count);
            Assert.AreEqual("Hello", engine.Requests[0].Text);
            Assert.AreEqual("eng_Latn", engine.Requests[0].SourceLanguage);
            Assert.AreEqual("spa_Latn", engine.Requests[0].TargetLanguage);
        }

        [TestMethod]
        public async Task TranslateMissingEntriesCommand_Should_LeaveCompleteEntriesUntouched()
        {
            var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.Text}-{request.TargetLanguage}"));
            var vm = CreateViewModel(engine);

            var entry = new TranslationEntry(["en", "fr"], "app.title");
            entry.UpdateTranslation("en", "Hello");
            entry.UpdateTranslation("fr", "Bonjour");
            vm.Entries.Add(entry);

            await vm.TranslateMissingEntriesCommand.ExecuteAsync(null);

            Assert.AreEqual("Hello", entry.Translations.First(t => t.Lang == "en").Text);
            Assert.AreEqual("Bonjour", entry.Translations.First(t => t.Lang == "fr").Text);
            Assert.AreEqual(0, engine.Requests.Count);
        }

        [TestMethod]
        public async Task TranslateMissingEntriesCommand_Should_IgnoreEntriesWithoutSourceText()
        {
            var engine = new FakeTranslationEngine((request, _) => Task.FromResult($"{request.Text}-{request.TargetLanguage}"));
            var vm = CreateViewModel(engine);
            var entry = new TranslationEntry(["en", "fr"], "app.title");
            vm.Entries.Add(entry);

            await vm.TranslateMissingEntriesCommand.ExecuteAsync(null);

            Assert.AreEqual(0, engine.Requests.Count);
        }

        private static MainViewModel CreateViewModel(FakeTranslationEngine engine)
        {
            return new MainViewModel(
                translationEngine: engine,
                loadLastUsedFolder: false,
                notifier: (_, _, _) => { });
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
            {
                return Task.FromResult<IReadOnlyCollection<string>>(["en", "fr", "es"]);
            }

            public async Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default)
            {
                Requests.Add(request);
                var translatedText = await translate(request, cancellationToken);
                return new TranslationResult(translatedText, request.SourceLanguage, request.TargetLanguage, "fake-model");
            }
        }
    }
}
