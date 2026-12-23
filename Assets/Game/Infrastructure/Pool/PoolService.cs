using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Game.Infrastructure
{
    /// <summary>生成物の寿命を共有するプールを作成する窓口。</summary>
    public interface IPoolService
    {
        /// <summary>ひな形と返却時の処理を指定して再利用の単位を作る。</summary>
        /// <returns>指定したコンポーネント専用のプール。</returns>
        ComponentPool<T> Create<T>(T prefab, Transform parent, int capacity = 32,
            Action<T> onRent = null, Action<T> onReturn = null) where T : Component;
    }

    /// <summary>用途ごとに作成したプールをまとめて管理する。</summary>
    public sealed class PoolService : IPoolService, IDisposable
    {
        private readonly List<IDisposable> pools = new();
        private bool disposed;

        /// <summary>ひな形と返却時の処理を指定して再利用の単位を作る。</summary>
        /// <returns>指定したコンポーネント専用のプール。</returns>
        public ComponentPool<T> Create<T>(T prefab, Transform parent, int capacity = 32,
            Action<T> onRent = null, Action<T> onReturn = null) where T : Component
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(PoolService));
            }
            if (!prefab)
            {
                throw new ArgumentNullException(nameof(prefab));
            }
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }
            var pool = new ComponentPool<T>(prefab, parent, capacity, onRent, onReturn);
            pools.Add(pool);
            return pool;
        }

        /// <summary>管理しているすべてのプールを解放する。</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            foreach (var pool in pools)
            {
                pool.Dispose();
            }
            pools.Clear();
        }
    }

    /// <summary>非表示の保管場所と使用中のコンポーネントを管理する。</summary>
    public sealed class ComponentPool<T> : IDisposable where T : Component
    {
        private readonly ObjectPool<T> pool;
        private readonly HashSet<T> active = new();
        private readonly Transform parent;
        private readonly Transform storage;
        private readonly Action<T> onRent;
        private bool disposed;
        public int ActiveCount => active.Count;
        public int InactiveCount => pool.CountInactive;

        /// <summary>再利用するオブジェクトの保管場所と返却時の処理を準備する。</summary>
        internal ComponentPool(T prefab, Transform poolParent, int capacity, Action<T> initializeOnRent, Action<T> onReturn)
        {
            parent = poolParent;
            onRent = initializeOnRent;
            storage = new GameObject(prefab.name + " Pool").transform;
            storage.SetParent(poolParent, false);
            storage.gameObject.SetActive(false);
            pool = new ObjectPool<T>(() => Object.Instantiate(prefab, storage, false),
                actionOnRelease: item =>
                {
                    item.gameObject.SetActive(false);
                    item.transform.SetParent(storage, false);
                    onReturn?.Invoke(item);
                },
                actionOnDestroy: item => { if (item) { Object.Destroy(item.gameObject); } },
                defaultCapacity: Mathf.Min(capacity, 8), maxSize: capacity);
        }

        /// <summary>非表示のまま初期化を済ませてから貸し出す。</summary>
        /// <returns>初期化済みで有効なコンポーネント。</returns>
        public T Rent(Action<T> initialize = null)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(ComponentPool<T>));
            }
            T item;
            do { item = pool.Get(); } while (!item);
            active.Add(item);
            try
            {
                item.gameObject.SetActive(false);
                item.transform.SetParent(parent, false);
                onRent?.Invoke(item);
                initialize?.Invoke(item);
                item.gameObject.SetActive(true);
                return item;
            }
            catch
            {
                Return(item);
                throw;
            }
        }

        /// <summary>貸し出した対象だけを一度だけ回収する。</summary>
        /// <returns>このプールで貸し出し中だった場合は true。</returns>
        public bool Return(T item)
        {
            if (!active.Remove(item))
            {
                return false;
            }
            if (item)
            {
                pool.Release(item);
            }
            return true;
        }

        /// <summary>貸し出し中の生成物と保管場所を破棄する。</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            foreach (var item in active)
            {
                if (item)
                {
                    Object.Destroy(item.gameObject);
                }
            }
            active.Clear();
            pool.Dispose();
            if (storage)
            {
                Object.Destroy(storage.gameObject);
            }
        }
    }
}
