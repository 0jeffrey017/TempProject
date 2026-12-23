using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;

namespace Foundation.Editor
{
    /// <summary>利用者が選んだときだけサンプルを導入、検証する。</summary>
    public static class FoundationMenu
    {
        private const string Menu = "Tools/Game Foundation/";
        private const string InputGuid = "68a5fec9184040908b6db57d46b330f4";
        private static readonly string[] Scenes = { "Boot", "Title", "MainGame", "Result" };

        /// <summary>既存のサンプルを上書きせずに取り込む。</summary>
        [MenuItem(Menu + "Import Samples")]
        public static void ImportSamples()
        {
            var sample = Sample.FindByPackage("com.jeffrey.game.foundation", null).Single();
            if (sample.isImported || !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(InputGuid)))
            {
                Debug.LogWarning("Game Flow already exists. Existing files were preserved.");
                return;
            }
            if (!sample.Import())
            {
                Debug.LogError("Game Flow import failed.");
            }
        }

        /// <summary>必要なシーンとフォントを確認し、同名シーンとの競合を防ぐ。</summary>
        private static string[] ResolveScenes()
        {
            var inputPath = AssetDatabase.GUIDToAssetPath(InputGuid);
            if (string.IsNullOrEmpty(inputPath))
            {
                throw new InvalidOperationException("Import Game Flow from the package Samples first.");
            }
            if (string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath("8f586378b4e144a9851e7b34d9b748ee")))
            {
                throw new InvalidOperationException("Import TMP Essential Resources first.");
            }
            var folder = Path.GetDirectoryName(inputPath).Replace('\\', '/');
            var paths = new List<string>();
            foreach (var sceneName in Scenes)
            {
                var path = $"{folder}/Scenes/{sceneName}.unity";
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
                {
                    throw new FileNotFoundException(path);
                }
                foreach (var entry in EditorBuildSettings.scenes)
                {
                    if (string.Equals(Path.GetFileNameWithoutExtension(entry.path), sceneName, StringComparison.OrdinalIgnoreCase)
                        && (entry.path != path || !entry.enabled))
                    {
                        throw new InvalidOperationException($"Resolve the conflicting or disabled scene first: {entry.path}");
                    }
                }
                paths.Add(path);
            }
            return paths.ToArray();
        }

        /// <summary>ビルドリストの既存項目と順序を保ち、未登録シーンだけを末尾に追加する。</summary>
        [MenuItem(Menu + "Setup Project")]
        public static void SetupProject()
        {
            var paths = ResolveScenes();
            var entries = EditorBuildSettings.scenes.ToList();
            foreach (var path in paths)
            {
                if (!entries.Any(entry => entry.path == path))
                {
                    entries.Add(new EditorBuildSettingsScene(path, true));
                }
            }
            EditorBuildSettings.scenes = entries.ToArray();
            ValidateProject();
        }

        /// <summary>設定を変更せずにサンプルの登録を検査する。</summary>
        [MenuItem(Menu + "Validate Project")]
        public static void ValidateProject()
        {
            var paths = ResolveScenes();
            foreach (var path in paths)
            {
                if (!EditorBuildSettings.scenes.Any(entry => entry.enabled && entry.path == path))
                {
                    throw new InvalidOperationException($"Missing build scene: {path}. Run Setup Project.");
                }
            }
            Debug.Log($"Game Flow ready. Open {paths[0]} to play.");
        }
    }
}
