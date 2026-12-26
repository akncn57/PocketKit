using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PocketKit.Localization.Editor
{
    /// <summary>Which assets hold a <see cref="LocalizationKey"/>, and giving them its new name.</summary>
    public static class LocalizationUsage
    {
        private const string Field = "_localizationKey";

        /// <summary>
        /// Assets, prefabs, scenes and scripts with the key in them. Reads the files as text, so it needs Unity's text
        /// serialization (the default); a key put together in code ("wave." + number) is not found.
        /// </summary>
        public static List<string> Find(string key)
        {
            // "value:" is how a scene or a variant keeps its own value over the prefab's.
            var asset = new Regex($@"(?:{Field}|value): {Regex.Escape(key)}\s*$", RegexOptions.Multiline);
            var found = new List<string>();

            foreach (var path in Directory.EnumerateFiles("Assets", "*.*", SearchOption.AllDirectories))
            {
                var type = Path.GetExtension(path).ToLowerInvariant();
                var isScript = type == ".cs";

                if (!isScript && type != ".asset" && type != ".prefab" && type != ".unity")
                    continue;

                var text = File.ReadAllText(path);

                if (isScript ? text.Contains("\"" + key + "\"") : text.Contains(Field) && asset.IsMatch(text))
                    found.Add(path.Replace('\\', '/'));
            }

            return found;
        }

        /// <summary>Returns the files that still hold the old name: scripts, and scenes that could not be opened.</summary>
        public static List<string> Rename(IEnumerable<string> paths, string key, string name)
        {
            var left = new List<string>();

            // Prefabs before scenes: a scene then only changes where it has a value of its own.
            foreach (var path in paths.OrderBy(path => path.EndsWith(".unity")))
            {
                if (path.EndsWith(".cs"))
                    left.Add(path);
                else if (path.EndsWith(".unity"))
                    RenameInScene(path, key, name, left);
                else if (path.EndsWith(".prefab"))
                    RenameInPrefab(path, key, name);
                else
                    RenameInAsset(path, key, name);
            }

            return left;
        }

        private static void RenameInAsset(string path, string key, string name)
        {
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (Change(part, key, name))
                    AssetDatabase.SaveAssetIfDirty(part);
            }
        }

        private static void RenameInPrefab(string path, string key, string name)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (root != null && ChangeAll(root, key, name))
                PrefabUtility.SavePrefabAsset(root);
        }

        private static void RenameInScene(string path, string key, string name, List<string> left)
        {
            var scene = SceneManager.GetSceneByPath(path);
            var wasOpen = scene.IsValid() && scene.isLoaded;

            try
            {
                if (!wasOpen)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                var isChanged = false;

                foreach (var root in scene.GetRootGameObjects())
                    isChanged |= ChangeAll(root, key, name);

                // A scene the user has open is theirs to save: it may hold other work.
                if (isChanged && wasOpen)
                    EditorSceneManager.MarkSceneDirty(scene);
                else if (isChanged)
                    EditorSceneManager.SaveScene(scene);
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is ArgumentException)
            {
                Debug.LogWarning($"[Localization] {path}: {exception.Message}");
                left.Add(path);
            }
            finally
            {
                if (!wasOpen && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static bool ChangeAll(GameObject root, string key, string name)
        {
            var isChanged = false;

            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                isChanged |= Change(component, key, name);

            return isChanged;
        }

        private static bool Change(Object target, string key, string name)
        {
            // A component whose script is gone.
            if (target == null)
                return false;

            var serialized = new SerializedObject(target);
            var property = serialized.GetIterator();
            var isInstance = PrefabUtility.IsPartOfPrefabInstance(target);
            var enter = true;

            while (property.Next(enter))
            {
                enter = property.propertyType == SerializedPropertyType.Generic ||
                        property.propertyType == SerializedPropertyType.ManagedReference;

                // A value that comes from the prefab changes there; setting it here would make it an override.
                if (property.propertyType == SerializedPropertyType.String && property.name == Field &&
                    property.stringValue == key && (!isInstance || property.prefabOverride))
                    property.stringValue = name;
            }

            return serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
