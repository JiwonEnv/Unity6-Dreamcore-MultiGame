using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>Finds every Korean text a player can read: in the code, the layouts, the game data, the prefabs and the scenes.</summary>
    public static class TextCollector
    {
        const string CodeFolder = ProjectFolders.Root + "/Scripts/Runtime";
        const string LayoutFolder = ProjectFolders.Root + "/Art/UI";
        static readonly string[] AssetFolders = { ProjectFolders.Root + "/Data", ProjectFolders.Root + "/Resources" };
        static readonly string[] LayoutTexts = { "text", "label", "tooltip", "placeholder-text", "choices" };

        /// <summary>The automatic checks write to the log, not to players.</summary>
        static readonly string[] NotShown = { "/Checks/", "/DMUIShots.cs", "/DMNetSmokeTest.cs", "/DMPlaythrough.cs" };

        /// <summary>Slots with notes for whoever edits the asset, and names a language writes in its own words.</summary>
        static readonly HashSet<string> NotTexts = new HashSet<string> { "DMSkyProfile.note", "DMLanguages.label" };

        /// <summary>Each text once, with the files it is in.</summary>
        public static SortedDictionary<string, SortedSet<string>> All()
        {
            var texts = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach ((string file, CodeText text) in Code())
            {
                Add(texts, text.Text, file);
            }
            foreach (string path in Files(LayoutFolder, "*.uxml"))
            {
                foreach (XAttribute attribute in XDocument.Load(path).Descendants().Attributes().Where(a => LayoutTexts.Contains(a.Name.LocalName)))
                {
                    Add(texts, attribute.Value, path);
                }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", AssetFolders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    AddSlots(texts, asset, path);
                }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ProjectFolders.Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AddTree(texts, AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
            }
            foreach (string path in SceneCheck.GameScenes.Where(File.Exists))
            {
                AddScene(texts, path);
            }
            return texts;
        }

        /// <summary>The Korean texts in the code that players can see, marked for the table or not.</summary>
        public static IEnumerable<(string File, CodeText Text)> Code() => Files(CodeFolder, "*.cs")
            .Where(path => !NotShown.Any(path.Contains))
            .SelectMany(path => CodeText.Read(File.ReadAllText(path).Replace("\r", "")).Select(text => (path, text)));

        static IEnumerable<string> Files(string folder, string pattern) => Directory.GetFiles(folder, pattern, SearchOption.AllDirectories).Select(path => path.Replace('\\', '/')).OrderBy(path => path, StringComparer.Ordinal);

        static void Add(SortedDictionary<string, SortedSet<string>> texts, string text, string path)
        {
            text = text.Replace("\r", "");
            if (!CodeText.IsKorean(text))
            {
                return;
            }
            if (!texts.TryGetValue(text, out SortedSet<string> files))
            {
                texts.Add(text, files = new SortedSet<string>(StringComparer.Ordinal));
            }
            files.Add(Path.GetFileName(path));
        }

        static void AddScene(SortedDictionary<string, SortedSet<string>> texts, string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen)
            {
                scene = EditorSceneManager.OpenPreviewScene(path);
            }
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    AddTree(texts, root, path);
                }
            }
            finally
            {
                if (!wasOpen)
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
        }

        static void AddTree(SortedDictionary<string, SortedSet<string>> texts, GameObject root, string path)
        {
            foreach (Component part in root.GetComponentsInChildren<Component>(true))
            {
                if (part is TextMesh sign)
                {
                    Add(texts, sign.text, path);
                }
                else if (part is MonoBehaviour)
                {
                    AddSlots(texts, part, path);
                }
            }
        }

        /// <summary>Every text slot of one of the game's own assets or components.</summary>
        static void AddSlots(SortedDictionary<string, SortedSet<string>> texts, UnityEngine.Object of, string path)
        {
            if (of == null || of.GetType().Namespace != nameof(DreamMovers))
            {
                return;
            }
            using var slots = new SerializedObject(of);
            SerializedProperty slot = slots.GetIterator();
            // A text is an array of letters too: do not walk through those.
            for (bool inside = true; slot.Next(inside); inside = slot.propertyType != SerializedPropertyType.String)
            {
                if (slot.propertyType == SerializedPropertyType.String && slot.name != "m_Name" && !NotTexts.Contains($"{of.GetType().Name}.{slot.name}"))
                {
                    Add(texts, slot.stringValue, path);
                }
            }
        }
    }
}
