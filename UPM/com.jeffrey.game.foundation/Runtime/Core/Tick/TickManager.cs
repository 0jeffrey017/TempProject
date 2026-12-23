using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>通常フレームの経過秒数を受け取る処理の契約。</summary>
    public interface ITick
    {
        /// <summary>通常更新の経過時間を対象の処理に反映する。</summary>
        void Tick(float deltaTime);
    }

    /// <summary>固定間隔の更新で経過秒数を受け取る処理の契約。</summary>
    public interface IFixedTick
    {
        /// <summary>固定間隔の経過時間を対象の処理に反映する。</summary>
        void FixedTick(float deltaTime);
    }

    /// <summary>通常更新後に経過秒数を受け取る処理の契約。</summary>
    public interface ILateTick
    {
        /// <summary>通常更新後の処理に経過時間を反映する。</summary>
        void LateTick(float deltaTime);
    }

    /// <summary>更新処理の登録と解除を呼び出し元の寿命に結び付ける窓口。</summary>
    public interface ITickRegistry
    {
        /// <summary>対象が実装するすべての更新フェーズをまとめて登録する。</summary>
        /// <returns>破棄すると全フェーズから登録を解除するハンドル。</returns>
        IDisposable Register(object target);
    }

    /// <summary>更新対象を登録順に呼び、走査中の追加と解除を管理する。</summary>
    public sealed class TickManager : ITickRegistry
    {
        private readonly List<Entry> entries = new();
        private bool dispatching;

        /// <summary>一つの更新対象とその登録解除の責務を保持する。</summary>
        private sealed class Entry : IDisposable
        {
            private readonly TickManager owner;
            public object Target { get; private set; }

            /// <summary>解除先の管理者と呼び出す対象を関連付ける。</summary>
            public Entry(TickManager tickManager, object target)
            {
                owner = tickManager;
                Target = target;
            }

            /// <summary>更新先を即座に無効化し、走査中はリストからの削除を遅らせる。</summary>
            public void Dispose()
            {
                Target = null;
                if (!owner.dispatching)
                {
                    owner.entries.Remove(this);
                }
            }
        }

        /// <summary>対象が実装するすべての更新フェーズをまとめて登録する。</summary>
        /// <returns>破棄すると全フェーズから登録を解除するハンドル。</returns>
        public IDisposable Register(object target)
        {
            if (target is not (ITick or IFixedTick or ILateTick))
            {
                throw new ArgumentException("Expected a tick interface.", nameof(target));
            }
            foreach (var entry in entries)
            {
                if (ReferenceEquals(entry.Target, target))
                {
                    throw new InvalidOperationException("Already registered.");
                }
            }
            var registration = new Entry(this, target);
            entries.Add(registration);
            return registration;
        }

        /// <summary>通常更新の経過時間を対象の処理に反映する。</summary>
        public void Tick(float dt) => Run<ITick>(dt, static (x, t) => x.Tick(t));

        /// <summary>固定間隔の経過時間を対象の処理に反映する。</summary>
        public void FixedTick(float dt) => Run<IFixedTick>(dt, static (x, t) => x.FixedTick(t));

        /// <summary>通常更新後の処理に経過時間を反映する。</summary>
        public void LateTick(float dt) => Run<ILateTick>(dt, static (x, t) => x.LateTick(t));

        /// <summary>開始時点の登録だけを走査し、途中で解除された対象を除外する。</summary>
        private void Run<T>(float dt, Action<T, float> invoke)
        {
            if (dispatching)
            {
                throw new InvalidOperationException("Nested tick dispatch.");
            }
            dispatching = true;
            try
            {
                // 今回の走査中に追加された対象は次回から実行する。
                int count = entries.Count;
                for (int i = 0; i < count; i++)
                {
                    if (entries[i].Target is T target)
                    {
                        invoke(target, dt);
                    }
                }
            }
            finally
            {
                dispatching = false;
                entries.RemoveAll(static entry => entry.Target == null);
            }
        }
    }
}
