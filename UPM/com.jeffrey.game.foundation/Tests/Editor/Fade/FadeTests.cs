using System;
using Game.Core;
using Game.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Test
{
    /// <summary>演出の種類によらず表示と入力が正しい終点に達することを検証する。</summary>
    public sealed class FadeTests
    {
        /// <summary>全演出の描画値と終了後の入力復帰を確認する。</summary>
        [Test]
        public void AllStylesCoverAndClearWithoutLeavingInputBlocked()
        {
            var root = new GameObject("Fade", typeof(RectTransform));
            var image = root.AddComponent<Image>();
            var shader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.jeffrey.game.foundation/Runtime/Infrastructure/Resources/Game/SceneFade.shader");
            var original = image.material;
            var group = root.AddComponent<CanvasGroup>();
            try
            {
                foreach (FadeStyle style in Enum.GetValues(typeof(FadeStyle)))
                {
                    var profile = new FadeProfile(SceneId.MainGame, style, FadeStyle.Solid,
                        new Color(1f, 0f, 0f, 0f), 0, 0);
                    using (var fade = new FadeService(group, 0, new[] { profile }, image, shader))
                    {
                        fade.Clear();
                        fade.Prepare(SceneId.MainGame);
                        fade.FadeOutAsync(default).GetAwaiter().GetResult();
                        Assert.AreEqual("Game/SceneFade", image.material.shader.name);
                        Assert.AreEqual((float)style, image.material.GetFloat("_Style"));
                        Assert.AreEqual(1f, image.material.GetFloat("_Coverage"));
                        Assert.AreEqual(Color.red, image.color);
                        Assert.IsTrue(group.blocksRaycasts);
                        fade.FadeInAsync(default).GetAwaiter().GetResult();
                        Assert.Zero(image.material.GetFloat("_Style"));
                        Assert.Zero(group.alpha);
                        Assert.IsFalse(group.blocksRaycasts);

                        fade.Prepare(SceneId.Title);
                        Assert.AreEqual(Color.black, image.color);
                    }
                    Assert.AreSame(original, image.material);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>演出の途中で解除すると待機がキャンセルされ、入力が復帰することを確認する。</summary>
        [Test]
        public void ClearCancelsRunningFade()
        {
            var root = new GameObject("Overlay");
            try
            {
                var group = root.AddComponent<CanvasGroup>();
                using var fade = new FadeService(group, 1f);
                var pending = fade.FadeInAsync(default);
                fade.Clear();
                Assert.Catch<OperationCanceledException>(() => pending.GetAwaiter().GetResult());
                Assert.Zero(group.alpha);
                Assert.IsFalse(group.blocksRaycasts);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>補間曲線の両端で完全に隠れた状態と表示状態になることを確認する。</summary>
        [Test]
        public void EasingAlwaysReachesBothEndpoints()
        {
            var profile = new FadeProfile(SceneId.Result, FadeStyle.Iris, FadeStyle.Iris, Color.black);
            Assert.Zero(profile.Evaluate(-1f));
            Assert.AreEqual(0.5f, profile.Evaluate(0.5f), 0.001f);
            Assert.AreEqual(1f, profile.Evaluate(1.1f));
        }
    }
}
