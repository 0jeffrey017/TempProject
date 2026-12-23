using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace Game.Infrastructure
{
    /// <summary>所有者の寿命に合わせてアセットの取得と生成を行う窓口。</summary>
    public interface IAssetLoader
    {
        /// <summary>型とキーが一致する取得済みのアセットを再利用する。</summary>
        /// <returns>要求された型のアセットを返す非同期処理。</returns>
        UniTask<T> LoadAsync<T>(string address, CancellationToken token = default) where T : Object;

        /// <summary>指定した親の下に生成し、所有者の解放対象に加える。</summary>
        /// <returns>新しく生成したオブジェクトを返す非同期処理。</returns>
        UniTask<GameObject> InstantiateAsync(string address, Transform parent = null,
            CancellationToken token = default);
    }

    // シーンごと、または常駐サービスごとに所有し、異なる寿命の参照を混在させない。
    /// <summary>Addressables のハンドルを保持し、生成物と読み込み済み資源をまとめて解放する。</summary>
    public sealed class AssetLoader : IAssetLoader, IDisposable
    {
        private readonly Dictionary<(Type, string), AsyncOperationHandle> assets = new();
        private readonly List<AsyncOperationHandle<GameObject>> instances = new();
        private readonly CancellationTokenSource lifetime = new();
        private bool disposed;

        /// <summary>型とキーが一致する取得済みのアセットを再利用する。</summary>
        /// <returns>要求された型のアセットを返す非同期処理。</returns>
        public async UniTask<T> LoadAsync<T>(string address, CancellationToken token = default)
            where T : Object
        {
            Validate(address, token);
            var key = (typeof(T), address);
            if (assets.TryGetValue(key, out var cached))
            {
                return (T)cached.Result;
            }

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, lifetime.Token);
            var handle = Addressables.LoadAssetAsync<T>(address);
            bool retained = false;
            try
            {
                var result = await handle.ToUniTask(cancellationToken: linked.Token);
                linked.Token.ThrowIfCancellationRequested();
                retained = assets.TryAdd(key, handle);
                return result;
            }
            finally
            {
                if (!retained && handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
        }

        /// <summary>指定した親の下に生成し、所有者の解放対象に加える。</summary>
        /// <returns>新しく生成したオブジェクトを返す非同期処理。</returns>
        public async UniTask<GameObject> InstantiateAsync(string address, Transform parent = null,
            CancellationToken token = default)
        {
            Validate(address, token);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, lifetime.Token);
            var handle = Addressables.InstantiateAsync(address, parent, trackHandle: false);
            try
            {
                var instance = await handle.ToUniTask(cancellationToken: linked.Token);
                linked.Token.ThrowIfCancellationRequested();
                if (parent is not null && !parent)
                {
                    throw new OperationCanceledException("Prefab parent was destroyed.");
                }
                instances.Add(handle);
                return instance;
            }
            catch
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                throw;
            }
        }

        /// <summary>解放後の利用や不正なアドレスを読み込み前に拒否する。</summary>
        private void Validate(string address, CancellationToken token)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(AssetLoader));
            }
            if (string.IsNullOrWhiteSpace(address))
            {
                throw new ArgumentException(nameof(address));
            }
            token.ThrowIfCancellationRequested();
        }

        /// <summary>進行中の取得を中止し、生成物から順にハンドルを解放する。</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            lifetime.Cancel();
            lifetime.Dispose();
            foreach (var handle in instances)
            {
                if (handle.IsValid())
                {
                    Addressables.ReleaseInstance(handle);
                }
            }
            instances.Clear();
            foreach (var handle in assets.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            assets.Clear();
        }
    }
}
