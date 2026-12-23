using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>画面とモーダルの表示順や入力先を管理する窓口。</summary>
    public interface IUIService
    {
        bool HasModal { get; }

        /// <summary>既存のモーダルを閉じて基本画面を切り替える。</summary>
        void ShowScreen(CanvasGroup view, GameObject viewRoot = null);

        /// <summary>背面への入力を止めてパネルを最前面に表示する。</summary>
        void ShowPopup(CanvasGroup view, GameObject viewRoot = null);

        /// <summary>決定と取り消しを終了結果に変換するダイアログを表示する。</summary>
        void ShowDialog(CanvasGroup view, Button accept, Button cancel, Action<bool> completed);

        /// <summary>最前面のモーダルだけを取り消しとして閉じる。</summary>
        /// <returns>閉じたモーダルがあれば true。</returns>
        bool CloseTop();
    }

    // 同じ Canvas の兄弟パネルを管理する。ポップアップの背景もレイキャスト対象にする。
    /// <summary>最前面だけが操作を受け取り、閉じると直前の選択に戻るよう制御する。</summary>
    public sealed class UIService : IUIService, IDisposable
    {
        private readonly Stack<Panel> panels = new();
        private CanvasGroup screen;
        private GameObject screenRoot;
        public bool HasModal => panels.Count > 0;

        /// <summary>モーダルごとの選択状態と終了処理を保持する。</summary>
        private sealed class Panel
        {
            public CanvasGroup View { get; }
            public GameObject Root { get; }
            public Action Cleanup { get; }
            public Action<bool> Completed { get; }
            public GameObject Selection { get; }
            public bool IgnoreParentGroups { get; }

            /// <summary>表示前の選択と入力設定を復元用に保持する。</summary>
            public Panel(CanvasGroup view, Action cleanup, Action<bool> completed, GameObject viewRoot = null)
            {
                View = view;
                Root = viewRoot;
                IgnoreParentGroups = view && view.ignoreParentGroups;
                Cleanup = cleanup;
                Completed = completed;
                Selection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            }
        }

        private CanvasGroup Top => HasModal ? panels.Peek().View : screen;

        /// <summary>表示時は UI を先に有効化し、非表示時は View の購読と編集中の操作を先に解除する。</summary>
        private static void SetVisible(CanvasGroup target, GameObject viewRoot, bool visible)
        {
            if (!visible && viewRoot)
            {
                viewRoot.SetActive(false);
            }
            if (target)
            {
                target.gameObject.SetActive(visible);
            }
            if (visible && viewRoot)
            {
                viewRoot.SetActive(true);
            }
        }

        /// <summary>画面への操作とレイキャストの受付を同時に切り替える。</summary>
        private static void SetInput(CanvasGroup view, bool inputEnabled)
        {
            if (!view)
            {
                return;
            }
            view.interactable = inputEnabled;
            view.blocksRaycasts = inputEnabled;
        }

        /// <summary>既存のモーダルを閉じて基本画面を切り替える。</summary>
        public void ShowScreen(CanvasGroup view, GameObject viewRoot = null)
        {
            if (!view)
            {
                throw new ArgumentNullException(nameof(view));
            }
            CloseAll();
            screen = view;
            screenRoot = viewRoot;
            SetVisible(view, screenRoot, true);
            SetInput(view, true);
        }

        /// <summary>背面への入力を止めてパネルを最前面に表示する。</summary>
        public void ShowPopup(CanvasGroup view, GameObject viewRoot = null) => Push(new Panel(view, null, null, viewRoot));

        /// <summary>二重表示を防いでから新しいモーダルに操作を移す。</summary>
        private void Push(Panel panel)
        {
            if (!panel.View)
            {
                throw new ArgumentNullException(nameof(panel.View));
            }
            if (screen == panel.View)
            {
                throw new InvalidOperationException("Screen already displayed.");
            }
            foreach (var other in panels)
            {
                if (other.View == panel.View)
                {
                    throw new InvalidOperationException("Popup already displayed.");
                }
            }

            SetInput(Top, false);
            panels.Push(panel);
            panel.View.ignoreParentGroups = true;
            panel.View.transform.SetAsLastSibling();
            SetVisible(panel.View, panel.Root, true);
            SetInput(panel.View, true);
            if (EventSystem.current)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        /// <summary>決定と取り消しを終了結果に変換するダイアログを表示する。</summary>
        public void ShowDialog(CanvasGroup view, Button accept, Button cancel, Action<bool> completed)
        {
            if (!accept || !cancel || accept == cancel)
            {
                throw new ArgumentException("Two buttons required.");
            }
            void Confirm() { if (Top == view) { Pop(true, true); } }
            void Reject() { if (Top == view) { Pop(false, true); } }
            void Unbind()
            {
                if (accept)
                {
                    accept.onClick.RemoveListener(Confirm);
                }
                if (cancel)
                {
                    cancel.onClick.RemoveListener(Reject);
                }
            }
            Push(new Panel(view, Unbind, completed));
            accept.onClick.AddListener(Confirm);
            cancel.onClick.AddListener(Reject);
            if (EventSystem.current)
            {
                EventSystem.current.SetSelectedGameObject(accept.gameObject);
            }
        }

        /// <summary>最前面のモーダルだけを取り消しとして閉じる。</summary>
        /// <returns>閉じたモーダルがあれば true。</returns>
        public bool CloseTop() => Pop(false, true);

        /// <summary>最前面の購読を解除し、背面の入力と選択を復元する。</summary>
        /// <returns>対象を取り出せた場合は true。</returns>
        private bool Pop(bool accepted, bool notify)
        {
            if (!HasModal)
            {
                return false;
            }
            var panel = panels.Pop();
            panel.Cleanup?.Invoke();
            SetVisible(panel.View, panel.Root, false);
            if (panel.View)
            {
                panel.View.ignoreParentGroups = panel.IgnoreParentGroups;
            }
            SetInput(Top, true);
            if (EventSystem.current && panel.Selection)
            {
                EventSystem.current.SetSelectedGameObject(panel.Selection);
            }
            if (notify)
            {
                panel.Completed?.Invoke(accepted);
            }
            return true;
        }

        /// <summary>結果通知を行わずにすべての画面を閉じる。</summary>
        private void CloseAll()
        {
            while (HasModal)
            {
                Pop(false, false);
            }
            SetVisible(screen, screenRoot, false);
            screenRoot = null;
            screen = null;
        }

        /// <summary>モーダルの購読を解除して基本画面を閉じる。</summary>
        public void Dispose() => CloseAll();
    }
}
