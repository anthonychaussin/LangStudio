# LangStudio.TranslationEngine

Ce projet encapsule un moteur de traduction IA orienté NLLB (`facebook/nllb-200-distilled-600M` par defaut).

## Principe

- `OnnxNllbTranslationEngine` execute NLLB en local via ONNX Runtime (C# pur, sans internet).
- `NllbTranslationEngine` reste disponible comme moteur callback pour tests/unitaires.
- Les langues attendues sont des codes NLLB/FLORES (ex: `fra_Latn`, `eng_Latn`, `jpn_Jpan`).

## Exemple d'utilisation

```csharp
using LangStudio.TranslationEngine;

var engine = new OnnxNllbTranslationEngine(new OnnxNllbTranslationEngineOptions
{
    EncoderModelPath = @"C:\models\nllb-onnx\encoder_model.onnx",
    DecoderModelPath = @"C:\models\nllb-onnx\decoder_model.onnx",
    SentencePieceModelPath = @"C:\models\nllb-onnx\sentencepiece.bpe.model",
    TokenizerJsonPath = @"C:\models\nllb-onnx\tokenizer.json"
});

var result = await engine.TranslateAsync(new TranslationRequest(
    "Bonjour tout le monde",
    "fra_Latn",
    "eng_Latn"));

Console.WriteLine(result.Text);
```

## Configuration app

- Dans l'app WPF, le dossier ONNX peut etre configure via `LANGSTUDIO_NLLB_ONNX_DIR`.
- Ce dossier doit contenir: `encoder_model.onnx`, `decoder_model.onnx`, `sentencepiece.bpe.model`, `tokenizer.json`.
