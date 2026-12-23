using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.View;

namespace Game.Presenter
{
    /// <summary>設定画面の操作と編集セッションの処理を仲介する。</summary>
    public sealed class SettingsPresenter : ISettingsActions
    {
        private readonly SettingsPanel view;
        private readonly IUIService ui;
        private readonly CancellationToken lifetime;
        private readonly ISettingsService settings;
        private readonly SettingsEditSession session;
        private readonly IKeyBindingService input;
        private readonly IGameLogger log;
        private bool capturing;

        private bool CanEdit => session.IsEditing && !capturing && !settings.IsReadOnly;

        /// <summary>画面の表示期間を越えて保持される設定と入力、音量の参照を受け取る。</summary>
        public SettingsPresenter(SettingsPanel settingsPanel, IUIService uiService, ISettingsService settingsService,
            IKeyBindingService inputHub, IGameLogger logger, CancellationToken sceneLifetime)
        {
            view = settingsPanel;
            ui = uiService;
            settings = settingsService;
            session = new SettingsEditSession(settingsService, inputHub);
            input = inputHub;
            log = logger;
            lifetime = sceneLifetime;
            settingsPanel.Initialize(this);
        }

        /// <summary>取り消し用の値を控えて現在の設定を表示する。</summary>
        public void Open()
        {
            if (session.IsEditing || capturing || ui.HasModal || lifetime.IsCancellationRequested)
            {
                return;
            }
            var initial = session.Begin();
            int music = (int)Math.Round(initial.Music * 100);
            int effects = (int)Math.Round(initial.Effects * 100);
            view.Prepare(music, effects);
            ShowVolume(music, effects);
            ShowDisplay();
            view.ShowBindings(BindingName);
            view.SetReadOnly(settings.IsReadOnly);
            view.ShowStatus(settings.IsReadOnly ? "Load failed. RESET ALL to unlock." : "Select a key to change it.");
            ui.ShowPopup(view.Panel, view.gameObject);
            view.FocusDefault();
        }

        /// <summary>画面の表示モードを変更し、適用前の選択を表示する。</summary>
        public void ToggleMode()
        {
            session.ToggleMode();
            ShowDisplay();
        }

        /// <summary>候補を移動して選択中の解像度を表示する。</summary>
        public void Step(int direction)
        {
            session.Step(direction);
            ShowDisplay();
        }

        /// <summary>選択中の画面設定を表示用の文字列に変換する。</summary>
        private void ShowDisplay()
        {
            var size = session.Size;
            view.ShowDisplay($"{size.Width} x {size.Height}", session.Fullscreen ? "FULLSCREEN" : "WINDOWED");
        }

        /// <summary>百分率を設定値に変換して試聴と数値表示を同期する。</summary>
        public void PreviewVolume(float musicPercent, float effectsPercent)
        {
            session.PreviewVolume(musicPercent / 100f, effectsPercent / 100f);
            ShowVolume(musicPercent, effectsPercent);
        }

        /// <summary>音量の表示形式を百分率に統一する。</summary>
        private void ShowVolume(float music, float effects) => view.ShowVolume($"{music:0}%", $"{effects:0}%");

        /// <summary>割り当ての表示を大文字に統一する。</summary>
        /// <returns>上書き設定を含む現在のキー名。</returns>
        private string BindingName(Guid id) => input.BindingName(id).ToUpperInvariant();

        /// <summary>画面上のキーだけを既定値に戻し、変更をプレビューする。</summary>
        public void ResetKeys()
        {
            foreach (var id in view.BindingIds())
            {
                input.ResetBinding(id);
            }
            view.ShowBindings(BindingName);
            view.ShowStatus("Default keys restored. Apply to save.");
        }

        /// <summary>編集中に限り新しいキーの入力待機を開始する。</summary>
        public void Capture(Guid id)
        {
            if (CanEdit)
            {
                CaptureAsync(id).Forget(error =>
                {
                    if (!(error is OperationCanceledException && lifetime.IsCancellationRequested))
                    {
                        log.Write(GameLogLevel.Error, "Settings", error.ToString());
                    }
                });
            }
        }

        /// <summary>キー変更が競合したら直前の設定を復元し、操作を元の行に戻す。</summary>
        /// <returns>キー変更または取り消しが完了するまでの処理。</returns>
        private async UniTask CaptureAsync(Guid id)
        {
            string before = input.ExportBindings();
            capturing = true;
            view.SetCapture(id, true);
            view.ShowStatus("Press a key. Esc cancels.");
            try
            {
                bool changed = await input.RebindAsync(id, lifetime);
                if (!session.IsEditing || lifetime.IsCancellationRequested)
                {
                    return;
                }
                if (changed && !session.AcceptBinding(id, before))
                {
                    view.ShowStatus("Key already in use. Choose another.");
                    return;
                }
                view.ShowStatus(changed ? "Key changed. Apply to save." : "Binding cancelled.");
            }
            finally
            {
                capturing = false;
                if (session.IsEditing && !lifetime.IsCancellationRequested)
                {
                    view.ShowBindings(BindingName);
                    view.SetCapture(id, false);
                }
            }
        }

        /// <summary>キーだけのリセットと区別して、設定全体の削除を確認する。</summary>
        public void RequestReset()
        {
            if (session.IsEditing && !capturing)
            {
                view.ConfirmReset(ui, CompleteReset);
            }
        }

        /// <summary>承認後に限り設定を初期化し、失敗したら現在の画面を維持する。</summary>
        private void CompleteReset(bool accepted)
        {
            if (!accepted || !session.IsEditing || lifetime.IsCancellationRequested)
            {
                return;
            }
            try
            {
                session.Reset();
            }
            catch (Exception error) when (error is System.IO.IOException || error is System.IO.InvalidDataException ||
                error is UnauthorizedAccessException || error is InvalidOperationException || error is ArgumentException)
            {
                view.ShowStatus("Reset failed. Check file access.");
                log.Write(GameLogLevel.Error, "Settings", error.ToString());
                return;
            }
            ui.CloseTop();
        }

        /// <summary>未確定のまま閉じて非表示時の取り消し処理に委ねる。</summary>
        public void Close() => ui.CloseTop();

        /// <summary>表示設定と変更内容を保存し、失敗時は表示設定を戻して再試行を可能にする。</summary>
        public void Apply()
        {
            if (!CanEdit)
            {
                return;
            }
            try
            {
                session.Apply();
            }
            catch (Exception error) when (error is System.IO.IOException || error is System.IO.InvalidDataException ||
                error is UnauthorizedAccessException || error is InvalidOperationException || error is ArgumentException)
            {
                view.ShowStatus("Save failed. Please try again.");
                log.Write(GameLogLevel.Error, "Settings", error.ToString());
                return;
            }
            ui.CloseTop();
        }

        /// <summary>未確定の編集だけを取り消し、キー待機とプレビューを終了する。</summary>
        public void Cancel()
        {
            if (!session.IsEditing)
            {
                return;
            }
            if (capturing)
            {
                input.CancelRebind();
            }
            session.Cancel();
        }
    }
}
