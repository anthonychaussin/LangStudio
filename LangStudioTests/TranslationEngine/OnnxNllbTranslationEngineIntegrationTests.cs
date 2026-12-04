using LangStudio.TranslationEngine;
using System.Text;

namespace LangStudioTests.TranslationEngine;

[TestClass]
[DoNotParallelize]
public class OnnxNllbTranslationEngineIntegrationTests
{
    private const string SourceEnglishText = "Adding this person to your favorites";
    private static OnnxNllbTranslationEngine? sharedEngine;
    private static string? unavailableReason;

    [ClassInitialize]
    public static void ClassInitialize(TestContext _)
    {
        try
        {
            var modelDirectory = ResolveModelDirectory();
            if (modelDirectory is null)
            {
                unavailableReason = "ONNX model directory was not found. Set LANGSTUDIO_NLLB_ONNX_DIR or place files under LangStudio/bin/*/net10.0-windows/models/nllb-onnx.";
                return;
            }

            sharedEngine = new OnnxNllbTranslationEngine(new OnnxNllbTranslationEngineOptions
            {
                EncoderModelPath = Path.Combine(modelDirectory, "encoder_model.onnx"),
                DecoderModelPath = Path.Combine(modelDirectory, "decoder_model.onnx"),
                DecoderWithPastModelPath = Path.Combine(modelDirectory, "decoder_with_past_model.onnx"),
                SentencePieceModelPath = Path.Combine(modelDirectory, "sentencepiece.bpe.model"),
                TokenizerJsonPath = Path.Combine(modelDirectory, "tokenizer.json"),
                MaxNewTokens = 96,
                PreferCpuExecutionProvider = true
            });
        }
        catch (Exception ex)
        {
            unavailableReason = $"Failed to initialize ONNX engine: {ex.Message}";
        }
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        sharedEngine?.Dispose();
    }

    [DataTestMethod]
    [DataRow("ita_Latn")]
    [DataRow("fra_Latn")]
    [DataRow("spa_Latn")]
    public async Task TranslateAsync_Should_NotProduceGibberishForLatinTargets(string targetLanguage)
    {
        var engine = RequireEngine();

        var result = await engine.TranslateAsync(new TranslationRequest(SourceEnglishText, "eng_Latn", targetLanguage));

        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Text), "Translation is empty.");
        Assert.AreNotEqual(SourceEnglishText, result.Text.Trim(), "Translation is identical to source text.");

        var analysis = AnalyzeText(result.Text);
        Assert.IsTrue(analysis.TotalLetters > 0, $"No letters detected in translation: '{result.Text}'");
        Assert.IsFalse(analysis.HasUnexpectedScript, $"Unexpected script detected for Latin target in translation: '{result.Text}'");
        Assert.IsTrue(
            analysis.LatinLetterRatio >= 0.95,
            $"Latin letter ratio too low ({analysis.LatinLetterRatio:P2}) for translation: '{result.Text}'");
    }

    [TestMethod]
    public async Task TranslateAsync_Should_VaryAcrossDifferentTargetLanguages()
    {
        var engine = RequireEngine();

        var it = await engine.TranslateAsync(new TranslationRequest(SourceEnglishText, "eng_Latn", "ita_Latn"));
        var fr = await engine.TranslateAsync(new TranslationRequest(SourceEnglishText, "eng_Latn", "fra_Latn"));
        var es = await engine.TranslateAsync(new TranslationRequest(SourceEnglishText, "eng_Latn", "spa_Latn"));

        var normalizedIt = Normalize(it.Text);
        var normalizedFr = Normalize(fr.Text);
        var normalizedEs = Normalize(es.Text);

        Assert.IsFalse(string.IsNullOrWhiteSpace(normalizedIt));
        Assert.IsFalse(string.IsNullOrWhiteSpace(normalizedFr));
        Assert.IsFalse(string.IsNullOrWhiteSpace(normalizedEs));

        Assert.AreNotEqual(normalizedIt, normalizedFr, "Italian and French translations are identical.");
        Assert.AreNotEqual(normalizedIt, normalizedEs, "Italian and Spanish translations are identical.");
        Assert.AreNotEqual(normalizedFr, normalizedEs, "French and Spanish translations are identical.");
    }

    private static OnnxNllbTranslationEngine RequireEngine()
    {
        if (sharedEngine is null)
        {
            Assert.Inconclusive(unavailableReason ?? "ONNX engine unavailable.");
        }

        return sharedEngine;
    }

    private static string? ResolveModelDirectory()
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var fromEnv = Environment.GetEnvironmentVariable("LANGSTUDIO_NLLB_ONNX_DIR");
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            candidates.Add(Path.GetFullPath(fromEnv));
        }

        foreach (var root in EnumerateAncestorDirectories(Directory.GetCurrentDirectory(), maxDepth: 8))
        {
            candidates.Add(Path.Combine(root, "LangStudio", "bin", "Debug", "net10.0-windows", "models", "nllb-onnx"));
            candidates.Add(Path.Combine(root, "LangStudio", "bin", "Release", "net10.0-windows", "models", "nllb-onnx"));
            candidates.Add(Path.Combine(root, "models", "nllb-onnx"));
        }

        foreach (var root in EnumerateAncestorDirectories(AppContext.BaseDirectory, maxDepth: 12))
        {
            candidates.Add(Path.Combine(root, "LangStudio", "bin", "Debug", "net10.0-windows", "models", "nllb-onnx"));
            candidates.Add(Path.Combine(root, "LangStudio", "bin", "Release", "net10.0-windows", "models", "nllb-onnx"));
            candidates.Add(Path.Combine(root, "models", "nllb-onnx"));
        }

        foreach (var candidate in candidates)
        {
            if (HasRequiredFiles(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumerateAncestorDirectories(string path, int maxDepth)
    {
        var current = new DirectoryInfo(Path.GetFullPath(path));
        var depth = 0;
        while (current is not null && depth <= maxDepth)
        {
            yield return current.FullName;
            current = current.Parent;
            depth++;
        }
    }

    private static bool HasRequiredFiles(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return false;
        }

        var required = new[]
        {
            "encoder_model.onnx",
            "decoder_model.onnx",
            "decoder_with_past_model.onnx",
            "sentencepiece.bpe.model",
            "tokenizer.json"
        };

        return required.All(file => File.Exists(Path.Combine(directory, file)));
    }

    private static string Normalize(string text)
    {
        return string.Join(' ', (text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim().ToLowerInvariant();
    }

    private static TextAnalysis AnalyzeText(string text)
    {
        var totalLetters = 0;
        var latinLetters = 0;
        var hasUnexpectedScript = false;

        foreach (var rune in text.EnumerateRunes())
        {
            if (!Rune.IsLetter(rune))
            {
                continue;
            }

            totalLetters++;
            if (IsLatinRune(rune))
            {
                latinLetters++;
                continue;
            }

            if (IsUnexpectedForLatinTargets(rune))
            {
                hasUnexpectedScript = true;
            }
        }

        var latinLetterRatio = totalLetters == 0 ? 0 : (double)latinLetters / totalLetters;
        return new TextAnalysis(totalLetters, latinLetterRatio, hasUnexpectedScript);
    }

    private static bool IsLatinRune(Rune rune)
    {
        return (rune.Value >= 0x0041 && rune.Value <= 0x024F)
            || (rune.Value >= 0x1E00 && rune.Value <= 0x1EFF);
    }

    private static bool IsUnexpectedForLatinTargets(Rune rune)
    {
        var value = rune.Value;

        return (value >= 0x0370 && value <= 0x03FF) // Greek
            || (value >= 0x0400 && value <= 0x052F) // Cyrillic
            || (value >= 0x0590 && value <= 0x05FF) // Hebrew
            || (value >= 0x0600 && value <= 0x06FF) // Arabic
            || (value >= 0x0900 && value <= 0x097F) // Devanagari
            || (value >= 0x0D80 && value <= 0x0DFF) // Sinhala
            || (value >= 0x1200 && value <= 0x137F) // Ethiopic
            || (value >= 0x3040 && value <= 0x30FF) // Kana
            || (value >= 0x4E00 && value <= 0x9FFF); // CJK
    }

    private readonly record struct TextAnalysis(int TotalLetters, double LatinLetterRatio, bool HasUnexpectedScript);
}
