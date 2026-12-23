using System;
using System.IO;
using Game.Core;
using Game.View;

namespace Game.Presenter
{
    /// <summary>結果の取得元を選択し、記録の表示とタイトルへの復帰を仲介する。</summary>
    public sealed class ResultPresenter : ScenePresenter
    {
        private readonly IResultView view;
        private readonly SceneContext arrival;
        private readonly IRoundStore save;
        private readonly IGameLogger log;

        /// <summary>直前のラウンドの結果と直接再生時に使用する保存先を受け取る。</summary>
        public ResultPresenter(ISceneView sceneView, IResultView resultView,
            ISceneLoader scenes, IUIInput input, IPauseService pause,
            IUIService ui, SceneContext sceneContext, IRoundStore saveService, IGameLogger logger)
            : base(sceneView, scenes, input, pause, ui)
        {
            view = resultView ?? throw new ArgumentNullException(nameof(resultView));
            arrival = sceneContext;
            save = saveService;
            log = logger;
        }

        /// <summary>遷移引数を優先し、記録がなければ未記録の案内を表示する。</summary>
        protected override void OnInitialize()
        {
            float? seconds = arrival is SceneContext<ResultData> result ? result.Data.Seconds : ReadRecord();
            if (!seconds.HasValue)
            {
                view.ShowResult("NO RECORD");
                return;
            }

            decimal time = TimingRule.DisplaySeconds(seconds.Value);
            string verdict;
            if (TimingRule.IsClear(time))
            {
                verdict = "CLEAR";
            }
            else
            {
                verdict = time < TimingRule.TargetSeconds ? "EARLY" : "LATE";
            }
            view.ShowResult($"{verdict}    {time:0.00} s");
        }

        /// <summary>結果画面の直接再生用に直近の記録を復元する。</summary>
        /// <returns>保存した秒数。記録が存在しない場合や読み込めない場合は null。</returns>
        private float? ReadRecord()
        {
            try
            {
                return save.LoadRound()?.Seconds;
            }
            catch (Exception error) when (error is InvalidDataException || error is IOException ||
                                          error is UnauthorizedAccessException)
            {
                log.Write(GameLogLevel.Warning, "Result", error.Message);
                return null;
            }
        }

        /// <summary>結果を閉じてタイトル画面への遷移を依頼する。</summary>
        protected override void OnAdvance() => Scenes.TryLoad(SceneId.Title);
    }
}
