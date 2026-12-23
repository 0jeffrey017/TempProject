using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>シーンの基本画面と決定ボタンを管理し、表示状態と操作を通知する。</summary>
    [DisallowMultipleComponent]
    public abstract class SceneView : MonoBehaviour, ISceneView
    {
        [Header("Screen")]
        [SerializeField] private CanvasGroup screen;
        [SerializeField] private Button next;

        public CanvasGroup Screen => screen;
        public bool IsVisible => this && isActiveAndEnabled && screen && screen.gameObject.activeInHierarchy;
        public bool CanAdvance => isActiveAndEnabled && next.isActiveAndEnabled && next.IsInteractable();
        public bool HasSelection => EventSystem.current && EventSystem.current.currentSelectedGameObject;
        public event Action AdvanceRequested;
        public event Action VisibilityChanged;

        /// <summary>画面を表示し、標準の決定先にフォーカスを移す。</summary>
        public void Show(IUIService uiService)
        {
            ValidateReferences();
            uiService.ShowScreen(screen, gameObject);
            FocusDefault();
        }

        /// <summary>画面の初回表示に必要な Inspector 参照を確認する。</summary>
        public virtual void ValidateReferences()
        {
            if (!screen || !next)
            {
                throw new MissingReferenceException($"{name}: assign Screen and Next.");
            }
        }

        /// <summary>キーボードやパッドで操作する最初のボタンを選択する。</summary>
        public void FocusDefault() => next.Select();

        /// <summary>有効な間だけ決定操作を転送し、再表示を通知する。</summary>
        protected virtual void OnEnable()
        {
            if (next)
            {
                next.onClick.AddListener(RequestAdvance);
            }
            VisibilityChanged?.Invoke();
        }

        /// <summary>非表示の画面が操作を受け付けないように購読を外す。</summary>
        protected virtual void OnDisable()
        {
            if (next)
            {
                next.onClick.RemoveListener(RequestAdvance);
            }
            VisibilityChanged?.Invoke();
        }

        /// <summary>決定操作を画面の制御側に通知する。</summary>
        private void RequestAdvance() => AdvanceRequested?.Invoke();
    }
}
