using CommunityToolkit.Mvvm.Input;
using LangStudio.Application.Abstractions;
using LangStudio.Application.Services;
using LangStudio.Helpers;
using LangStudio.Models;
using LangStudio.TranslationEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace LangStudio.ViewModel
{
    public class MainViewModel : INotifyPropertyChanged
    {
        #region Fields

        private string? jsonFolderPath;
        private string searchQuery = string.Empty;
        private TranslationEntry? selectedEntry;
        private bool showIncompleteOnly;
        private TranslationNode? selectedNode;
        private bool isTranslating;

        private readonly ITranslationWorkflow translationWorkflow;
        private readonly Action<string, string, MessageBoxImage> notifier;

        #endregion Fields

        #region Private Methods

        private static List<TranslationNode> BuildTree(List<TranslationEntry> entries)
        {
            var rootNodes = new List<TranslationNode>();
            var currentList = rootNodes;
            TranslationNode? currentNode;
            TranslationNode existing;

            entries.ForEach(entry =>
            {
                currentNode = null;
                currentList = rootNodes;

                entry.Key!.Split('.')
                    .ToList()
                    .ForEach(part =>
                    {
                        existing = currentList.FirstOrDefault(n => n.Name == part);
                        if (existing == null)
                        {
                            existing = new TranslationNode { Name = part };
                            currentList.Add(existing);
                        }

                        currentNode = existing;
                        currentList = existing.Children;
                    });

                currentNode!.Entry = entry;
            });

            return [.. rootNodes.OrderBy(n => n.Name)];
        }

        private void ApplyFilters()
        {
            TreeNodes.Clear();

            BuildTree([.. Entries
                .Where(entry =>
                {
                    if (ShowIncompleteOnly && entry.IsComplete)
                        return false;

                    if (!string.IsNullOrWhiteSpace(SearchQuery))
                        return entry.Key!.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ||
                        entry.Translations.Any(t => t.Text.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase));

                    return true;
                })])
                .ForEach(TreeNodes.Add);

            UpdateCommandStates();
        }

        private void OpenFolder()
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog()
            {
                Title = "Choose the translation file",
                Multiselect = false
            };

            if (dialog.ShowDialog() == true)
            {
                var path = dialog.FolderName;
                JsonFolderPath = path;
                Properties.Settings.Default.LastUsedFolder = path;
                Properties.Settings.Default.Save();
                LoadTranslationFiles(path);
            }
        }

        private void SaveTranslations()
        {
            if (string.IsNullOrEmpty(JsonFolderPath)) return;

            var byLang = new ConcurrentDictionary<string, JObject>();

            Entries.ToList().ForEach(entry =>
            {
                entry.Translations.ForEach(kvp =>
                {
                    if (!byLang.ContainsKey(kvp.Lang))
                        byLang[kvp.Lang] = [];

                    JsonHelper.SetJsonValue(byLang[kvp.Lang], entry.Key!.Split('.'), kvp.Text);
                });
            });

            foreach (var (lang, content) in byLang)
            {
                File.WriteAllText(Path.Combine(JsonFolderPath, $"{lang}.json"), JsonConvert.SerializeObject(content, Formatting.Indented));
            }

            MessageBox.Show("Saved!", "LangStudio", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void LoadLastUsedFolderIfAvailable()
        {
            string lastPath = Properties.Settings.Default.LastUsedFolder;

            if (!string.IsNullOrEmpty(lastPath) && Directory.Exists(lastPath))
            {
                JsonFolderPath = lastPath;
                LoadTranslationFiles(lastPath);
            }
        }

        private void SelectNode(TranslationNode? node)
        {
            SelectedNode = node;
            SelectedEntry = node?.Entry;
        }

        private static string ResolveModelDirectory()
        {
            var basePath = Environment.GetEnvironmentVariable("LANGSTUDIO_NLLB_ONNX_DIR");
            return string.IsNullOrWhiteSpace(basePath)
                ? Path.Combine(AppContext.BaseDirectory, "models", "nllb-onnx")
                : basePath.Trim();
        }

        private static OnnxNllbTranslationEngine CreateDefaultTranslationEngine()
        {
            var modelDirectory = ResolveModelDirectory();
            return new OnnxNllbTranslationEngine(new OnnxNllbTranslationEngineOptions
            {
                EncoderModelPath = Path.Combine(modelDirectory, "encoder_model.onnx"),
                DecoderModelPath = Path.Combine(modelDirectory, "decoder_model.onnx"),
                DecoderWithPastModelPath = Path.Combine(modelDirectory, "decoder_with_past_model.onnx"),
                SentencePieceModelPath = Path.Combine(modelDirectory, "sentencepiece.bpe.model"),
                TokenizerJsonPath = Path.Combine(modelDirectory, "tokenizer.json")
            });
        }

        private static ITranslationEngine CreateSafeDefaultTranslationEngine()
        {
            var modelDirectory = ResolveModelDirectory();
            try
            {
                return CreateDefaultTranslationEngine();
            }
            catch (Exception ex)
            {
                return new NllbTranslationEngine(new NllbTranslationEngineOptions
                {
                    Model = "nllb-onnx-local",
                    LocalTranslateAsync = (_, _) => throw new TranslationEngineException(
                        "Le moteur NLLB local n'a pas pu etre initialise. " +
                        $"Verifiez les fichiers ONNX dans '{modelDirectory}' ou configurez LANGSTUDIO_NLLB_ONNX_DIR. " +
                        $"Erreur: {ex.Message}")
                });
            }
        }

        private static ITranslationWorkflow CreateDefaultTranslationWorkflow(ITranslationEngine translationEngine)
        {
            return new TranslationWorkflow(
                translationEngine,
                new LangStudio.Application.Services.NllbLanguageCodeMapper(),
                new PreferredEnglishTranslationSourceResolver());
        }

        private async Task TranslateSelectedEntryAsync()
        {
            var entry = SelectedNode?.Entry ?? SelectedEntry;
            if (entry is null || IsTranslating)
            {
                return;
            }

            await ExecuteTranslationAsync(async () =>
            {
                return await translationWorkflow.TranslateMissingTranslationsForEntryAsync(entry);
            });
        }

        private async Task TranslateMissingEntriesAsync()
        {
            if (IsTranslating)
            {
                return;
            }

            await ExecuteTranslationAsync(async () =>
            {
                return await translationWorkflow.TranslateMissingTranslationsForEntriesAsync(Entries.Where(e => !e.IsComplete));
            });
        }

        private async Task ExecuteTranslationAsync(Func<Task<int>> translateAction)
        {
            IsTranslating = true;

            try
            {
                var translatedCount = await translateAction();
                ApplyFilters();

                notifier(
                    translatedCount == 0
                        ? "Aucune traduction manquante n'a ete completee."
                        : $"{translatedCount} traduction(s) completee(s).",
                    "LangStudio",
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                notifier(
                    $"La traduction a echoue: {ex.Message}",
                    "LangStudio",
                    MessageBoxImage.Error);
            }
            finally
            {
                IsTranslating = false;
                UpdateCommandStates();
            }
        }

        private bool CanTranslateSelectedEntry()
            => !IsTranslating && (SelectedNode?.Entry is not null || SelectedEntry is not null);

        private bool CanTranslateMissingEntries()
            => !IsTranslating && Entries.Any(entry => !entry.IsComplete);

        private void OnEntriesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems is not null)
            {
                foreach (TranslationEntry entry in e.NewItems)
                {
                    entry.PropertyChanged += OnEntryPropertyChanged;
                }
            }

            if (e.OldItems is not null)
            {
                foreach (TranslationEntry entry in e.OldItems)
                {
                    entry.PropertyChanged -= OnEntryPropertyChanged;
                }
            }

            UpdateCommandStates();
        }

        private void OnEntryPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TranslationEntry.IsComplete))
            {
                UpdateCommandStates();
            }
        }

        private void UpdateCommandStates()
        {
            TranslateSelectedEntryCommand.NotifyCanExecuteChanged();
            TranslateMissingEntriesCommand.NotifyCanExecuteChanged();
        }

        #endregion Private Methods

        #region Protected Methods

        protected virtual void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        #endregion Protected Methods

        #region Properties

        public List<string> AllLanguages { get; private set; } = [];
        public ObservableCollection<TranslationEntry> Entries { get; } = new([]);

        public string? JsonFolderPath
        {
            get => jsonFolderPath;
            set
            {
                jsonFolderPath = value;
                OnPropertyChanged(nameof(JsonFolderPath));
            }
        }

        public ICommand OpenFolderCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand SelectNodeCommand { get; }
        public IAsyncRelayCommand TranslateSelectedEntryCommand { get; }
        public IAsyncRelayCommand TranslateMissingEntriesCommand { get; }

        public string SearchQuery
        {
            get => searchQuery;
            set
            {
                searchQuery = value;
                ApplyFilters();
                OnPropertyChanged(nameof(SearchQuery));
            }
        }

        public TranslationEntry? SelectedEntry
        {
            get => selectedEntry;
            set
            {
                selectedEntry = value;
                OnPropertyChanged(nameof(SelectedEntry));
                UpdateCommandStates();
            }
        }

        public bool ShowIncompleteOnly
        {
            get => showIncompleteOnly;
            set
            {
                showIncompleteOnly = value;
                ApplyFilters();
                OnPropertyChanged(nameof(ShowIncompleteOnly));
            }
        }

        public TranslationNode? SelectedNode
        {
            get => selectedNode;
            set
            {
                selectedNode = value;
                OnPropertyChanged(nameof(SelectedNode));
                UpdateCommandStates();
            }
        }

        public bool IsTranslating
        {
            get => isTranslating;
            private set
            {
                isTranslating = value;
                OnPropertyChanged(nameof(IsTranslating));
            }
        }

        public ObservableCollection<TranslationNode> TreeNodes { get; } = [];

        #endregion Properties

        #region Public Constructors

        public MainViewModel(
            ITranslationEngine? translationEngine = null,
            ITranslationWorkflow? translationWorkflow = null,
            bool loadLastUsedFolder = true,
            Action<string, string, MessageBoxImage>? notifier = null)
        {
            var resolvedTranslationEngine = translationEngine ?? CreateSafeDefaultTranslationEngine();
            this.translationWorkflow = translationWorkflow ?? CreateDefaultTranslationWorkflow(resolvedTranslationEngine);
            this.notifier = notifier ?? ((message, title, image) =>
                MessageBox.Show(message, title, MessageBoxButton.OK, image));

            OpenFolderCommand = new RelayCommand(OpenFolder);
            SaveCommand = new RelayCommand(SaveTranslations);
            SelectNodeCommand = new RelayCommand<TranslationNode>(SelectNode);
            TranslateSelectedEntryCommand = new AsyncRelayCommand(TranslateSelectedEntryAsync, CanTranslateSelectedEntry);
            TranslateMissingEntriesCommand = new AsyncRelayCommand(TranslateMissingEntriesAsync, CanTranslateMissingEntries);

            Entries.CollectionChanged += OnEntriesCollectionChanged;

            if (loadLastUsedFolder)
            {
                LoadLastUsedFolderIfAvailable();
            }
        }

        #endregion Public Constructors

        #region Public Methods

        public void LoadTranslationFiles(string folderPath)
        {
            Entries.Clear();
            TreeNodes.Clear();

            var files = Directory.GetFiles(folderPath, "*.json").ToList();
            if (files.Count == 0)
            {
                UpdateCommandStates();
                return;
            }

            AllLanguages = [.. files.Select(f => Path.GetFileNameWithoutExtension(f))];

            string lang;

            files.ForEach(file =>
            {
                lang = Path.GetFileNameWithoutExtension(file);

                foreach (var (key, value) in JsonHelper.FlattenJson(JObject.Parse(File.ReadAllText(file))))
                {
                    var entry = Entries.FirstOrDefault(e => e.Key == key);
                    if (entry == null)
                    {
                        entry = new TranslationEntry(AllLanguages, key);
                        Entries.Add(entry);
                    }
                    entry.UpdateTranslation(lang, value);
                }
            });
            ApplyFilters();
        }

        #endregion Public Methods

        #region Events

        public event PropertyChangedEventHandler? PropertyChanged;

        #endregion Events
    }
}
