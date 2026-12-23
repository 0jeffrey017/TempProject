using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>音量と画面、操作設定を統一して扱う窓口。</summary>
    public interface ISettingsService
    {
        bool IsReadOnly { get; }
        int Width { get; }
        int Height { get; }
        bool Fullscreen { get; }
        float MusicVolume { get; }
        float EffectsVolume { get; }

        /// <summary>端末と標準の画面サイズから候補を列挙する。</summary>
        /// <returns>選択可能な解像度の候補。</returns>
        IEnumerable<(int Width, int Height)> GetCandidates();

        /// <summary>音楽と効果音の音量を有効範囲に丸めて反映する。</summary>
        void SetVolume(float music, float effects);

        /// <summary>解像度と表示モードを記録し、プレイヤーで画面に適用する。</summary>
        void SetResolution(int width, int height, bool fullscreen);

        /// <summary>個別の割り当てに新しい入力パスを適用する。</summary>
        void SetBinding(Guid bindingId, string controlPath);

        /// <summary>一括変更に失敗した場合は直前の割り当てに戻す。</summary>
        void SetBindings(string overridesJson);

        /// <summary>現在の設定を次回起動時の復元用に保存する。</summary>
        void Save();

        /// <summary>保存済みの設定を削除して起動時の状態に戻す。</summary>
        void Reset();
    }
}
