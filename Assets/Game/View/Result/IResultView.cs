namespace Game.View
{
    /// <summary>ラウンド終了時の記録を表示する。</summary>
    public interface IResultView
    {
        /// <summary>直近の記録または未記録の案内を描画する。</summary>
        void ShowResult(string text);
    }
}