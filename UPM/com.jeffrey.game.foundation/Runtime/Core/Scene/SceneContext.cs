namespace Game.Core
{
    /// <summary>ラウンド終了時点の経過秒数を保持する値。</summary>
    public readonly struct ResultData
    {
        public float Seconds { get; }

        /// <summary>計測を続けても変化しない結果として秒数を記録する。</summary>
        public ResultData(float seconds) => Seconds = seconds;
    }

    // 遷移先と引数の型はここで対応付ける。
    /// <summary>遷移先とその画面で受け取れる引数を対応付ける。</summary>
    public abstract class SceneContext
    {
        public SceneId Destination { get; }

        /// <summary>引数の配送先を生成時に固定する。</summary>
        private protected SceneContext(SceneId destination) => Destination = destination;

        /// <summary>ラウンドの記録を結果画面向けに包む。</summary>
        /// <returns>結果画面を宛先とする遷移引数。</returns>
        public static SceneContext<ResultData> Result(ResultData data) =>
            new SceneContext<ResultData>(SceneId.Result, data);
    }

    /// <summary>遷移先とその画面で受け取れる引数を対応付ける。</summary>
    public sealed class SceneContext<T> : SceneContext
    {
        public T Data { get; }

        /// <summary>引数の配送先を生成時に固定する。</summary>
        internal SceneContext(SceneId destination, T data) : base(destination) => Data = data;
    }
}
