using System;

namespace Game.View
{
    /// <summary>シーンの表示準備と操作通知を Unity のコンポーネント型から分離する。</summary>
    public interface ISceneView
    {
        bool IsVisible { get; }
        bool CanAdvance { get; }
        bool HasSelection { get; }
        event Action AdvanceRequested;
        event Action VisibilityChanged;

        /// <summary>参照を検証し、画面と最初の選択項目を表示する。</summary>
        void Show(IUIService uiService);
    }
}
