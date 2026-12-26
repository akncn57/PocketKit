using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PocketKit.Localization.Editor
{
    /// <summary>
    /// The sheet on disk: one JSON file per language and _keys.json, next to the <see cref="LanguageCatalog"/>. The
    /// catalog does not point at _keys.json, so notes and limits stay out of the build.
    /// </summary>
    public sealed class LocalizationFiles
    {
        /// <summary>Unsaved work, in a shape that outlives a script reload.</summary>
        [Serializable]
        public sealed class Draft
        {
            public string Keys = string.Empty;
            public List<string> Codes = new List<string>();
            public List<string> Names = new List<string>();
            public List<string> Texts = new List<string>();
            public List<string> LoadedPaths = new List<string>();
            public List<string> LoadedTexts = new List<string>();
        }

        private static LocalizationFiles _shared;
        private static bool _isSharedRead;

        // What the files held when they were read: tells a change made outside (git, a text editor) from our own.
        private readonly Dictionary<string, string> _loaded = new Dictionary<string, string>();

        private LocalizationFiles(LanguageCatalog catalog)
        {
            Catalog = catalog;
            Folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(catalog))?.Replace('\\', '/');
        }

        public LanguageCatalog Catalog { get; }
        public string Folder { get; }
        public LocalizationSheet Sheet { get; private set; }

        private string KeysPath => Folder + "/_keys.json";

        /// <summary>
        /// The saved texts, for Inspector fields; read again after a file changes. Null without a catalog or when a file
        /// cannot be read.
        /// </summary>
        public static LocalizationFiles Shared
        {
            get
            {
                if (_isSharedRead && (_shared == null || _shared.Catalog != null))
                    return _shared;

                _isSharedRead = true;

                try
                {
                    _shared = Open();
                }
                catch (Exception exception) when (exception is ArgumentException || exception is IOException)
                {
                    Debug.LogError($"[Localization] The texts cannot be read: {exception.Message}");
                    _shared = null;
                }

                return _shared;
            }
        }

        public static void ForgetShared()
        {
            _shared = null;
            _isSharedRead = false;
            LocalizationPreview.Forget();
        }

        /// <summary>The project's first catalog; null when there is none.</summary>
        public static LanguageCatalog FindCatalog() => AssetDatabase.FindAssets("t:" + nameof(LanguageCatalog))
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(AssetDatabase.LoadAssetAtPath<LanguageCatalog>)
            .FirstOrDefault(found => found != null);

        /// <summary>Reads the texts of <see cref="FindCatalog"/>; null when there is none.</summary>
        /// <exception cref="ArgumentException">A file is not valid JSON.</exception>
        public static LocalizationFiles Open(Draft draft = null)
        {
            var catalog = FindCatalog();

            if (catalog == null)
                return null;

            var files = new LocalizationFiles(catalog);

            if (draft == null || draft.Codes.Count == 0)
                files.Read(catalog.Languages);
            else
                files.Restore(draft);

            return files;
        }

        /// <summary>
        /// Makes a catalog with a file for each language; files that already lie in the folder are taken in. The first
        /// language is the source.
        /// </summary>
        public static LocalizationFiles Create(string folder, IEnumerable<LanguageInfo> languages)
        {
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var catalog = ScriptableObject.CreateInstance<LanguageCatalog>();
            AssetDatabase.CreateAsset(catalog, AssetDatabase.GenerateUniqueAssetPath(folder + "/LanguageCatalog.asset"));
            var files = new LocalizationFiles(catalog);
            files.Read(languages);
            files.Save();
            return files;
        }

        /// <summary>Writes the files that changed and lets the catalog point at all of them.</summary>
        public void Save()
        {
            var wanted = Sheet.Languages.ToDictionary(
                language => PathOf(language.Code), language => LocalizationJson.WriteLanguage(Sheet, language.Code));
            wanted[KeysPath] = LocalizationJson.WriteKeys(Sheet);

            foreach (var file in wanted)
            {
                if (_loaded.TryGetValue(file.Key, out var text) && text == file.Value && File.Exists(file.Key))
                    continue;

                File.WriteAllText(file.Key, file.Value, new UTF8Encoding(false));
                _loaded[file.Key] = file.Value;
                AssetDatabase.ImportAsset(file.Key);
            }

            WriteCatalog();
            ForgetShared();
        }

        /// <summary>A file is not as we left it: saving now would undo somebody's work.</summary>
        public bool HasOutsideChanges() =>
            _loaded.Any(file => (File.Exists(file.Key) ? File.ReadAllText(file.Key) : string.Empty) != file.Value) ||
            Sheet.Languages.Select(language => PathOf(language.Code)).Any(path => !_loaded.ContainsKey(path) && File.Exists(path));

        /// <summary>Saves, and moves the language's file to the trash.</summary>
        public void RemoveLanguage(string code)
        {
            var path = PathOf(code);

            if (!Sheet.RemoveLanguage(code))
                return;

            _loaded.Remove(path);
            Save();
            AssetDatabase.MoveAssetToTrash(path);
        }

        public Draft ToDraft()
        {
            var draft = new Draft { Keys = LocalizationJson.WriteKeys(Sheet) };

            foreach (var language in Sheet.Languages)
            {
                draft.Codes.Add(language.Code);
                draft.Names.Add(language.Name);
                draft.Texts.Add(LocalizationJson.WriteLanguage(Sheet, language.Code));
            }

            foreach (var file in _loaded)
            {
                draft.LoadedPaths.Add(file.Key);
                draft.LoadedTexts.Add(file.Value);
            }

            return draft;
        }

        private void Restore(Draft draft)
        {
            Sheet = LocalizationJson.Read(
                draft.Codes.Select((code, i) => new LanguageInfo(code, draft.Names[i])), draft.Keys,
                code => draft.Texts[draft.Codes.IndexOf(code)]);

            for (var i = 0; i < draft.LoadedPaths.Count; i++)
                _loaded[draft.LoadedPaths[i]] = draft.LoadedTexts[i];
        }

        private void Read(IEnumerable<LanguageInfo> languages) => Sheet = LocalizationJson.Read(
            languages.Select(language => new LanguageInfo(language.Code, language.Name)),
            ReadFile(KeysPath), code => ReadFile(PathOf(code)));

        private string PathOf(string code)
        {
            var file = Catalog.Languages.FirstOrDefault(language => language.Code == code)?.File;
            return file != null ? AssetDatabase.GetAssetPath(file) : Folder + "/" + code + ".json";
        }

        private string ReadFile(string path)
        {
            var text = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            _loaded[path] = text;
            return text;
        }

        private void WriteCatalog()
        {
            // Before the list changes: PathOf reads it.
            var files = Sheet.Languages
                .Select(language => AssetDatabase.LoadAssetAtPath<TextAsset>(PathOf(language.Code))).ToList();
            var serialized = new SerializedObject(Catalog);
            var languages = serialized.FindProperty("_languages");
            languages.arraySize = Sheet.Languages.Count;

            for (var i = 0; i < Sheet.Languages.Count; i++)
            {
                var language = languages.GetArrayElementAtIndex(i);
                language.FindPropertyRelative("_code").stringValue = Sheet.Languages[i].Code;
                language.FindPropertyRelative("_name").stringValue = Sheet.Languages[i].Name;
                language.FindPropertyRelative("_file").objectReferenceValue = files[i];
            }

            if (serialized.ApplyModifiedPropertiesWithoutUndo())
                AssetDatabase.SaveAssetIfDirty(Catalog);
        }

        private sealed class Watcher : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                if (imported.Concat(deleted).Concat(moved).Any(path => path.EndsWith(".json") || path.EndsWith(".asset")))
                    ForgetShared();
            }
        }
    }
}
