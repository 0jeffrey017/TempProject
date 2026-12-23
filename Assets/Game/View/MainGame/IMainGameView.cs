namespace Game.View
{
    /// <summary>プレイ中の操作案内を表示する。</summary>
    public interface IMainGameView
    {
        /// <summary>現在のポーズ状態に応じた案内を描画する。</summary>
        void ShowHint(string text);
    }
}
