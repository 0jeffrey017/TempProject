using System;

namespace Game.Core
{
    /// <summary>一時停止の状態と変更通知を共有する窓口。</summary>
    public interface IPauseService
    {
        bool IsPaused { get; }
        event Action<bool> PauseChanged;

        /// <summary>指定された停止状態を反映し、同じ状態への再通知を防ぐ。</summary>
        void SetPaused(bool paused);
    }

    /// <summary>停止状態が変化したときだけ購読者へ通知する。</summary>
    public sealed class PauseService : IPauseService
    {
        public bool IsPaused { get; private set; }
        public event Action<bool> PauseChanged;

        /// <summary>指定された停止状態を反映し、同じ状態への再通知を防ぐ。</summary>
        public void SetPaused(bool paused)
        {
            if (IsPaused == paused)
            {
                return;
            }

            IsPaused = paused;
            PauseChanged?.Invoke(paused);
        }
    }
}
