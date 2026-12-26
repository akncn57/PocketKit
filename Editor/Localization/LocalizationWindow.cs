using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace PocketKit.Localization.Editor
{
    /// <summary>
    /// Every text of the game. Groups and languages on the left; the keys with the source text and one language in the
    /// middle; below, the picked key in all languages. Nothing is written until Save.
    /// </summary>
    public sealed class LocalizationWindow : EditorWindow
    {
        private const string KeyHelp = "Write it like \"menu.play\": small letters, digits and _.";

        // What survives a script reload.
        [SerializeField] private string _language;
        [SerializeField] private string _group = string.Empty;
        [SerializeField] private string _search = string.Empty;
        [SerializeField] private int _filter = -1;
        [SerializeField] private string _key;
        [SerializeField] private LocalizationFiles.Draft _draft;

        private readonly Dictionary<(string Code, string Key), (LocalizationState State, string Reason)> _states =
            new Dictionary<(string, string), (LocalizationState, string)>();
        private readonly Dictionary<LocalizationState, ToolbarButton> _filters = new Dictionary<LocalizationState, ToolbarButton>();
        private readonly List<Action> _rowUpdates = new List<Action>();

        private LocalizationFiles _files;
        private LocalizationCheck _check;
        private ToolbarButton _allFilter;
        private MultiColumnListView _list;
        private ScrollView _side;
        private ScrollView _detail;
        private IVisualElementScheduledItem _sideLater;
        private List<string> _shown = new List<string>();

        private LocalizationSheet Sheet => _files.Sheet;

        [MenuItem("Window/PocketKit/Localization")]
        public static void Open() => Open(null);

        /// <summary>Opens on a key; null leaves the window as it was.</summary>
        public static void Open(string key)
        {
            var window = GetWindow<LocalizationWindow>("Localization");
            window.minSize = new Vector2(720f, 420f);

            if (string.IsNullOrEmpty(key))
                return;

            // A window that was just made builds itself a moment later, from these.
            window._group = window._search = string.Empty;
            window._filter = -1;
            window._key = key;

            if (window._list != null)
                window.Rebuild();
        }

        public override void SaveChanges()
        {
            if (_files.HasOutsideChanges() && !EditorUtility.DisplayDialog(
                    "Localization", "The files were changed outside this window. Saving now writes over those changes.",
                    "Save anyway", "Cancel"))
                return;

            _files.Save();
            base.SaveChanges();
        }

        private void OnEnable()
        {
            saveChangesMessage = "The Localization window has texts that are not saved.";
            AssemblyReloadEvents.beforeAssemblyReload += KeepDraft;
        }

        private void OnDisable() => AssemblyReloadEvents.beforeAssemblyReload -= KeepDraft;

        private void CreateGUI()
        {
            var draft = _draft;
            _draft = null;
            Load(draft);
        }

        // Somebody may have pulled or edited the files while the window was behind.
        private void OnFocus()
        {
            if (_files != null && _files.Catalog != null && !hasUnsavedChanges && _files.HasOutsideChanges())
                Load();
        }

        private void KeepDraft() => _draft = hasUnsavedChanges && _files != null ? _files.ToDraft() : null;

        private void Load(LocalizationFiles.Draft draft = null)
        {
            _list = null;

            try
            {
                _files = LocalizationFiles.Open(draft);
            }
            catch (Exception exception) when (exception is ArgumentException || exception is IOException)
            {
                _files = null;
                ShowNotice($"The texts cannot be read: {exception.Message}", "Try again", () => Load());
                return;
            }

            if (_files == null)
            {
                ShowNotice("There is no language catalog in this project yet.", "Create", Create);
                return;
            }

            // Unity fills an empty draft in after a reload, so look at what it holds.
            hasUnsavedChanges = draft != null && draft.Codes.Count > 0;
            ReadFont();
            Rebuild();
        }

        private void ShowNotice(string text, string button, Action act)
        {
            rootVisualElement.Clear();
            rootVisualElement.Add(new Label(text)
            {
                style = { marginTop = 24f, marginLeft = 24f, whiteSpace = WhiteSpace.Normal },
            });
            rootVisualElement.Add(new Button(act) { text = button, style = { marginLeft = 24f, alignSelf = Align.FlexStart } });
        }

        private void Create()
        {
            var folder = EditorUtility.OpenFolderPanel("Where the texts are kept", "Assets", string.Empty);

            if (string.IsNullOrEmpty(folder))
                return;

            folder = FileUtil.GetProjectRelativePath(folder.Replace('\\', '/'));

            if (string.IsNullOrEmpty(folder) || !folder.StartsWith("Assets"))
            {
                EditorUtility.DisplayDialog("Localization", "Pick a folder inside Assets.", "OK");
                return;
            }

            LocalizationFiles.Create(folder, new[] { new LanguageInfo("en", "English") });
            Load();
        }

        private void ReadFont()
        {
            var font = FontOf(Sheet);
            _check = new LocalizationCheck(Sheet, font != null ? new LocalizationGlyphs(font).Has : (Func<char, bool>)null);
            _states.Clear();
        }

        private void Rebuild()
        {
            if (!Sheet.HasLanguage(_language))
                _language = Sheet.Languages.Count > 1 ? Sheet.Languages[1].Code : Sheet.Source;

            var root = rootVisualElement;
            root.Clear();
            root.Add(BuildToolbar());
            root.Add(BuildFilters());

            var across = new TwoPaneSplitView(0, 170f, TwoPaneSplitViewOrientation.Horizontal) { style = { flexGrow = 1f } };
            _side = new ScrollView { style = { minWidth = 120f, paddingTop = 4f } };
            across.Add(_side);

            var down = new TwoPaneSplitView(1, 250f, TwoPaneSplitViewOrientation.Vertical);
            down.Add(BuildList());
            _detail = new ScrollView { style = { minHeight = 90f, paddingLeft = 8f, paddingRight = 8f, paddingTop = 6f } };
            down.Add(_detail);
            across.Add(down);
            root.Add(across);
            ShowAll();
        }

        private VisualElement BuildToolbar()
        {
            var bar = new Toolbar();
            bar.Add(new ToolbarButton(AskKey) { text = "+ Key" });
            bar.Add(new ToolbarButton(AskLanguage) { text = "+ Language" });
            bar.Add(new ToolbarButton(ImportCsv) { text = "Import CSV" });
            bar.Add(new ToolbarButton(ExportCsv) { text = "Export CSV" });
            bar.Add(new ToolbarSpacer { style = { flexGrow = 1f } });

            var font = new ObjectField("Check font")
            {
                objectType = typeof(TMP_FontAsset),
                allowSceneObjects = false,
                value = FontOf(Sheet),
                tooltip = "Texts with a letter that this font and its fallbacks do not have are marked.",
                style = { width = 260f },
            };
            font.labelElement.style.minWidth = 70f;
            font.RegisterValueChangedCallback(change =>
            {
                Sheet.Font = change.newValue != null
                    ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(change.newValue))
                    : string.Empty;
                hasUnsavedChanges = true;
                ReadFont();
                ShowAll();
            });
            bar.Add(font);
            bar.Add(new ToolbarButton(SaveChanges) { text = "Save" });
            return bar;
        }

        private VisualElement BuildFilters()
        {
            var bar = new Toolbar();
            var search = new ToolbarSearchField { value = _search, style = { width = 220f } };
            search.RegisterValueChangedCallback(change =>
            {
                _search = change.newValue;
                ShowList();
            });
            bar.Add(search);

            _filters.Clear();
            bar.Add(_allFilter = new ToolbarButton(() => Filter(-1)) { text = "All" });

            foreach (LocalizationState state in Enum.GetValues(typeof(LocalizationState)))
            {
                var picked = state;

                if (state != LocalizationState.Fine)
                    bar.Add(_filters[state] = new ToolbarButton(() => Filter((int)picked)));
            }

            return bar;
        }

        private void Filter(int filter)
        {
            _filter = filter;
            ShowSide();
            ShowList();
        }

        private VisualElement BuildList()
        {
            var columns = new Columns { stretchMode = Columns.StretchMode.GrowAndFill };
            columns.Add(BuildColumn("Key", 200f, (cell, key) => cell.text = key));
            columns.Add(BuildColumn(
                NameOf(Sheet.Source), 220f, (cell, key) => cell.text = OneLine(Sheet.Text(Sheet.Source, key))));

            // The source language next to itself would only say everything twice.
            if (_language != Sheet.Source)
                columns.Add(BuildColumn(NameOf(_language), 220f, (cell, key) => cell.text = OneLine(Sheet.Text(_language, key))));

            columns.Add(BuildColumn("State", 80f, (cell, key) => ShowState(cell, _language, key)));

            _list = new MultiColumnListView(columns)
            {
                fixedItemHeight = 20f,
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly,
                selectionType = SelectionType.Single,
                style = { minHeight = 100f },
            };
            _list.selectionChanged += picked =>
            {
                _key = picked.FirstOrDefault() as string;
                ShowDetail();
            };
            return _list;
        }

        private Column BuildColumn(string title, float width, Action<Label, string> show) => new Column
        {
            title = title,
            width = width,
            minWidth = 60f,
            stretchable = title != "State",
            makeCell = () =>
            {
                var cell = new Label
                {
                    // A game's text may hold tags; here they are only letters.
                    enableRichText = false,
                    style =
                    {
                        unityTextAlign = TextAnchor.MiddleLeft, paddingLeft = 4f, flexGrow = 1f,
                        overflow = Overflow.Hidden, textOverflow = TextOverflow.Ellipsis,
                    },
                };
                cell.AddManipulator(new ContextualMenuManipulator(open =>
                {
                    if (!(cell.userData is string key))
                        return;

                    open.menu.AppendAction("Rename…", _ => AskName(key));
                    open.menu.AppendAction("Copy key", _ => EditorGUIUtility.systemCopyBuffer = key);
                    open.menu.AppendAction("Where is it used?", _ => ShowUsage(key));
                    open.menu.AppendSeparator();
                    open.menu.AppendAction("Delete…", _ => Delete(key));
                }));
                return cell;
            },
            bindCell = (element, row) =>
            {
                element.userData = _shown[row];
                show((Label)element, _shown[row]);
            },
        };

        private void ShowAll()
        {
            ShowSide();
            ShowList();
            ShowDetail();
        }

        private void ShowSide()
        {
            _side.Clear();
            _side.Add(Heading("Groups"));
            _side.Add(SideRow("All", Sheet.Keys.Count.ToString(), _group.Length == 0, () => PickGroup(string.Empty)));

            foreach (var group in Sheet.Keys.GroupBy(LocalizationSheet.GroupOf))
                _side.Add(SideRow(group.Key, group.Count().ToString(), _group == group.Key, () => PickGroup(group.Key)));

            _side.Add(Heading("Languages"));

            foreach (var language in Sheet.Languages)
                _side.Add(LanguageRow(language));

            _allFilter.style.unityFontStyleAndWeight = _filter < 0 ? FontStyle.Bold : FontStyle.Normal;

            foreach (var filter in _filters)
            {
                var count = Sheet.Keys.Count(key => StateOf(_language, key).State == filter.Key);
                filter.Value.text = $"{LocalizationStyle.NameOf(filter.Key)} {count}";
                filter.Value.style.unityFontStyleAndWeight = _filter == (int)filter.Key ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        private VisualElement LanguageRow(LanguageInfo language)
        {
            var code = language.Code;
            var row = SideRow(language.Name, Progress(code), _language == code, () =>
            {
                _language = code;
                Rebuild();
            });
            row.tooltip = code == Sheet.Source ? $"{code}, the source language" : code;

            if (code != Sheet.Source)
            {
                row.AddManipulator(new ContextualMenuManipulator(open =>
                    open.menu.AppendAction("Remove language…", _ => RemoveLanguage(code))));
            }

            return row;
        }

        private void PickGroup(string group)
        {
            _group = group;
            ShowSide();
            ShowList();
        }

        private void ShowList()
        {
            _shown = Sheet.Keys.Where(key =>
                (_group.Length == 0 || LocalizationSheet.GroupOf(key) == _group) &&
                (_filter < 0 || (int)StateOf(_language, key).State == _filter) &&
                (_search.Length == 0 || IsFound(key) || IsFound(Sheet.Text(Sheet.Source, key)) ||
                 IsFound(Sheet.Text(_language, key)))).ToList();

            _list.itemsSource = _shown;
            _list.Rebuild();
            var row = _shown.IndexOf(_key);
            _list.SetSelectionWithoutNotify(row < 0 ? Array.Empty<int>() : new[] { row });

            if (row >= 0)
                _list.schedule.Execute(() => _list.ScrollToItem(row));
        }

        private void ShowDetail()
        {
            _detail.Clear();
            _rowUpdates.Clear();

            if (!Sheet.Has(_key))
            {
                _detail.Add(new Label(
                    Sheet.Keys.Count == 0 ? "Add the first key with + Key." : "Pick a key to see all its languages."));
                return;
            }

            _detail.Add(DetailHead(_key));

            foreach (var language in Sheet.Languages)
                _detail.Add(DetailRow(language, _key));

            UpdateRows();
        }

        private VisualElement DetailHead(string key)
        {
            var info = Sheet.Info(key);
            var head = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 4f } };
            var title = new Label(key)
            {
                style = { unityFontStyleAndWeight = FontStyle.Bold, width = 220f, unityTextAlign = TextAnchor.MiddleLeft },
            };
            title.selection.isSelectable = true;
            head.Add(title);

            var note = new TextField("Note")
            {
                value = info.Note, tooltip = "Where it is shown, for whoever translates it.", style = { flexGrow = 1f },
            };
            note.labelElement.style.minWidth = 36f;
            note.RegisterValueChangedCallback(change =>
            {
                info.Note = change.newValue;
                hasUnsavedChanges = true;
            });
            head.Add(note);

            var max = new IntegerField("Max")
            {
                value = info.Max, tooltip = "The most letters that fit; 0 is no limit.", style = { width = 90f },
            };
            max.labelElement.style.minWidth = 32f;
            max.RegisterValueChangedCallback(change =>
            {
                info.Max = Mathf.Max(0, change.newValue);
                OnEdited(key);
            });
            head.Add(max);
            return head;
        }

        private VisualElement DetailRow(LanguageInfo language, string key)
        {
            var code = language.Code;
            var box = new VisualElement { style = { marginBottom = 2f } };
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            row.Add(new Label(language.Name)
            {
                tooltip = code, style = { width = 90f, unityTextAlign = TextAnchor.MiddleLeft },
            });

            var field = new TextField
            {
                value = Sheet.Text(code, key), multiline = true,
                style = { flexGrow = 1f, flexShrink = 1f, whiteSpace = WhiteSpace.Normal },
            };
            field.RegisterValueChangedCallback(change =>
            {
                Sheet.SetText(code, key, change.newValue);
                OnEdited(key);
            });
            row.Add(field);

            var count = new Label { style = { width = 56f, unityTextAlign = TextAnchor.MiddleRight } };
            var state = new Label { style = { width = 76f, unityTextAlign = TextAnchor.MiddleCenter } };
            var still = new Button(() =>
            {
                Sheet.MarkCurrent(code, key);
                OnEdited(key);
            })
            {
                text = "Still right", tooltip = "The source text changed, but this translation fits the new one too.",
            };
            row.Add(count);
            row.Add(state);
            row.Add(still);
            box.Add(row);

            var preview = new Label
            {
                enableRichText = false,
                style = { marginLeft = 96f, color = LocalizationStyle.Dim, whiteSpace = WhiteSpace.Normal },
            };
            box.Add(preview);

            _rowUpdates.Add(() =>
            {
                var text = Sheet.Text(code, key);
                var most = Sheet.Info(key).Max;
                count.text = most > 0 ? $"{LocalizationCheck.Length(text)} / {most}" : LocalizationCheck.Length(text).ToString();
                ShowState(state, code, key);
                still.style.display = Sheet.IsStale(code, key) ? DisplayStyle.Flex : DisplayStyle.None;
                preview.text = Samples(code, text);
                preview.style.display = preview.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            });
            return box;
        }

        // 1, 2 and 5 show every plural form, Russian's three too.
        private static string Samples(string code, string text) => LocalizationCheck.HasSlots(text)
            ? string.Join("   ·   ", new[] { 1, 2, 5 }
                .Select(number => LocalizationCheck.Preview(code, text, number)).Where(sample => sample != null))
            : string.Empty;

        private void UpdateRows()
        {
            foreach (var update in _rowUpdates)
                update();
        }

        // The list keeps its rows while somebody types: a fixed text must not jump out of its filter.
        private void OnEdited(string key)
        {
            hasUnsavedChanges = true;

            foreach (var language in Sheet.Languages)
                _states.Remove((language.Code, key));

            UpdateRows();
            var row = _shown.IndexOf(key);

            if (row >= 0)
                _list.RefreshItem(row);

            _sideLater?.Pause();
            _sideLater = rootVisualElement.schedule.Execute(ShowSide).StartingIn(300);
        }

        private void AskKey() => LocalizationPrompt.Ask("New key", "Add", answers =>
        {
            var max = 0;

            if (!LocalizationSheet.IsKey(answers[0]))
                return KeyHelp;

            if (answers[3].Length > 0 && (!int.TryParse(answers[3], out max) || max < 0))
                return "Max letters is a number.";

            if (!Sheet.AddKey(answers[0], answers[2], max))
                return "This key is already there.";

            Sheet.SetText(Sheet.Source, answers[0], answers[1]);
            hasUnsavedChanges = true;
            _group = _search = string.Empty;
            _filter = -1;
            _key = answers[0];
            Rebuild();
            return null;
        },
            ("Key", _group.Length > 0 ? _group + "." : string.Empty), (NameOf(Sheet.Source), string.Empty),
            ("Note", string.Empty), ("Max letters", string.Empty));

        private void AskLanguage() => LocalizationPrompt.Ask("New language", "Add", answers =>
        {
            if (answers[0].Length == 0 || answers[0].IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || answers[1].Length == 0)
                return "Both are needed, like \"pl\" and \"Polski\".";

            if (!Sheet.AddLanguage(new LanguageInfo(answers[0], answers[1])))
                return "This language is already there.";

            hasUnsavedChanges = true;
            _language = answers[0];
            Rebuild();
            return null;
        }, ("Code", string.Empty), ("Name in the language", string.Empty));

        private void AskName(string key)
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Localization", "Stop the game first: renaming changes assets and scenes.", "OK");
                return;
            }

            LocalizationPrompt.Ask("Rename (saves the texts too)", "Rename", answers =>
            {
                var name = answers[0];

                if (!LocalizationSheet.IsKey(name))
                    return KeyHelp;

                if (Sheet.Has(name))
                    return "This key is already there.";

                if (_files.HasOutsideChanges())
                    return "The files were changed outside this window. Save or reopen it first.";

                var paths = LocalizationUsage.Find(key);
                Sheet.RenameKey(key, name);
                SaveChanges();
                var left = LocalizationUsage.Rename(paths, key, name);
                _key = name;
                _states.Clear();
                ShowAll();

                if (left.Count > 0)
                {
                    Debug.LogWarning(
                        $"[Localization] \"{key}\" is now \"{name}\". Change it by hand in:\n{string.Join("\n", left)}");
                }

                return null;
            }, ("New name", key));
        }

        private void Delete(string key)
        {
            var paths = LocalizationUsage.Find(key);
            var used = paths.Count == 0 ? "No asset uses it." : "Still used in:\n" + string.Join("\n", paths.Take(10));

            if (!EditorUtility.DisplayDialog(
                    "Delete " + key, "Its text is deleted in every language. " + used, "Delete", "Cancel"))
                return;

            Sheet.RemoveKey(key);
            hasUnsavedChanges = true;
            ShowAll();
        }

        private static void ShowUsage(string key)
        {
            var paths = LocalizationUsage.Find(key);
            Debug.Log(paths.Count == 0
                ? $"[Localization] No asset uses \"{key}\"."
                : $"[Localization] \"{key}\" is used in:\n{string.Join("\n", paths)}");
        }

        private void RemoveLanguage(string code)
        {
            if (!EditorUtility.DisplayDialog(
                    "Remove " + NameOf(code), "Its file goes to the trash. Other unsaved changes are saved too.", "Remove", "Cancel"))
                return;

            _files.RemoveLanguage(code);
            hasUnsavedChanges = false;
            Rebuild();
        }

        private void ExportCsv()
        {
            var path = EditorUtility.SaveFilePanel("Export texts", string.Empty, "texts", "csv");

            // With a byte order mark: Excel reads the file as plain ANSI without it.
            if (!string.IsNullOrEmpty(path))
                File.WriteAllText(path, LocalizationCsv.Write(Sheet), new UTF8Encoding(true));
        }

        private void ImportCsv()
        {
            var path = EditorUtility.OpenFilePanel("Import texts", string.Empty, "csv,tsv,txt");

            if (string.IsNullOrEmpty(path))
                return;

            var result = LocalizationCsv.Read(Sheet, File.ReadAllText(path));
            hasUnsavedChanges = true;
            _states.Clear();
            ShowAll();

            var skipped = result.Skipped.Count == 0 ? string.Empty : "\nLeft out: " + string.Join(", ", result.Skipped.Take(20));
            EditorUtility.DisplayDialog(
                "Localization", $"{result.Texts} texts changed, {result.Keys} keys added. Nothing is saved yet.{skipped}", "OK");
        }

        private (LocalizationState State, string Reason) StateOf(string code, string key)
        {
            if (_states.TryGetValue((code, key), out var known))
                return known;

            var state = _check.State(code, key, out var reason);
            return _states[(code, key)] = (state, reason);
        }

        private void ShowState(Label label, string code, string key)
        {
            var (state, reason) = StateOf(code, key);
            label.text = LocalizationStyle.NameOf(state);
            label.tooltip = reason;
            label.style.color = LocalizationStyle.Of(state);
        }

        // A stale text is work left to do, a long one is not.
        private string Progress(string code)
        {
            if (Sheet.Keys.Count == 0)
                return string.Empty;

            var done = Sheet.Keys.Count(key => Sheet.Text(code, key).Length > 0 && !Sheet.IsStale(code, key));
            return done * 100 / Sheet.Keys.Count + "%";
        }

        private string NameOf(string code) => Sheet.Languages.FirstOrDefault(language => language.Code == code)?.Name ?? code;

        private bool IsFound(string text) => text.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0;

        private static TMP_FontAsset FontOf(LocalizationSheet sheet) =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(sheet.Font));

        private static string OneLine(string text) => text.Replace('\n', ' ');

        private static Label Heading(string text) => new Label(text)
        {
            style = { color = LocalizationStyle.Dim, marginLeft = 8f, marginTop = 6f, marginBottom = 2f },
        };

        private static VisualElement SideRow(string name, string count, bool isPicked, Action pick)
        {
            var row = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row, justifyContent = Justify.SpaceBetween, paddingLeft = 8f,
                    paddingRight = 8f, paddingTop = 2f, paddingBottom = 2f,
                },
            };

            if (isPicked)
                row.style.backgroundColor = LocalizationStyle.Picked;

            row.Add(new Label(name));
            row.Add(new Label(count) { style = { color = LocalizationStyle.Dim } });
            row.RegisterCallback<ClickEvent>(_ => pick());
            return row;
        }
    }
}
