using System;

namespace Game.View
{
    /// <summary>タイトルから設定を開く操作を通知する。</summary>
    public interface ITitleView
    {
        event Action SettingsRequested;
    }
}
