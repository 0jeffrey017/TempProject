namespace Game.Core
{
    /// <summary>読み込みの開始から終了までの進捗を公開する。</summary>
    public interface ILoadingService
    {
        bool IsLoading { get; }
        float Progress { get; }

        /// <summary>経過時間と進捗を初期化して表示の待機を始める。</summary>
        void Begin();

        /// <summary>進捗の後退を防ぎ、表示開始後にバーと割合を更新する。</summary>
        void Report(float progress);

        /// <summary>進捗の受付を終了し、待機表示を隠す。</summary>
        void End();
    }
}
