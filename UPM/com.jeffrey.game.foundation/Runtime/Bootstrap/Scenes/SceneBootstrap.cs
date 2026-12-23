using Game.Core;
using Game.Infrastructure;
using Game.Presenter;
using UnityEngine;
using UnityEngine.InputSystem.UI;

namespace Game.Bootstrap
{
    /// <summary>シーンの依存を組み立て、生成物と購読の寿命を管理する。</summary>
    [DisallowMultipleComponent]
    public abstract class SceneBootstrap : MonoBehaviour, ISceneBootstrap
    {
        [SerializeField] private InputSystemUIInputModule uiInputModule;
        private ScenePresenter presenter;
        protected SceneScope Scope { get; private set; }

        /// <summary>シーンの所有範囲を作成し、組み立てた Presenter を一度だけ初期化する。</summary>
        public void Initialize(AppContext context, SceneContext arrival)
        {
            if (Scope != null)
            {
                throw new System.InvalidOperationException("Scene is already initialized.");
            }
            Scope = new SceneScope(context.Ticks);
            try
            {
                context.Input.SetGameplay(false);
                context.Input.BindUI(uiInputModule);
                presenter = Scope.Own(CreatePresenter(context, arrival));
                presenter.Initialize(isActiveAndEnabled);
            }
            catch
            {
                presenter = null;
                Scope.Dispose();
                throw;
            }
        }

        /// <summary>画面と必要なサービスをシーン固有の Presenter に注入する。</summary>
        /// <returns>このシーンの寿命に紐付ける Presenter。</returns>
        protected abstract ScenePresenter CreatePresenter(AppContext context, SceneContext arrival);

        /// <summary>再有効化を初期化済みの Presenter に伝える。</summary>
        protected void OnEnable() => presenter?.SetEnabled(true);

        /// <summary>無効化を Presenter に伝えて購読を停止する。</summary>
        protected void OnDisable() => presenter?.SetEnabled(false);

        /// <summary>シーンが所有する Presenter と登録を終了する。</summary>
        protected void OnDestroy() => Scope?.Dispose();
    }
}
