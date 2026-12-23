namespace Game.Core
{
    /// <summary>ログの出力対象を重要度で絞り込むための区分。</summary>
    public enum GameLogLevel { Info, Warning, Error, Off }

    /// <summary>実行環境に依存せず分類と重要度を指定して記録する窓口。</summary>
    public interface IGameLogger
    {
        /// <summary>出力基準を満たすメッセージに分類を付けて記録する。</summary>
        void Write(GameLogLevel level, string category, string message);
    }
}
