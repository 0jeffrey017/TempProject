using System;
using System.IO;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>実行中の設定を各サービスに反映し、専用スロットに保存する。</summary>
    public sealed class SettingsService : ISettingsService
    {
        private readonly SettingsStore save;
        private readonly ISoundService<AudioClip> sound;
        private readonly IKeyBindingService input;
        private readonly IGameLogger log;
        private readonly SettingsData defaults;
        private (int Width, int Height, bool Fullscreen) display;

        public bool IsReadOnly { get; private set; }

        public float MusicVolume => sound.MusicVolume;
        public float EffectsVolume => sound.EffectsVolume;

        /// <summary>標準の横長サイズと端末が報告する解像度を収集する。</summary>
        /// <returns>画面で選択できる解像度の候補。重複を含む。</returns>
        public IEnumerable<(int Width, int Height)> GetCandidates()
        {
            foreach (var width in new[] { 1280, 1600, 1920, 2560, 3840 })
            {
                yield return (width, width * 9 / 16);
            }
            foreach (var size in Screen.resolutions)
            {
                yield return (size.width, size.height);
            }
        }

        public int Width => display.Width > 0 ? display.Width : Screen.width;
        public int Height => display.Height > 0 ? display.Height : Screen.height;
        public bool Fullscreen => display.Width > 0 ? display.Fullscreen : Screen.fullScreen;

        /// <summary>初期設定に戻すため起動時の音量と画面、操作設定を控える。</summary>
        public SettingsService(SettingsStore saveService, ISoundService<AudioClip> soundService,
            IKeyBindingService inputHub, IGameLogger logger)
        {
            save = saveService;
            sound = soundService;
            input = inputHub;
            log = logger;
            defaults = Capture();
        }

        /// <summary>端末に反映中の設定を復元可能な値として取得する。</summary>
        /// <returns>音量、キー、画面設定のスナップショット。</returns>
        private SettingsData Capture() => new SettingsData(MusicVolume, EffectsVolume, input.ExportBindings(),
            Width, Height, Fullscreen);

        /// <summary>未保存と読み込み失敗を区別し、復旧できない記録を保護する。</summary>
        public void Load()
        {
            try
            {
                var stored = save.Load();
                if (stored.HasValue)
                {
                    ApplySnapshot(stored.Value, false);
                }
                IsReadOnly = false;
            }
            catch (Exception error) when (error is InvalidDataException || error is IOException ||
                error is ArgumentException || error is UnauthorizedAccessException || error is InvalidOperationException)
            {
                IsReadOnly = true;
                log.Write(GameLogLevel.Warning, "Settings", error.Message);
            }
        }

        /// <summary>キーを最初に検証して適用し、途中の失敗時は変更した項目を元に戻す。</summary>
        private void ApplySnapshot(SettingsData snapshot, bool deleteSaved)
        {
            if (!(snapshot.Music >= 0 && snapshot.Music <= 1 && snapshot.Effects >= 0 && snapshot.Effects <= 1) ||
                snapshot.Width < 0 || snapshot.Height < 0 || (snapshot.Width == 0) != (snapshot.Height == 0))
            {
                throw new InvalidDataException("Invalid audio or display settings.");
            }

            var previous = Capture();
            bool resize = snapshot.Width > 0 && (snapshot.Width != Width ||
                snapshot.Height != Height || snapshot.Fullscreen != Fullscreen);
            SetBindings(snapshot.Bindings);
            try
            {
                SetVolume(snapshot.Music, snapshot.Effects);
                if (resize)
                {
                    SetResolution(snapshot.Width, snapshot.Height, snapshot.Fullscreen);
                }
                if (deleteSaved)
                {
                    save.Delete();
                }
            }
            catch
            {
                SetBindings(previous.Bindings);
                SetVolume(previous.Music, previous.Effects);
                if (resize)
                {
                    SetResolution(previous.Width, previous.Height, previous.Fullscreen);
                }
                throw;
            }
        }

        /// <summary>音楽と効果音の音量を有効範囲に丸めて反映する。</summary>
        public void SetVolume(float music, float effects)
        {
            if (float.IsNaN(music) || float.IsNaN(effects))
            {
                throw new ArgumentException("Invalid volume.");
            }
            sound.MusicVolume = Mathf.Clamp01(music);
            sound.EffectsVolume = Mathf.Clamp01(effects);
        }

        /// <summary>解像度と表示モードを記録し、プレイヤーで画面に適用する。</summary>
        public void SetResolution(int width, int height, bool fullscreen)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException("Invalid resolution.");
            }
            display = (width, height, fullscreen);
            if (!Application.isEditor)
            {
                Screen.SetResolution(width, height, fullscreen);
            }
        }

        /// <summary>個別の割り当てに新しい入力パスを適用する。</summary>
        public void SetBinding(Guid bindingId, string controlPath) => input.SetBinding(bindingId, controlPath);

        /// <summary>一括変更に失敗した場合は直前の割り当てに戻す。</summary>
        public void SetBindings(string overridesJson)
        {
            string previous = input.ExportBindings();
            try
            {
                input.RestoreBindings(overridesJson);
            }
            catch
            {
                input.RestoreBindings(previous);
                throw;
            }
        }

        /// <summary>現在の音量と操作設定を表示設定と一緒に永続化する。</summary>
        public void Save()
        {
            if (IsReadOnly)
            {
                throw new InvalidOperationException("Settings could not be loaded. Reset before saving.");
            }
            save.Save(Capture());
        }

        /// <summary>初期設定の適用と設定スロットの削除が成功したときだけ保存禁止を解除する。</summary>
        public void Reset()
        {
            ApplySnapshot(defaults, true);
            IsReadOnly = false;
        }
    }
}
