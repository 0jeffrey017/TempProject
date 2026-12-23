using Game.Core;
using Game.Infrastructure;
using Game.Presenter;
using Game.View;
using UnityEngine;

namespace Game.Bootstrap
{
    /// <summary>ラウンドごとの計測対象とゲーム画面の依存を組み立てる。</summary>
    public sealed class MainGameBootstrap : SceneBootstrap
    {
        [SerializeField] private MainGameView view;

        /// <summary>タイマーを一度だけ登録し、ゲーム画面と共有サービスを渡す。</summary>
        /// <returns>今回のラウンドを担当する Presenter。</returns>
        protected override ScenePresenter CreatePresenter(AppContext context, SceneContext arrival)
        {
            var timer = new RoundTimer();
            Scope.RegisterTick(timer);
            return new MainGamePresenter(sceneView: view, mainGameView: view,
                context.Scenes, context.Input, context.Pause, Scope.UI,
                context.Input, timer, context.Rounds);
        }
    }
}
