using Game.Infrastructure;
using Game.View;
using System;
using System.Collections.Generic;
using System.Threading;
using Game.Core;

namespace Game.Bootstrap
{
    /// <summary>シーンに属する購読と非同期処理、生成物の寿命をまとめる。</summary>
    public sealed class SceneScope : IDisposable
    {
        private readonly CancellationTokenSource lifetime = new();
        private readonly ITickRegistry ticks;
        private readonly List<IDisposable> resources = new();
        private AssetLoader assets;
        private PoolService pools;
        private bool disposed;

        public CancellationToken Token { get; }

        public IAssetLoader Assets
        {
            get
            {
                ThrowIfDisposed();
                return assets ??= new AssetLoader();
            }
        }

        public IPoolService Pools
        {
            get
            {
                ThrowIfDisposed();
                return pools ??= new PoolService();
            }
        }

        public IUIService UI { get; }

        /// <summary>シーンの寿命と全画面で使う UI の管理を開始する。</summary>
        public SceneScope(ITickRegistry tickManager)
        {
            ticks = tickManager;
            Token = lifetime.Token;
            UI = Own(new UIService());
        }

        /// <summary>終了したシーンで新しいサービスを作らないようにする。</summary>
        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(SceneScope));
            }
        }

        /// <summary>受け取った資源をシーン終了時の解放対象に加える。</summary>
        /// <returns>所有権を移した資源そのもの。</returns>
        public T Own<T>(T resource) where T : IDisposable
        {
            if (resource is null)
            {
                throw new ArgumentNullException(nameof(resource));
            }
            if (disposed)
            {
                resource.Dispose();
                throw new ObjectDisposedException(nameof(SceneScope));
            }
            resources.Add(resource);
            return resource;
        }

        /// <summary>更新の登録解除をシーン終了時に実行するよう予約する。</summary>
        public void RegisterTick(object target)
        {
            ThrowIfDisposed();
            Own(ticks.Register(target));
        }

        /// <summary>処理を中止して登録の逆順に解放し、失敗は最後にまとめて通知する。</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            List<Exception> errors = null;
            try
            {
                lifetime.Cancel();
            }
            catch (Exception error)
            {
                (errors ??= new List<Exception>()).Add(error);
            }

            // 利用側を先に解放し、プールが参照するアセットは最後まで保持する。
            for (int i = resources.Count - 1; i >= 0; i--)
            {
                Release(resources[i], ref errors);
            }
            resources.Clear();
            Release(pools, ref errors);
            Release(assets, ref errors);
            lifetime.Dispose();
            if (errors != null)
            {
                throw new AggregateException(errors);
            }
        }

        /// <summary>解放の失敗を記録し、残る資源の後始末を続ける。</summary>
        private static void Release(IDisposable resource, ref List<Exception> errors)
        {
            try
            {
                resource?.Dispose();
            }
            catch (Exception error)
            {
                (errors ??= new List<Exception>()).Add(error);
            }
        }
    }
}
