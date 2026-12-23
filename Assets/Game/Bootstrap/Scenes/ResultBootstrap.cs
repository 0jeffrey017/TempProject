using Game.Core;
using Game.Infrastructure;
using Game.Presenter;
using Game.View;
using UnityEngine;

namespace Game.Bootstrap
{
    /// <summary>結果画面の表示先と記録の取得に必要な依存を組み立てる。</summary>
    public sealed class ResultBootstrap : SceneBootstrap
    {
        [SerializeField] private ResultView view;

        /// <summary>結果画面の遷移引数と保存サービスを渡す。</summary>
        /// <returns>この結果画面を担当する Presenter。</returns>
        protected override ScenePresenter CreatePresenter(AppContext context, SceneContext arrival)
        {
            return new ResultPresenter(sceneView: view, resultView: view,
                context.Scenes, context.Input, context.Pause, Scope.UI,
                arrival, context.Rounds, context.Log);
        }
    }
}
