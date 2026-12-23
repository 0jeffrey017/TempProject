using System;
using System.Collections.Generic;
using System.Threading;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Test
{
    /// <summary>各サービスが中断や失敗時に状態を復元することを検証する。</summary>
    public sealed class ServiceTests
    {
        /// <summary>停止状態の重複通知が発生しないことを確認する。</summary>
        [Test]
        public void PauseOnlyNotifiesOnChange()
        {
            var pause = new PauseService();
            var changes = new List<bool>();
            pause.PauseChanged += changes.Add;
            pause.SetPaused(false);
            pause.SetPaused(true);
            pause.SetPaused(true);
            pause.SetPaused(false);
            CollectionAssert.AreEqual(new[] { true, false }, changes);
        }

        /// <summary>即時切り替えでも入力の遮断と解除が働くことを確認する。</summary>
        [Test]
        public void InstantFadeBlocksAndRestoresRaycasts()
        {
            var root = new GameObject("Overlay");
            try
            {
                var overlay = root.AddComponent<CanvasGroup>();
                var fade = new FadeService(overlay, 0);
                fade.FadeInAsync(default).GetAwaiter().GetResult();
                Assert.Zero(overlay.alpha);
                Assert.IsFalse(overlay.blocksRaycasts);
                fade.FadeOutAsync(default).GetAwaiter().GetResult();
                Assert.AreEqual(1f, overlay.alpha);
                Assert.IsTrue(overlay.blocksRaycasts);
                fade.Clear();
                Assert.IsFalse(overlay.blocksRaycasts);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>保存失敗時に遷移ロックが解除されエラーが報告されることを確認する。</summary>
        [Test]
        public void FailedSaveUnlocksTransitionAndReportsError()
        {
            var root = new GameObject("Overlay");
            try
            {
                var overlay = root.AddComponent<CanvasGroup>();
                var fade = new FadeService(overlay, 0);
                using var scenes = new SceneLoader(fade, default, sceneName => sceneName == "Result");
                scenes.Initialize(new Game.Infrastructure.AppContext(scenes, null, null, null, null, null,
                    null, null, null, null, null, null));
                LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: save failed"));
                scenes.TryLoad(SceneId.Result, () =>
                {
                    Assert.IsFalse(scenes.TryLoad(SceneId.Title));
                    throw new InvalidOperationException("save failed");
                });
                Assert.IsFalse(scenes.IsLoading);
                Assert.IsFalse(overlay.blocksRaycasts);
                Assert.Zero(overlay.alpha);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>暗転中に遷移元が破棄されてもロードに進まず、入力制限を解除することを確認する。</summary>
        [Test]
        public void DisposingLoaderCancelsFadeAndUnlocksTransition()
        {
            var root = new GameObject("Overlay");
            try
            {
                var overlay = root.AddComponent<CanvasGroup>();
                using var fade = new FadeService(overlay, 5f);
                fade.Clear();
                using var scenes = new SceneLoader(fade, default, _ => true);
                scenes.Initialize(new Game.Infrastructure.AppContext(scenes, null, null, null, null, null,
                    null, null, null, null, null, null));
                Assert.IsTrue(scenes.TryLoad(SceneId.Title));
                Assert.IsTrue(scenes.IsLoading);
                scenes.Dispose();
                Assert.IsFalse(scenes.IsLoading);
                Assert.IsFalse(overlay.blocksRaycasts);
                Assert.IsFalse(scenes.TryLoad(SceneId.Title));
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>中止や解放後に追加の読み込みが始まらないことを確認する。</summary>
        [Test]
        public void CancellationAndDisposalPreventResourceRequests()
        {
            var assets = new AssetLoader();
            var cancelled = new CancellationToken(true);
            Assert.Catch<OperationCanceledException>(() =>
                assets.LoadAsync<TextAsset>("ignored", cancelled).GetAwaiter().GetResult());
            assets.Dispose();
            assets.Dispose();
            Assert.Throws<ObjectDisposedException>(() =>
                assets.InstantiateAsync("ignored").GetAwaiter().GetResult());
        }

        /// <summary>想定した寿命終了以外の例外が報告されることを確認する。</summary>
        [Test]
        public void ForgetSafelyOnlySuppressesExpectedCancellation()
        {
            var cancelled = new CancellationToken(true);
            UniTask.FromCanceled(cancelled).ForgetSafely(cancelled);
            LogAssert.NoUnexpectedReceived();
            LogAssert.Expect(LogType.Exception, new Regex("OperationCanceledException"));
            UniTask.FromCanceled(cancelled).ForgetSafely(default);
        }
    }
}
