using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Foundation.Editor
{
    /// <summary>導入直後に使える資料と、プロジェクトへの共有方法を案内する。</summary>
    public sealed class FoundationGuide : EditorWindow
    {
        private const string MenuPath = "Tools/Game Foundation/Getting Started";
        private static string Source => Path.Combine(UnityEditor.PackageManager.PackageInfo.FindForAssembly(
            typeof(FoundationGuide).Assembly).resolvedPath, "Documentation~", "Guide");

        /// <summary>導入時に案内を表示する。バッチ実行や通常の再コンパイルでは画面を開かない。</summary>
        [InitializeOnLoadMethod]
        private static void Register()
        {
            if (!Application.isBatchMode)
            {
                UnityEditor.PackageManager.Events.registeredPackages += changes =>
                {
                    if (changes.added.Any(package => package.name == "com.jeffrey.game.foundation"))
                    {
                        Debug.Log($"Game Foundation の使い方と AI 向け資料は {MenuPath} から開けます。");
                    }
                };
            }
        }

        /// <summary>開発者と AI 向けの案内を開く。</summary>
        [MenuItem(MenuPath)]
        public static void OpenGuide()
        {
            var window = GetWindow<FoundationGuide>("Game Foundation");
            window.minSize = new Vector2(430, 340);
        }

        /// <summary>資料を読む操作と、ファイルを書き出す操作を分けて表示する。</summary>
        private void OnGUI()
        {
            EditorGUILayout.LabelField("Game Foundation", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("基盤は必要な asmdef を参照して使えます。サンプルを試す場合は Import Samples → " +
                "Setup Project → Validate Project の順に実行し、Boot を開いて再生します。", MessageType.Info);
            if (GUILayout.Button("開発ガイドを開く"))
            {
                EditorUtility.OpenWithDefaultApp(Path.Combine(Source, "README.md"));
            }
            if (GUILayout.Button("AI への依頼文をコピー"))
            {
                var path = File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), GuideInstaller.Entry))
                    ? GuideInstaller.Entry : Path.Combine(Source, "README.md");
                EditorGUIUtility.systemCopyBuffer = $"Game Foundation の作業前に {path} を読み、" +
                    "導入先の規約と既存の実装を確認してください。変更内容と動作確認の結果を報告してください。";
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("チームで共有", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox($"資料を {GuideInstaller.Folder}/ に書き出します。既存の資料は上書きしません。" +
                "共有する場合は生成したファイルもソース管理に含めてください。", MessageType.None);
            if (GUILayout.Button("資料だけを書き出す"))
            {
                Share(false);
            }
            EditorGUILayout.HelpBox("次の案内をプロジェクト直下の AGENTS.md に1回だけ追記します。ファイルがなければ作成します。\n" +
                GuideInstaller.Instruction, MessageType.None);
            if (GUILayout.Button("資料を書き出して AGENTS.md に案内を追加"))
            {
                Share(true);
            }
        }

        /// <summary>利用者が選択した資料を導入先のルートに書き出す。</summary>
        private static void Share(bool includeInstructions)
        {
            try
            {
                var project = Path.GetDirectoryName(Application.dataPath);
                GuideInstaller.Install(Source, project, includeInstructions);
                EditorUtility.RevealInFinder(Path.Combine(project, GuideInstaller.Entry));
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                error is System.Text.DecoderFallbackException)
            {
                EditorUtility.DisplayDialog("Game Foundation", error.Message, "閉じる");
            }
        }
    }
}
