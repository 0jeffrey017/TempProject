#if UNITY_EDITOR
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Game.Bootstrap
{
    /// <summary>編集中のシーンを記録し、どのシーンからの再生も Boot 経由にする。</summary>
    [InitializeOnLoad]
    internal static class BootPlayMode
    {
        private const string Directory = "Assets/Game/Scenes/";
        private const string Key = "Game.Bootstrap.PlayDestination";

        /// <summary>エディターの初期化と再生状態の変更を監視する。</summary>
        static BootPlayMode()
        {
            EditorApplication.delayCall += Configure;
            EditorApplication.playModeStateChanged += OnStateChanged;
        }

        internal static SceneId Destination =>
            (SceneId)SessionState.GetInt(Key, (int)SceneId.Title);

        /// <summary>再生時に最初に開くシーンを Boot に固定する。</summary>
        private static void Configure()
        {
            EditorSceneManager.playModeStartScene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>(Directory + "Boot.unity");
        }

        /// <summary>編集モード終了時に対象シーンを判定し、ドメイン再読み込みを越えて保持する。</summary>
        private static void OnStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.ExitingEditMode)
            {
                return;
            }

            // ドメインリロードをまたいで、再生前に編集中だった画面を引き継ぐ。
            var scene = SceneManager.GetActiveScene();
            var destination = SceneId.Title;
            if (System.Enum.TryParse<SceneId>(scene.name, out var id) &&
                System.Enum.IsDefined(typeof(SceneId), id) &&
                scene.path == Directory + id + ".unity")
            {
                destination = id;
            }
            SessionState.SetInt(Key, (int)destination);
        }
    }
}
#endif
