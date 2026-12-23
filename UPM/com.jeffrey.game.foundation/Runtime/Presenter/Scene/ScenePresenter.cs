using System;
using Game.Core;
using Game.View;

namespace Game.Presenter
{
    /// <summary>画面の有効期間に合わせて入力を購読し、モーダルや遷移中の操作を制限する。</summary>
    public abstract class ScenePresenter : IDisposable
    {
        private readonly ISceneView sharedView;
        private IDisposable submit;
        private IDisposable cancel;
        private bool isPresenterEnabled;
        private bool bound;

        protected ISceneLoader Scenes { get; }
        protected IUIInput Input { get; }
        protected IPauseService Pause { get; }
        protected IUIService UI { get; }

        /// <summary>画面共通の入力判断に使うサービスを保持する。</summary>
        protected ScenePresenter(ISceneView sceneView, ISceneLoader scenes, IUIInput input,
            IPauseService pause, IUIService ui)
        {
            sharedView = sceneView ?? throw new ArgumentNullException(nameof(sceneView));
            Scenes = scenes;
            Input = input;
            Pause = pause;
            UI = ui;
        }

        /// <summary>初回表示の準備を済ませ、以降は画面の有効状態に合わせて操作を切り替える。</summary>
        public void Initialize(bool ownerEnabled)
        {
            sharedView.Show(UI);
            OnInitialize();
            sharedView.VisibilityChanged += RefreshBindings;
            SetEnabled(ownerEnabled);
        }

        /// <summary>シーンの起動元が無効な間は画面への入力も停止する。</summary>
        public void SetEnabled(bool value)
        {
            isPresenterEnabled = value;
            RefreshBindings();
        }

        /// <summary>初期化後に画面と起動元の両方が有効な期間だけ購読する。</summary>
        private void RefreshBindings()
        {
            bool active = isPresenterEnabled && sharedView.IsVisible;
            if (bound == active)
            {
                return;
            }
            bound = active;
            if (!active)
            {
                sharedView.AdvanceRequested -= Advance;
                submit?.Dispose();
                cancel?.Dispose();
                OnUnbind();
                return;
            }
            sharedView.AdvanceRequested += Advance;
            submit = Input.SubscribeSubmit(Submit);
            cancel = Input.SubscribeCancel(Cancel);
            OnBind();
        }

        /// <summary>選択中の UI が処理する決定操作を二重に受け付けないようにする。</summary>
        private void Submit()
        {
            if (!sharedView.HasSelection)
            {
                Advance();
            }
        }

        /// <summary>最前面のモーダルを優先して取り消し操作を振り分ける。</summary>
        private void Cancel()
        {
            if (!Scenes.IsLoading && !UI.CloseTop())
            {
                OnCancel();
            }
        }

        /// <summary>決定可能な状態に限り画面固有の処理へ進む。</summary>
        private void Advance()
        {
            if (sharedView.CanAdvance && !UI.HasModal && !Input.IsRebinding && !Pause.IsPaused && !Scenes.IsLoading)
            {
                OnAdvance();
            }
        }

        /// <summary>シーンの初回表示に必要な内容を確定する。</summary>
        protected virtual void OnInitialize() { }

        /// <summary>画面固有の購読を開始し、表示を同期する。</summary>
        protected virtual void OnBind() { }

        /// <summary>非表示になった画面の購読を解除する。</summary>
        protected virtual void OnUnbind() { }

        /// <summary>モーダルで処理されなかった取り消し操作に応答する。</summary>
        protected virtual void OnCancel() { }

        /// <summary>画面の決定操作に応じて次の処理を開始する。</summary>
        protected abstract void OnAdvance();

        /// <summary>画面が破棄される前に入力と再表示の監視を終了する。</summary>
        public void Dispose()
        {
            sharedView.VisibilityChanged -= RefreshBindings;
            SetEnabled(false);
        }
    }
}
