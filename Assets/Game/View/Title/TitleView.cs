using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>タイトル画面の開始ボタンと設定ボタンの操作を通知する。</summary>
    public sealed class TitleView : SceneView, ITitleView
    {
        [SerializeField] private Button settingsButton;

        public event Action SettingsRequested;

        /// <summary>基本画面に加えて設定ボタンの参照を確認する。</summary>
        public override void ValidateReferences()
        {
            base.ValidateReferences();
            if (!settingsButton)
            {
                throw new MissingReferenceException("Assign the settings button.");
            }
        }

        /// <summary>表示中の設定ボタンを通知先に接続する。</summary>
        protected override void OnEnable()
        {
            base.OnEnable();
            if (settingsButton)
            {
                settingsButton.onClick.AddListener(RequestSettings);
            }
        }

        /// <summary>設定ボタンを切り離してから画面の非表示を通知する。</summary>
        protected override void OnDisable()
        {
            if (settingsButton)
            {
                settingsButton.onClick.RemoveListener(RequestSettings);
            }
            base.OnDisable();
        }

        /// <summary>設定ボタンの操作を通知する。</summary>
        private void RequestSettings() => SettingsRequested?.Invoke();
    }
}
