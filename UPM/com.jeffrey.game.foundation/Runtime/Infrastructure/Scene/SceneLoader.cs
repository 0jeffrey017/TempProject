using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Game.Test")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Foundation.Demo.Tests")]
#endif

namespace Game.Infrastructure
{
    /// <summary>フェードと進捗表示を伴うシーン遷移を一件ずつ実行する。</summary>
    public sealed class SceneLoader : ISceneLoader, IDisposable
    {
        private AppContext services;
        private readonly CancellationTokenSource shutdown;
        private readonly CancellationToken lifetime;
        private readonly IFadeService fade;
        private readonly ILoadingService loading;
        private readonly Func<string, bool> canLoad;
        public bool IsLoading { get; private set; }

        /// <summary>遷移の寿命と利用する演出を保持する。</summary>
        public SceneLoader(IFadeService fadeService, CancellationToken appLifetime,
            Func<string, bool> canLoadScene = null, ILoadingService loadingService = null)
        {
            fade = fadeService;
            loading = loadingService;
            shutdown = CancellationTokenSource.CreateLinkedTokenSource(appLifetime);
            lifetime = shutdown.Token;
            canLoad = canLoadScene ?? Application.CanStreamedLevelBeLoaded;
        }

        /// <summary>自身を含む共有サービスを Boot で組み立てた後に一度だけ受け取る。</summary>
        public void Initialize(AppContext context)
        {
            if (lifetime.IsCancellationRequested)
            {
                throw new ObjectDisposedException(nameof(SceneLoader));
            }
            if (services != null)
            {
                throw new InvalidOperationException("SceneLoader already initialized.");
            }
            services = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>読み込んだシーンのルートに有効な初期化先が一つだけあることを確認する。</summary>
        /// <returns>対象シーンの初期化を担当するコンポーネント。</returns>
        internal static ISceneBootstrap ResolveBootstrap(Scene scene)
        {
            ISceneBootstrap result = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent<ISceneBootstrap>(out var candidate))
                {
                    continue;
                }
                if (result != null)
                {
                    throw new InvalidOperationException($"Multiple root bootstraps in {scene.name}.");
                }
                if (candidate is not MonoBehaviour behaviour || !behaviour.isActiveAndEnabled)
                {
                    throw new InvalidOperationException($"Inactive bootstrap on {root.name} in {scene.name}.");
                }
                result = candidate;
            }
            return result ?? throw new InvalidOperationException($"Missing root bootstrap in {scene.name}.");
        }

        /// <summary>時間とポーズをリセットし、遷移先へ直接サービスと引数を渡す。</summary>
        private void InitializeScene(Scene scene, SceneContext arrival)
        {
            var bootstrap = ResolveBootstrap(scene);
            services.Pause.SetPaused(false);
            services.Time.Scale = 1f;
            bootstrap.Initialize(services, arrival);
            services.Log.Write(GameLogLevel.Info, "Scene", $"Initialized {scene.name}");
        }

        /// <summary>同時に複数の画面遷移が始まらないよう要求を受け付ける。</summary>
        /// <returns>遷移を受理した場合は true。処理中または終了時は false。</returns>
        public bool TryLoad(SceneId scene, Action beforeLoad = null) =>
            Begin(scene, null, beforeLoad);

        /// <summary>同時に複数の画面遷移が始まらないよう要求を受け付ける。</summary>
        /// <returns>遷移を受理した場合は true。処理中または終了時は false。</returns>
        public bool TryLoad(SceneContext context, Action beforeLoad = null)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            return Begin(context.Destination, context, beforeLoad);
        }

        /// <summary>遷移先を検証し、後続の遷移を遮断して読み込みを開始する。</summary>
        /// <returns>要求を受理した場合は true、処理中または終了時は false。</returns>
        private bool Begin(SceneId scene, SceneContext context, Action beforeLoad)
        {
            if (IsLoading || lifetime.IsCancellationRequested)
            {
                return false;
            }
            if (services == null)
            {
                throw new InvalidOperationException("Initialize SceneLoader before loading a scene.");
            }
            string sceneName = scene.ToString();
            if (!canLoad(sceneName))
            {
                throw new InvalidOperationException($"Missing scene in build settings: {sceneName}");
            }
            IsLoading = true;
            LoadAsync(scene, sceneName, context, beforeLoad).ForgetSafely(lifetime);
            return true;
        }

        /// <summary>画面を覆ってから読み込み、失敗時も操作可能な状態へ戻す。</summary>
        /// <returns>演出と読み込みの終了までを表す処理。</returns>
        private async UniTask LoadAsync(SceneId scene, string destination, SceneContext arrival, Action beforeLoad)
        {
            try
            {
                beforeLoad?.Invoke();
                fade.Prepare(scene);
                await fade.FadeOutAsync(lifetime);
                await LoadSceneAsync(destination, arrival);
                await fade.FadeInAsync(lifetime);
            }
            finally
            {
                IsLoading = false;
                fade.Clear();
            }
        }

        /// <summary>対象シーンの読み込み中だけ通知を購読し、初期化の失敗を呼び出し側に伝える。</summary>
        /// <returns>シーンの有効化と初期化が両方完了するまでの処理。</returns>
        private async UniTask LoadSceneAsync(string destination, SceneContext arrival)
        {
            var initialized = new UniTaskCompletionSource();
            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                if (mode != LoadSceneMode.Single || scene.name != destination || lifetime.IsCancellationRequested)
                {
                    return;
                }
                try
                {
                    // Unity の Start より前に依存を渡すため、通知の中で初期化する。
                    InitializeScene(scene, arrival);
                    initialized.TrySetResult();
                }
                catch (Exception error)
                {
                    initialized.TrySetException(error);
                }
            }

            lifetime.ThrowIfCancellationRequested();
            SceneManager.sceneLoaded += OnLoaded;
            try
            {
                loading?.Begin();
                var operation = SceneManager.LoadSceneAsync(destination, LoadSceneMode.Single);
                while (operation is { isDone: false })
                {
                    loading?.Report(operation.progress);
                    await UniTask.NextFrame(lifetime, cancelImmediately: true);
                }
                loading?.Report(1f);
                await UniTask.NextFrame(lifetime, cancelImmediately: true);
                if (initialized.Task.Status == UniTaskStatus.Pending)
                {
                    throw new InvalidOperationException($"Missing sceneLoaded notification for {destination}.");
                }
                await initialized.Task;
            }
            finally
            {
                SceneManager.sceneLoaded -= OnLoaded;
                loading?.End();
            }
        }

        /// <summary>進行中の演出とロード待機を中止し、以降の要求を拒否する。</summary>
        public void Dispose()
        {
            if (!shutdown.IsCancellationRequested)
            {
                shutdown.Cancel();
            }
            shutdown.Dispose();
        }
    }
}
