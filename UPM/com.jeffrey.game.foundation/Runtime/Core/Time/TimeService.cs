using System;

namespace Game.Core
{
    /// <summary>ゲーム内の経過時間と実時間を区別して提供する。</summary>
    public interface ITimeService
    {
        float Scale { get; set; }
        float DeltaTime { get; }
        float UnscaledDeltaTime { get; }
        double Elapsed { get; }
        double RealElapsed { get; }
    }

    /// <summary>一時停止とロード中の制約をゲーム時間だけに適用する。</summary>
    public sealed class TimeService : ITimeService
    {
        private readonly IPauseService pause;
        private float scale = 1f;

        /// <summary>時間の進行可否を決める停止状態の参照を保持する。</summary>
        public TimeService(IPauseService pauseService) => pause = pauseService;

        public float Scale
        {
            get => scale;
            set
            {
                if (value < 0 || float.IsNaN(value) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }
                scale = value;
            }
        }

        public float DeltaTime { get; private set; }
        public float UnscaledDeltaTime { get; private set; }
        public double Elapsed { get; private set; }
        public double RealElapsed { get; private set; }

        /// <summary>経過時間にゲームの倍率と停止条件を適用する。</summary>
        /// <returns>停止中やロード中はゼロ、それ以外は倍率適用後の秒数。</returns>
        public float GameDelta(float delta, bool loading) =>
            loading || pause.IsPaused ? 0f : delta * scale;

        /// <summary>フレームの実時間とゲーム時間をそれぞれ更新する。</summary>
        public void Advance(float delta, float unscaledDelta, bool loading)
        {
            DeltaTime = GameDelta(delta, loading);
            UnscaledDeltaTime = unscaledDelta;
            Elapsed += DeltaTime;
            RealElapsed += unscaledDelta;
        }
    }
}
