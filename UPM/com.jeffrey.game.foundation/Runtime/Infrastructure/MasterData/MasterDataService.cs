using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>キーと型を指定して共有データを参照する窓口。</summary>
    public interface IMasterDataService
    {
        /// <summary>登録の有無と参照の生存、要求された型を検証する。</summary>
        /// <returns>指定された型の有効な登録データ。</returns>
        T Get<T>(string key) where T : ScriptableObject;

        /// <summary>型とキーが一致する取得済みのアセットを再利用する。</summary>
        /// <returns>要求された型のアセットを返す非同期処理。</returns>
        UniTask<T> LoadAsync<T>(string key, CancellationToken token = default) where T : ScriptableObject;
    }

    /// <summary>起動時の登録と非同期取得の結果を同じキーで管理する。</summary>
    public sealed class MasterDataService : IMasterDataService, IDisposable
    {
        private readonly Dictionary<string, ScriptableObject> records = new(StringComparer.Ordinal);
        private readonly AssetLoader assets = new();
        private bool disposed;

        /// <summary>初期データをアセット名で登録し、重複を拒否する。</summary>
        public MasterDataService(IEnumerable<ScriptableObject> initial)
        {
            if (initial == null)
            {
                return;
            }
            foreach (var data in initial)
            {
                if (!data)
                {
                    continue;
                }
                if (!records.TryAdd(data.name, data))
                {
                    throw new ArgumentException($"Duplicate master data key: {data.name}");
                }
            }
        }

        /// <summary>登録の有無と参照の生存、要求された型を検証する。</summary>
        /// <returns>指定された型の有効な登録データ。</returns>
        public T Get<T>(string key) where T : ScriptableObject
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(MasterDataService));
            }
            if (!records.TryGetValue(key, out var data))
            {
                throw new KeyNotFoundException(key);
            }
            if (!data)
            {
                throw new MissingReferenceException($"Master data has been destroyed: {key}");
            }
            if (data is T result)
            {
                return result;
            }
            throw new InvalidCastException($"{key} is not {typeof(T).Name}");
        }

        /// <summary>型とキーが一致する取得済みのアセットを再利用する。</summary>
        /// <returns>要求された型のアセットを返す非同期処理。</returns>
        public async UniTask<T> LoadAsync<T>(string key, CancellationToken token = default)
            where T : ScriptableObject
        {
            token.ThrowIfCancellationRequested();
            if (!records.ContainsKey(key))
            {
                var data = await assets.LoadAsync<T>(key, token);
                if (disposed)
                {
                    throw new ObjectDisposedException(nameof(MasterDataService));
                }
                records.TryAdd(key, data);
            }
            return Get<T>(key);
        }

        /// <summary>登録を解除し、追加取得したデータのハンドルを解放する。</summary>
        public void Dispose()
        {
            disposed = true;
            records.Clear();
            assets.Dispose();
        }
    }
}
