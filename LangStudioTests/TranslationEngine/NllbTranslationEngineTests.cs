using LangStudio.TranslationEngine;

namespace LangStudioTests.TranslationEngine
{
    [TestClass]
    public class NllbTranslationEngineTests
    {
        [TestMethod]
        public void Constructor_Should_Throw_WhenOptionsAreNull()
        {
            Assert.ThrowsException<ArgumentNullException>(() => _ = new NllbTranslationEngine(null!));
        }

        [TestMethod]
        public async Task TranslateAsync_Should_ReturnTranslatedText()
        {
            var engine = CreateEngine((_, _) => Task.FromResult("Hello"));

            var result = await engine.TranslateAsync(new TranslationRequest("Bonjour", "fra_Latn", "eng_Latn"));

            Assert.AreEqual("Hello", result.Text);
            Assert.AreEqual("fra_Latn", result.SourceLanguage);
            Assert.AreEqual("eng_Latn", result.TargetLanguage);
            Assert.AreEqual("facebook/nllb-200-distilled-600M", result.Model);
        }

        [TestMethod]
        public async Task TranslateAsync_Should_UseConfiguredModelInResult()
        {
            var engine = new NllbTranslationEngine(new NllbTranslationEngineOptions
            {
                Model = "custom-local-nllb",
                SupportedLanguages = ["fra_Latn", "eng_Latn"],
                LocalTranslateAsync = (_, _) => Task.FromResult("Hello")
            });

            var result = await engine.TranslateAsync(new TranslationRequest("Bonjour", "fra_Latn", "eng_Latn"));

            Assert.AreEqual("custom-local-nllb", result.Model);
        }

        [TestMethod]
        public async Task TranslateAsync_Should_InvokeLocalTranslatorOnce()
        {
            var callCount = 0;
            var engine = CreateEngine((_, _) =>
            {
                callCount++;
                return Task.FromResult("Hello");
            });

            _ = await engine.TranslateAsync(new TranslationRequest("Bonjour", "fra_Latn", "eng_Latn"));

            Assert.AreEqual(1, callCount);
        }

        [TestMethod]
        public async Task TranslateAsync_Should_PassRequestToLocalTranslator()
        {
            TranslationRequest? receivedRequest = null;
            var engine = CreateEngine((request, _) =>
            {
                receivedRequest = request;
                return Task.FromResult("Hello");
            });

            var originalRequest = new TranslationRequest("Bonjour", "fra_Latn", "eng_Latn");

            _ = await engine.TranslateAsync(originalRequest);

            Assert.IsNotNull(receivedRequest);
            Assert.AreEqual(originalRequest.Text, receivedRequest.Text);
            Assert.AreEqual(originalRequest.SourceLanguage, receivedRequest.SourceLanguage);
            Assert.AreEqual(originalRequest.TargetLanguage, receivedRequest.TargetLanguage);
        }

        [TestMethod]
        public async Task TranslateAsync_Should_PassCancellationTokenToLocalTranslator()
        {
            CancellationToken capturedToken = default;
            var engine = CreateEngine((_, token) =>
            {
                capturedToken = token;
                return Task.FromResult("Hello");
            });

            using var cts = new CancellationTokenSource();
            var expectedToken = cts.Token;
            _ = await engine.TranslateAsync(new TranslationRequest("Bonjour", "fra_Latn", "eng_Latn"), expectedToken);

            Assert.AreEqual(expectedToken, capturedToken);
        }

        [TestMethod]
        public async Task TranslateAsync_Should_Throw_WhenLocalTranslatorIsMissing()
        {
            var engine = new NllbTranslationEngine(new NllbTranslationEngineOptions
            {
                Model = "facebook/nllb-200-distilled-600M",
                SupportedLanguages = ["fra_Latn", "eng_Latn"]
            });

            var ex = await Assert.ThrowsExceptionAsync<TranslationEngineException>(
                () => engine.TranslateAsync(new TranslationRequest("Bonjour", "fra_Latn", "eng_Latn")));

            StringAssert.Contains(ex.Message, "not configured");
        }

        [TestMethod]
        public async Task TranslateAsync_Should_PropagateLocalTranslatorException()
        {
            var engine = CreateEngine((_, _) => throw new InvalidOperationException("local failure"));

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(
                () => engine.TranslateAsync(new TranslationRequest("Bonjour", "fra_Latn", "eng_Latn")));
        }

        [TestMethod]
        public async Task TranslateAsync_Should_PropagateCancellationExceptionFromLocalTranslator()
        {
            var engine = CreateEngine((_, token) => Task.FromCanceled<string>(token));
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsExceptionAsync<TaskCanceledException>(
                () => engine.TranslateAsync(new TranslationRequest("Bonjour", "fra_Latn", "eng_Latn"), cts.Token));
        }

        [TestMethod]
        public async Task TranslateAsync_Should_Throw_WhenRequestIsNull()
        {
            var engine = CreateEngine((_, _) => Task.FromResult("Hello"));

            await Assert.ThrowsExceptionAsync<ArgumentNullException>(
                () => engine.TranslateAsync(null!));
        }

        [TestMethod]
        public async Task TranslateAsync_Should_Throw_WhenTextIsEmpty()
        {
            var engine = CreateEngine((request, _) => Task.FromResult(request.Text));

            var ex = await Assert.ThrowsExceptionAsync<ArgumentException>(
                () => engine.TranslateAsync(new TranslationRequest(string.Empty, "fra_Latn", "eng_Latn")));

            Assert.AreEqual("request", ex.ParamName);
        }

        [TestMethod]
        public async Task TranslateAsync_Should_Throw_WhenTextIsWhitespace()
        {
            var engine = CreateEngine((request, _) => Task.FromResult(request.Text));

            await Assert.ThrowsExceptionAsync<ArgumentException>(
                () => engine.TranslateAsync(new TranslationRequest("   ", "fra_Latn", "eng_Latn")));
        }

        [TestMethod]
        public async Task TranslateAsync_Should_Throw_WhenSourceLanguageIsEmpty()
        {
            var engine = CreateEngine((request, _) => Task.FromResult(request.Text));

            await Assert.ThrowsExceptionAsync<ArgumentException>(
                () => engine.TranslateAsync(new TranslationRequest("Bonjour", string.Empty, "eng_Latn")));
        }

        [TestMethod]
        public async Task TranslateAsync_Should_Throw_WhenSourceLanguageIsWhitespace()
        {
            var engine = CreateEngine((request, _) => Task.FromResult(request.Text));

            await Assert.ThrowsExceptionAsync<ArgumentException>(
                () => engine.TranslateAsync(new TranslationRequest("Bonjour", " ", "eng_Latn")));
        }

        [TestMethod]
        public async Task TranslateAsync_Should_Throw_WhenTargetLanguageIsEmpty()
        {
            var engine = CreateEngine((request, _) => Task.FromResult(request.Text));

            await Assert.ThrowsExceptionAsync<ArgumentException>(
                () => engine.TranslateAsync(new TranslationRequest("Bonjour", "fra_Latn", string.Empty)));
        }

        [TestMethod]
        public async Task TranslateAsync_Should_Throw_WhenTargetLanguageIsWhitespace()
        {
            var engine = CreateEngine((request, _) => Task.FromResult(request.Text));

            await Assert.ThrowsExceptionAsync<ArgumentException>(
                () => engine.TranslateAsync(new TranslationRequest("Bonjour", "fra_Latn", "   ")));
        }

        [TestMethod]
        public async Task GetSupportedLanguagesAsync_Should_ReturnConfiguredLanguages()
        {
            var engine = new NllbTranslationEngine(new NllbTranslationEngineOptions
            {
                Model = "facebook/nllb-200-distilled-600M",
                SupportedLanguages = ["fra_Latn", "eng_Latn"],
                LocalTranslateAsync = (request, _) => Task.FromResult(request.Text)
            });

            var languages = await engine.GetSupportedLanguagesAsync();

            CollectionAssert.AreEqual(new[] { "fra_Latn", "eng_Latn" }, languages.ToArray());
        }

        [TestMethod]
        public async Task GetSupportedLanguagesAsync_Should_ReturnEmpty_WhenNoLanguagesConfigured()
        {
            var engine = CreateEngine((request, _) => Task.FromResult(request.Text));

            var languages = await engine.GetSupportedLanguagesAsync();

            Assert.AreEqual(0, languages.Count);
        }

        [TestMethod]
        public async Task GetSupportedLanguagesAsync_Should_Throw_WhenCancellationIsRequested()
        {
            var engine = CreateEngine((request, _) => Task.FromResult(request.Text));
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsExceptionAsync<OperationCanceledException>(
                () => engine.GetSupportedLanguagesAsync(cts.Token));
        }

        private static NllbTranslationEngine CreateEngine(Func<TranslationRequest, CancellationToken, Task<string>> localTranslateAsync)
        {
            return new NllbTranslationEngine(new NllbTranslationEngineOptions
            {
                Model = "facebook/nllb-200-distilled-600M",
                SupportedLanguages = [],
                LocalTranslateAsync = localTranslateAsync
            });
        }
    }
}
