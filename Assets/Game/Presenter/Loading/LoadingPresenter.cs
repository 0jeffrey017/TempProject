using System;
using Game.View;
using Game.Core;

namespace Game.Presenter
{
    /// <summary>短いロードでのちらつきを防ぎ、進捗が変化したときだけ表示を更新する。</summary>
    public sealed class LoadingPresenter : ILoadingService, IDisposable
    {
        private readonly LoadingView view;
        private readonly float delay;
        private readonly Func<float> getTime;
        private float started;
        private int percent;
        public bool IsLoading { get; private set; }
        public float Progress { get; private set; }

        /// <summary>表示先の所有権と表示開始までの待機秒数を受け取る。</summary>
        public LoadingPresenter(LoadingView loadingView, float displayDelay, Func<float> timeSource)
        {
            view = loadingView;
            delay = displayDelay;
            getTime = timeSource;
        }

        /// <summary>経過時間と進捗を初期化して表示の待機を始める。</summary>
        public void Begin()
        {
            IsLoading = true;
            Progress = 0;
            percent = -1;
            started = getTime();
            Report(0);
        }

        /// <summary>進捗の後退を防ぎ、表示開始後にバーと割合を更新する。</summary>
        public void Report(float progress)
        {
            if (!IsLoading)
            {
                return;
            }
            Progress = Math.Clamp(progress, Progress, 1f);
            float elapsed = getTime() - started;
            if (elapsed < delay || (Progress >= 1f && percent < 0))
            {
                return;
            }
            view.Show(elapsed);
            int next = (int)Math.Floor(Progress * 100);
            if (percent == next)
            {
                return;
            }
            percent = next;
            view.ShowProgress(Progress, "LOADING    {0}%", percent);
        }

        /// <summary>進捗の受付を終了し、待機表示を隠す。</summary>
        public void End()
        {
            IsLoading = false;
            view.Hide();
        }

        /// <summary>読み込み表示を閉じて生成した描画要素を破棄する。</summary>
        public void Dispose()
        {
            End();
            view.Dispose();
        }
    }
}
