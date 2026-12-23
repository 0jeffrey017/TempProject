using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Events;

namespace Game.View
{
    /// <summary>設定のプレビューと確定、取り消しを画面操作に結び付ける。</summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "Game.Main", "Game.Main", "SettingsPanel")]
    public sealed class SettingsPanel : MonoBehaviour
    {
        /// <summary>入力の識別子と変更ボタン、キー表示を一行分まとめる。</summary>
        [Serializable]
        private sealed class BindingRow
        {
            [SerializeField] private string bindingId;
            [SerializeField] private Button button;
            [SerializeField] private TMP_Text key;
            public Guid Id { get; private set; }
            public Button Button => button;
            public TMP_Text Key => key;
            public UnityAction Capture { get; private set; }

            /// <summary>行の設定を検証し、購読解除に再利用する操作を保持する。</summary>
            public void Initialize(SettingsPanel owner)
            {
                if (!button || !key || !Guid.TryParse(bindingId, out var id) || id == Guid.Empty)
                {
                    throw new MissingReferenceException("Invalid binding row.");
                }
                Id = id;
                Capture = () => owner.actions.Capture(Id);
            }
        }

        [SerializeField] private CanvasGroup panel;

        [Header("Volume")]
        [SerializeField] private Slider music;
        [SerializeField] private Slider effects;
        [SerializeField] private TMP_Text musicValue;
        [SerializeField] private TMP_Text effectsValue;
        [Header("Display")]
        [SerializeField] private Button previous;
        [SerializeField] private Button next;
        [SerializeField] private TMP_Text resolution;
        [SerializeField] private Button mode;
        [SerializeField] private TMP_Text modeValue;
        [Header("Keyboard")]
        [SerializeField] private BindingRow[] rows;
        [SerializeField] private Button resetKeys;
        [Header("Reset all")]
        [SerializeField] private Button resetAll;
        [SerializeField] private CanvasGroup confirmation;
        [SerializeField] private Button confirmReset;
        [SerializeField] private Button keepSettings;
        [Header("Actions")]
        [SerializeField] private Button cancel;
        [SerializeField] private Button apply;
        [SerializeField] private TMP_Text status;

        private ISettingsActions actions;
        public CanvasGroup Panel => panel;

        /// <summary>設定の操作先を受け取り、表示に必要な参照を検証する。</summary>
        public void Initialize(ISettingsActions settingActions)
        {
            if (this.actions != null)
            {
                throw new InvalidOperationException("Settings panel is already initialized.");
            }
            if (!panel || !music || !effects || !musicValue || !effectsValue || !previous ||
                !next || !resolution || !mode || !modeValue || !resetKeys || !cancel || !apply ||
                !resetAll || !confirmation || !confirmReset || !keepSettings || !status || rows == null)
            {
                throw new MissingReferenceException("Assign the settings controls.");
            }
            foreach (var row in rows)
            {
                row.Initialize(this);
            }
            this.actions = settingActions ?? throw new ArgumentNullException(nameof(settingActions));
            if (isActiveAndEnabled)
            {
                BindControls();
            }
        }

        /// <summary>表示中だけ設定操作とキー変更の通知を購読する。</summary>
        private void OnEnable()
        {
            if (actions == null)
            {
                return;
            }
            BindControls();
        }

        /// <summary>初期化と表示の両方が完了した時点で操作を接続する。</summary>
        private void BindControls()
        {
            music.onValueChanged.AddListener(PreviewVolume);
            effects.onValueChanged.AddListener(PreviewVolume);
            previous.onClick.AddListener(PreviousSize);
            next.onClick.AddListener(NextSize);
            mode.onClick.AddListener(actions.ToggleMode);
            foreach (var row in rows)
            {
                row.Button.onClick.AddListener(row.Capture);
            }
            resetKeys.onClick.AddListener(actions.ResetKeys);
            resetAll.onClick.AddListener(actions.RequestReset);
            cancel.onClick.AddListener(actions.Close);
            apply.onClick.AddListener(actions.Apply);
        }

        /// <summary>解像度の選択を一つ前に移す操作を通知する。</summary>
        private void PreviousSize() => actions.Step(-1);

        /// <summary>解像度の選択を一つ後に移す操作を通知する。</summary>
        private void NextSize() => actions.Step(1);

        /// <summary>スライダーの現在値を百分率で伝える。</summary>
        private void PreviewVolume(float _) => actions.PreviewVolume(music.value, effects.value);

        /// <summary>音量の初期表示を通知なしで反映し、操作を受け付ける。</summary>
        public void Prepare(float musicPercent, float effectsPercent)
        {
            music.SetValueWithoutNotify(musicPercent);
            effects.SetValueWithoutNotify(effectsPercent);
            panel.interactable = true;
        }

        /// <summary>変更内容を破棄する確認画面を開き、取り消しを既定の選択にする。</summary>
        public void ConfirmReset(IUIService uiService, Action<bool> completed)
        {
            uiService.ShowDialog(confirmation, confirmReset, keepSettings, completed);
            keepSettings.Select();
        }

        /// <summary>保存できない設定の上書きを防止する。</summary>
        public void SetReadOnly(bool readOnly)
        {
            apply.interactable = !readOnly;
            previous.interactable = !readOnly;
            next.interactable = !readOnly;
            mode.interactable = !readOnly;
            music.interactable = !readOnly;
            effects.interactable = !readOnly;
            resetKeys.interactable = !readOnly;
            foreach (var row in rows)
            {
                row.Button.interactable = !readOnly;
            }
        }

        /// <summary>画面を開いた直後の選択を音楽のスライダーに合わせる。</summary>
        public void FocusDefault() => (music.interactable ? (Selectable)music : cancel).Select();

        /// <summary>音量の表示だけを更新する。</summary>
        public void ShowVolume(string musicText, string effectsText)
        {
            musicValue.text = musicText;
            effectsValue.text = effectsText;
        }

        /// <summary>選択中の画面サイズと表示モードを描画する。</summary>
        public void ShowDisplay(string size, string displayMode)
        {
            resolution.text = size;
            modeValue.text = displayMode;
        }

        /// <summary>操作結果や次の手順を表示する。</summary>
        public void ShowStatus(string message) => status.text = message;

        /// <summary>画面に割り当てられたキーの識別子を表示順に返す。</summary>
        /// <returns>この画面で編集可能な行の識別子。</returns>
        public IEnumerable<Guid> BindingIds()
        {
            foreach (var row in rows)
            {
                yield return row.Id;
            }
        }

        /// <summary>各行のキー名を最新の表示に置き換える。</summary>
        public void ShowBindings(Func<Guid, string> getBindingName)
        {
            foreach (var row in rows)
            {
                row.Key.text = getBindingName(row.Id);
            }
        }

        /// <summary>キー待機中は操作を止め、終了時は元の行に選択を戻す。</summary>
        public void SetCapture(Guid id, bool active)
        {
            panel.interactable = !active;
            foreach (var row in rows)
            {
                if (row.Id != id)
                {
                    continue;
                }
                if (active)
                {
                    row.Key.text = "...";
                }
                else if (EventSystem.current)
                {
                    EventSystem.current.SetSelectedGameObject(row.Button.gameObject);
                }
                return;
            }
        }

        /// <summary>表示中の購読を解除し、未確定の音量とキー変更を取り消す。</summary>
        private void OnDisable()
        {
            if (actions == null)
            {
                return;
            }
            music.onValueChanged.RemoveListener(PreviewVolume);
            effects.onValueChanged.RemoveListener(PreviewVolume);
            previous.onClick.RemoveListener(PreviousSize);
            next.onClick.RemoveListener(NextSize);
            mode.onClick.RemoveListener(actions.ToggleMode);
            foreach (var row in rows)
            {
                row.Button.onClick.RemoveListener(row.Capture);
            }
            resetKeys.onClick.RemoveListener(actions.ResetKeys);
            resetAll.onClick.RemoveListener(actions.RequestReset);
            cancel.onClick.RemoveListener(actions.Close);
            apply.onClick.RemoveListener(actions.Apply);
            actions.Cancel();
        }
    }
}
