using System;

namespace Game.View
{
    /// <summary>設定画面が通知する操作を定義し、表示をサービス実装から切り離す。</summary>
    public interface ISettingsActions
    {
        /// <summary>音量スライダーの変更を試聴に反映する。</summary>
        void PreviewVolume(float musicPercent, float effectsPercent);

        /// <summary>前後の解像度候補へ移動する。</summary>
        void Step(int direction);

        /// <summary>表示モードの選択を切り替える。</summary>
        void ToggleMode();

        /// <summary>指定したキーの変更を受け付ける。</summary>
        void Capture(Guid id);

        /// <summary>表示対象のキーを初期設定へ戻す。</summary>
        void ResetKeys();

        /// <summary>設定全体を初期化する前に確認を求める。</summary>
        void RequestReset();

        /// <summary>編集内容の保存を要求する。</summary>
        void Apply();

        /// <summary>取り消しボタンから画面を閉じる。</summary>
        void Close();

        /// <summary>非表示になった画面の未確定の変更を取り消す。</summary>
        void Cancel();
    }
}
