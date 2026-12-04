using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System.Text.Json;
using Tokenizers.DotNet;

namespace LangStudio.TranslationEngine;

public sealed class OnnxNllbTranslationEngine : ITranslationEngine, IDisposable
{
    private readonly OnnxNllbTranslationEngineOptions options;
    private readonly InferenceSession encoderSession;
    private readonly InferenceSession decoderSession;
    private readonly Tokenizer tokenizer;
    private readonly IReadOnlyDictionary<string, int> languageTokenIds;
    private readonly HashSet<int> specialTokenIds;
    private bool disposed;

    public OnnxNllbTranslationEngine(OnnxNllbTranslationEngineOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));

        ValidateFileExists(options.EncoderModelPath, nameof(options.EncoderModelPath));
        ValidateFileExists(options.DecoderModelPath, nameof(options.DecoderModelPath));
        ValidateFileExists(options.DecoderWithPastModelPath, nameof(options.DecoderWithPastModelPath));
        ValidateFileExists(options.TokenizerJsonPath, nameof(options.TokenizerJsonPath));

        var sessionOptions = CreateSessionOptions(options.PreferCpuExecutionProvider);
        encoderSession = new InferenceSession(options.EncoderModelPath, sessionOptions);
        decoderSession = new InferenceSession(options.DecoderModelPath, sessionOptions);

        tokenizer = new Tokenizer(options.TokenizerJsonPath);
        (languageTokenIds, specialTokenIds) = LoadLanguageTokenIds(options.TokenizerJsonPath);
    }

    public Task<IReadOnlyCollection<string>> GetSupportedLanguagesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyCollection<string>>(languageTokenIds.Keys.OrderBy(static x => x).ToArray());
    }

    public Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);
        cancellationToken.ThrowIfCancellationRequested();

        var sourceLanguageTokenId = ResolveLanguageTokenId(request.SourceLanguage);
        var targetLanguageTokenId = ResolveLanguageTokenId(request.TargetLanguage);

        var encoderInputIds = BuildEncoderInputIds(request.Text, sourceLanguageTokenId);
        var encoderHiddenStates = RunEncoder(encoderInputIds);
        var generatedTokenIds = GenerateTokens(encoderHiddenStates, encoderInputIds.Count, targetLanguageTokenId, cancellationToken);
        var translatedText = DecodeTokenIds(generatedTokenIds);

        return Task.FromResult(new TranslationResult(
            translatedText,
            request.SourceLanguage,
            request.TargetLanguage,
            "nllb-onnx-local"));
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        encoderSession.Dispose();
        decoderSession.Dispose();
        disposed = true;
    }

    private IReadOnlyList<int> BuildEncoderInputIds(string text, int sourceLanguageTokenId)
    {
        var encoded = tokenizer.Encode(text).Select(static tokenId => unchecked((int)tokenId)).ToList();
        if (encoded.Count == 0)
        {
            throw new TranslationEngineException("Tokenizer produced an empty input sequence.");
        }

        if (specialTokenIds.Contains(encoded[0]))
        {
            encoded[0] = sourceLanguageTokenId;
        }
        else
        {
            encoded.Insert(0, sourceLanguageTokenId);
        }

        if (encoded[^1] != options.EndOfSequenceTokenId)
        {
            encoded.Add(options.EndOfSequenceTokenId);
        }

        return encoded;
    }

    private static SessionOptions CreateSessionOptions(bool preferCpuExecutionProvider)
    {
        var sessionOptions = new SessionOptions();
        if (preferCpuExecutionProvider)
        {
            sessionOptions.AppendExecutionProvider_CPU();
        }

        return sessionOptions;
    }

    private DenseTensor<float> RunEncoder(IReadOnlyList<int> encoderInputIds)
    {
        var inputIdsTensor = CreateInt64Tensor(encoderInputIds);
        var attentionMaskTensor = CreateAttentionMask(encoderInputIds.Count);

        var inputNames = encoderSession.InputMetadata.Keys.ToList();
        var inputIdName = ResolveInputName(inputNames, ["input_ids"]);
        var attentionMaskName = ResolveInputName(inputNames, ["attention_mask"]);

        using var results = encoderSession.Run(
            [
                NamedOnnxValue.CreateFromTensor(inputIdName, inputIdsTensor),
                NamedOnnxValue.CreateFromTensor(attentionMaskName, attentionMaskTensor)
            ]);

        var output = results.FirstOrDefault(outputNode =>
            outputNode.Name.Contains("last_hidden_state", StringComparison.OrdinalIgnoreCase)
            || outputNode.Name.Contains("encoder", StringComparison.OrdinalIgnoreCase))
            ?? results.First();

        return CloneTensor(output.AsTensor<float>());
    }

    private List<int> GenerateTokens(
        DenseTensor<float> encoderHiddenStates,
        int encoderSequenceLength,
        int targetLanguageTokenId,
        CancellationToken cancellationToken)
    {
        var decoderStartTokenId = options.EndOfSequenceTokenId;
        var decoderInputIds = new List<int> { decoderStartTokenId, targetLanguageTokenId };
        var generated = new List<int>();

        for (var step = 0; step < options.MaxNewTokens; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var logits = RunDecoder(decoderInputIds, encoderHiddenStates, encoderSequenceLength);
            var nextTokenId = ArgMaxOnLastToken(logits);
            if (nextTokenId == options.EndOfSequenceTokenId)
            {
                break;
            }

            generated.Add(nextTokenId);
            decoderInputIds.Add(nextTokenId);
        }

        return generated;
    }

    private Tensor<float> RunDecoder(
        IReadOnlyList<int> decoderInputIds,
        DenseTensor<float> encoderHiddenStates,
        int encoderSequenceLength)
    {
        var decoderInputName = ResolveInputName(decoderSession.InputMetadata.Keys, ["input_ids", "decoder_input_ids"]);
        var encoderHiddenStatesInputName = ResolveInputName(decoderSession.InputMetadata.Keys, ["encoder_hidden_states", "encoder_outputs"]);
        var encoderAttentionMaskInputName = ResolveInputName(decoderSession.InputMetadata.Keys, ["encoder_attention_mask", "attention_mask"]);

        using var outputs = decoderSession.Run(
            [
                NamedOnnxValue.CreateFromTensor(decoderInputName, CreateInt64Tensor(decoderInputIds)),
                NamedOnnxValue.CreateFromTensor(encoderHiddenStatesInputName, encoderHiddenStates),
                NamedOnnxValue.CreateFromTensor(encoderAttentionMaskInputName, CreateAttentionMask(encoderSequenceLength))
            ]);

        return CloneTensor(ResolveLogits(outputs).AsTensor<float>());
    }

    private string DecodeTokenIds(IReadOnlyList<int> tokenIds)
    {
        if (tokenIds.Count == 0)
        {
            return string.Empty;
        }

        var filtered = tokenIds.Where(id => !specialTokenIds.Contains(id) && id != options.EndOfSequenceTokenId).ToArray();
        if (filtered.Length == 0)
        {
            return string.Empty;
        }

        return tokenizer.Decode(filtered.Select(static id => unchecked((uint)id)).ToArray()).Trim();
    }

    private int ResolveLanguageTokenId(string languageCode)
    {
        if (languageTokenIds.TryGetValue(languageCode, out var tokenId))
        {
            return tokenId;
        }

        throw new TranslationEngineException(
            $"Unable to resolve language token id for '{languageCode}'. " +
            "Ensure tokenizer.json contains this language code token.");
    }

    private static (IReadOnlyDictionary<string, int>, HashSet<int>) LoadLanguageTokenIds(string tokenizerJsonPath)
    {
        var languageMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var tokenIdSet = new HashSet<int>();

        using var stream = File.OpenRead(tokenizerJsonPath);
        using var document = JsonDocument.Parse(stream);
        if (!document.RootElement.TryGetProperty("added_tokens", out var addedTokens)
            || addedTokens.ValueKind != JsonValueKind.Array)
        {
            return (languageMap, tokenIdSet);
        }

        foreach (var token in addedTokens.EnumerateArray())
        {
            if (!token.TryGetProperty("content", out var contentNode)
                || contentNode.ValueKind != JsonValueKind.String
                || !token.TryGetProperty("id", out var idNode)
                || idNode.ValueKind != JsonValueKind.Number)
            {
                continue;
            }

            var content = contentNode.GetString();
            if (string.IsNullOrWhiteSpace(content))
            {
                continue;
            }

            var id = idNode.GetInt32();
            if (content.Contains('_'))
            {
                languageMap[content] = id;
            }

            tokenIdSet.Add(id);
        }

        return (languageMap, tokenIdSet);
    }

    private static DenseTensor<long> CreateInt64Tensor(IReadOnlyList<int> ids)
    {
        var values = ids.Select(static id => (long)id).ToArray();
        return new DenseTensor<long>(values, [1, ids.Count]);
    }

    private static DenseTensor<long> CreateAttentionMask(int sequenceLength)
    {
        var mask = Enumerable.Repeat(1L, sequenceLength).ToArray();
        return new DenseTensor<long>(mask, [1, sequenceLength]);
    }

    private static int ArgMaxOnLastToken(Tensor<float> logits)
    {
        var dimensions = logits.Dimensions.ToArray();
        if (dimensions.Length != 3)
        {
            throw new TranslationEngineException($"Unexpected logits dimensions: [{string.Join(", ", dimensions)}].");
        }

        var sequenceLength = dimensions[1];
        var vocabSize = dimensions[2];
        var tokenIndex = sequenceLength - 1;

        var bestId = 0;
        var bestScore = float.NegativeInfinity;
        for (var vocabIndex = 0; vocabIndex < vocabSize; vocabIndex++)
        {
            var score = logits[0, tokenIndex, vocabIndex];
            if (score > bestScore)
            {
                bestScore = score;
                bestId = vocabIndex;
            }
        }

        return bestId;
    }

    private static NamedOnnxValue ResolveLogits(IDisposableReadOnlyCollection<DisposableNamedOnnxValue> outputs)
    {
        return outputs.FirstOrDefault(node => node.Name.Contains("logits", StringComparison.OrdinalIgnoreCase))
            ?? outputs.First();
    }

    private static DenseTensor<float> CloneTensor(Tensor<float> tensor)
    {
        return new DenseTensor<float>(tensor.ToArray(), tensor.Dimensions.ToArray());
    }

    private static string ResolveInputName(IEnumerable<string> inputNames, IReadOnlyList<string> expectedNames)
    {
        var resolved = TryResolveInputName(inputNames, expectedNames);
        if (resolved is null)
        {
            throw new TranslationEngineException(
                $"Unable to resolve required ONNX input. Expected one of: {string.Join(", ", expectedNames)}.");
        }

        return resolved;
    }

    private static string? TryResolveInputName(IEnumerable<string> inputNames, IReadOnlyList<string> expectedNames)
    {
        foreach (var expected in expectedNames)
        {
            var direct = inputNames.FirstOrDefault(name => name.Equals(expected, StringComparison.OrdinalIgnoreCase));
            if (direct is not null)
            {
                return direct;
            }

            var contains = inputNames.FirstOrDefault(name => name.Contains(expected, StringComparison.OrdinalIgnoreCase));
            if (contains is not null)
            {
                return contains;
            }
        }

        return null;
    }

    private static void ValidateFileExists(string path, string parameterName)
    {
        if (!File.Exists(path))
        {
            throw new ArgumentException($"File not found: '{path}'.", parameterName);
        }
    }

    private static void ValidateRequest(TranslationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            throw new ArgumentException("Translation text cannot be empty.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.SourceLanguage))
        {
            throw new ArgumentException("Source language cannot be empty.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.TargetLanguage))
        {
            throw new ArgumentException("Target language cannot be empty.", nameof(request));
        }
    }

    private void ThrowIfDisposed()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(nameof(OnnxNllbTranslationEngine));
        }
    }
}
