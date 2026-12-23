using Game.Core;
using Game.View;

namespace Game.Presenter
{
    /// <summary>ラウンドの一時停止、操作案内、終了時の記録を仲介する。</summary>
    public sealed class MainGamePresenter : ScenePresenter
    {
        private readonly IMainGameView view;
        private readonly IGameInput gameplay;
        private readonly RoundTimer timer;
        private readonly IRoundStore save;

        /// <summary>シーンの寿命で更新される計測対象と記録先を受け取る。</summary>
        public MainGamePresenter(ISceneView sceneView,
            IMainGameView mainGameView,
            ISceneLoader scenes,
            IUIInput input,
            IPauseService pause,
            IUIService ui,
            IGameInput gameInput,
            RoundTimer roundTimer,
            IRoundStore saveService)
            : base(sceneView, scenes, input, pause, ui)
        {
            view = mainGameView ?? throw new System.ArgumentNullException(nameof(mainGameView));
            gameplay = gameInput;
            timer = roundTimer;
            save = saveService;
        }

        /// <summary>再表示時に一時停止の状態を同期し、以降の変化を監視する。</summary>
        protected override void OnBind()
        {
            Pause.PauseChanged += ShowPause;
            ShowPause(Pause.IsPaused);
        }

        /// <summary>画面を離れたときに状態の監視とプレイヤー操作を止める。</summary>
        protected override void OnUnbind()
        {
            Pause.PauseChanged -= ShowPause;
            gameplay.SetGameplay(false);
        }

        /// <summary>現在の停止状態に合わせてゲーム操作と案内文を切り替える。</summary>
        private void ShowPause(bool paused)
        {
            gameplay.SetGameplay(!paused);
            view.ShowHint(paused
                ? "PAUSED    /    ESC TO RESUME"
                : $"AIM FOR {TimingRule.TargetSeconds} s    /    ESC TO PAUSE");
        }

        /// <summary>取り消し操作で一時停止と再開を切り替える。</summary>
        protected override void OnCancel() => Pause.SetPaused(!Pause.IsPaused);

        /// <summary>終了時の記録を確定し、結果画面への遷移が受理された場合だけ保存する。</summary>
        protected override void OnAdvance()
        {
            var result = new ResultData(timer.Seconds);
            Scenes.TryLoad(SceneContext.Result(result), () => save.SaveRound(result));
        }
    }
}
