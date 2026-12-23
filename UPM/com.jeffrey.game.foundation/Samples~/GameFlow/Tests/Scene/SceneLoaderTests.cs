using System;
using Game.Bootstrap;
using Game.Infrastructure;
using Game.View;
using NUnit.Framework;
using SerializedObject = UnityEditor.SerializedObject;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Test
{
    /// <summary>実際のシーンを保存せずに開き、起動先の特定と配置ミスの検出を確認する。</summary>
    public sealed class SceneLoaderTests
    {
        private static string DemoRoot => System.IO.Path.GetDirectoryName(UnityEditor.AssetDatabase.GUIDToAssetPath("68a5fec9184040908b6db57d46b330f4")).Replace((char)92, (char)47);
        /// <summary>UI や他のスクリプトと同居せず、専用のオブジェクトに配置されていることを確認する。</summary>
        private static void AssertDedicatedHost(MonoBehaviour behaviour)
        {
            Assert.IsNull(behaviour.transform.parent, behaviour.name);
            CollectionAssert.AreEquivalent(new Component[] { behaviour.transform, behaviour },
                behaviour.GetComponents<Component>(), behaviour.name);
        }

        /// <summary>常駐する起動元も専用のルートに配置する。</summary>
        [Test]
        public void AppBootstrapHasDedicatedRoot()
        {
            var scene = EditorSceneManager.OpenPreviewScene($"{DemoRoot}/Scenes/Boot.unity");
            try
            {
                var roots = Array.FindAll(scene.GetRootGameObjects(), root => root.TryGetComponent<AppBootstrap>(out _));
                Assert.AreEqual(1, roots.Length);
                AssertDedicatedHost(roots[0].GetComponent<AppBootstrap>());
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>各遷移先で固有の初期化先がルートから取得できることを確認する。</summary>
        [TestCase("Title", typeof(TitleBootstrap))]
        [TestCase("MainGame", typeof(MainGameBootstrap))]
        [TestCase("Result", typeof(ResultBootstrap))]
        public void ResolvesSceneRoot(string sceneName, Type expected)
        {
            var scene = EditorSceneManager.OpenPreviewScene($"{DemoRoot}/Scenes/{sceneName}.unity");
            try
            {
                Assert.AreEqual(expected, SceneLoader.ResolveBootstrap(scene).GetType());
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>各起動元から同じシーンの View と必須 UI へ参照がつながることを確認する。</summary>
        [TestCase("Title", typeof(TitleView))]
        [TestCase("MainGame", typeof(MainGameView))]
        [TestCase("Result", typeof(ResultView))]
        public void BootstrapReferencesItsSceneView(string sceneName, Type expected)
        {
            var scene = EditorSceneManager.OpenPreviewScene($"{DemoRoot}/Scenes/{sceneName}.unity");
            try
            {
                var bootstrap = (SceneBootstrap)SceneLoader.ResolveBootstrap(scene);
                using var serialized = new SerializedObject(bootstrap);
                var module = serialized.FindProperty("uiInputModule").objectReferenceValue
                    as UnityEngine.InputSystem.UI.InputSystemUIInputModule;
                Assert.IsNotNull(module);
                Assert.AreEqual(scene, module.gameObject.scene);
                Assert.IsFalse(module.enabled);
                Assert.AreEqual(DemoRoot + "/Foundation.inputactions", UnityEditor.AssetDatabase.GetAssetPath(module.actionsAsset));
                Assert.AreSame(module.actionsAsset, module.submit.action.actionMap.asset);
                Assert.AreSame(module.actionsAsset, module.cancel.action.actionMap.asset);
                var view = serialized.FindProperty("view").objectReferenceValue as SceneView;
                Assert.IsInstanceOf(expected, view);
                Assert.AreEqual(scene, view.gameObject.scene);
                Assert.IsTrue(view.isActiveAndEnabled);
                view.ValidateReferences();
                AssertDedicatedHost(bootstrap);
                AssertDedicatedHost(view);
                Assert.AreEqual(scene, view.Screen.gameObject.scene);
                Assert.AreNotSame(view.gameObject, view.Screen.gameObject);
                if (bootstrap is TitleBootstrap)
                {
                    var panel = serialized.FindProperty("settingsPanel").objectReferenceValue as SettingsPanel;
                    Assert.IsNotNull(panel);
                    AssertDedicatedHost(panel);
                    Assert.AreEqual(scene, panel.Panel.gameObject.scene);
                    Assert.IsFalse(panel.gameObject.activeSelf);
                    Assert.IsFalse(panel.Panel.gameObject.activeSelf);
                    using var controls = new SerializedObject(panel);
                    foreach (string key in new[] { "resetAll", "confirmation", "confirmReset", "keepSettings" })
                    {
                        Assert.IsNotNull(controls.FindProperty(key).objectReferenceValue, key);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>無効、重複、子階層への配置を初期化前に拒否することを確認する。</summary>
        [Test]
        public void RejectsInvalidBootstrapLayout()
        {
            var scene = EditorSceneManager.OpenPreviewScene($"{DemoRoot}/Scenes/Title.unity");
            try
            {
                var title = (TitleBootstrap)SceneLoader.ResolveBootstrap(scene);
                title.enabled = false;
                StringAssert.Contains("Inactive", Assert.Throws<InvalidOperationException>(
                    () => SceneLoader.ResolveBootstrap(scene)).Message);
                title.enabled = true;
                var duplicate = UnityEngine.Object.Instantiate(title, title.transform);
                var other = duplicate.gameObject;
                other.transform.SetParent(null);
                StringAssert.Contains("Multiple", Assert.Throws<InvalidOperationException>(
                    () => SceneLoader.ResolveBootstrap(scene)).Message);
                UnityEngine.Object.DestroyImmediate(duplicate);
                title.transform.SetParent(other.transform);
                StringAssert.Contains("Missing", Assert.Throws<InvalidOperationException>(
                    () => SceneLoader.ResolveBootstrap(scene)).Message);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
