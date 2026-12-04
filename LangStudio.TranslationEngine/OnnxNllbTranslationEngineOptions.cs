namespace LangStudio.TranslationEngine;

public sealed class OnnxNllbTranslationEngineOptions
{
    public string EncoderModelPath { get; init; } = Path.Combine(AppContext.BaseDirectory, "models", "nllb-onnx", "encoder_model.onnx");

    public string DecoderModelPath { get; init; } = Path.Combine(AppContext.BaseDirectory, "models", "nllb-onnx", "decoder_model.onnx");

    public string DecoderWithPastModelPath { get; init; } = Path.Combine(AppContext.BaseDirectory, "models", "nllb-onnx", "decoder_with_past_model.onnx");

    public string SentencePieceModelPath { get; init; } = Path.Combine(AppContext.BaseDirectory, "models", "nllb-onnx", "sentencepiece.bpe.model");

    public string TokenizerJsonPath { get; init; } = Path.Combine(AppContext.BaseDirectory, "models", "nllb-onnx", "tokenizer.json");

    public int MaxNewTokens { get; init; } = 128;

    public int EndOfSequenceTokenId { get; init; } = 2;

    public bool PreferCpuExecutionProvider { get; init; } = true;
}
