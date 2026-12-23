using System;

namespace Game.Core
{
    /// <summary>設定画面を開いてから確定または取り消すまでの編集状態を管理する。</summary>
    public sealed class SettingsEditSession
    {
        private readonly ISettingsService settings;
        private readonly IKeyBindingService bindings;
        private SettingsData original;
        private ResolutionSelection sizes;

        public bool IsEditing { get; private set; }
        public bool Fullscreen { get; private set; }
        public (int Width, int Height) Size => sizes.Current;

        /// <summary>試聴とキー変更を反映するサービスを受け取る。</summary>
        public SettingsEditSession(ISettingsService settingsService, IKeyBindingService keyBindings)
        {
            settings = settingsService;
            bindings = keyBindings;
        }

        /// <summary>現在の設定を控えて解像度の候補を作る。</summary>
        /// <returns>初期表示に使う設定値。</returns>
        public SettingsData Begin()
        {
            if (IsEditing)
            {
                throw new InvalidOperationException("Settings are already being edited.");
            }
            original = new SettingsData(settings.MusicVolume, settings.EffectsVolume, bindings.ExportBindings(),
                settings.Width, settings.Height, settings.Fullscreen);
            Fullscreen = original.Fullscreen;
            sizes = new ResolutionSelection(original.Width, original.Height, settings.GetCandidates());
            IsEditing = true;
            return original;
        }

        /// <summary>適用予定の画面モードを切り替える。</summary>
        public void ToggleMode() => Fullscreen = !Fullscreen;

        /// <summary>適用予定の解像度を変更する。</summary>
        public void Step(int direction) => sizes.Step(direction);

        /// <summary>編集中の音量を試聴する。</summary>
        public void PreviewVolume(float music, float effects) => settings.SetVolume(music, effects);

        /// <summary>変更後のキーが競合した場合に直前の設定を復元する。</summary>
        /// <returns>新しいキーを使用できる場合は true。</returns>
        public bool AcceptBinding(Guid bindingId, string previousBindings)
        {
            if (!bindings.HasKeyboardConflict(bindingId))
            {
                return true;
            }
            settings.SetBindings(previousBindings);
            return false;
        }

        /// <summary>保存が成功した場合だけ編集を完了し、失敗時は画面設定を戻す。</summary>
        public void Apply()
        {
            if (!IsEditing)
            {
                return;
            }
            int width = settings.Width, height = settings.Height;
            bool savedMode = settings.Fullscreen;
            bool change = Size.Width != width || Size.Height != height || Fullscreen != savedMode;
            try
            {
                if (change)
                {
                    settings.SetResolution(Size.Width, Size.Height, Fullscreen);
                }
                settings.Save();
                IsEditing = false;
            }
            catch
            {
                if (change)
                {
                    settings.SetResolution(width, height, savedMode);
                }
                throw;
            }
        }

        /// <summary>確認済みの初期化が成功したら編集前の値へ戻さず終了する。</summary>
        public void Reset()
        {
            if (!IsEditing)
            {
                return;
            }
            settings.Reset();
            IsEditing = false;
        }

        /// <summary>未確定の試聴とキー変更を開始時点に戻す。</summary>
        public void Cancel()
        {
            if (!IsEditing)
            {
                return;
            }
            IsEditing = false;
            settings.SetVolume(original.Music, original.Effects);
            settings.SetBindings(original.Bindings);
        }
    }
}
