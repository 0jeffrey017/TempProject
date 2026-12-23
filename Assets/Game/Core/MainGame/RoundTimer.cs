namespace Game.Core
{
    /// <summary>ゲームが進行した秒数をラウンド単位で記録する。</summary>
    public sealed class RoundTimer : ITick
    {
        public float Seconds { get; private set; }

        /// <summary>停止時間を除いた経過秒数を記録に加える。</summary>
        public void Tick(float deltaTime) => Seconds += deltaTime;
    }
}
