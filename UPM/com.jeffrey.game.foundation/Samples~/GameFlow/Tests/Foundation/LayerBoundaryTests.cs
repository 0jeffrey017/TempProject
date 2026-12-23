using System;
using Game.Core;
using Game.Infrastructure;
using Game.Presenter;
using Game.View;
using NUnit.Framework;

namespace Game.Test
{
    /// <summary>Unity のシーンを使わずに入力、表示、設定の責務を確認する。</summary>
    public sealed class LayerBoundaryTests
    {
        /// <summary>共通画面とは別に設定ボタンの操作を通知する。</summary>
        private sealed class TitleButtons : ITitleView
        {
            public event Action SettingsRequested;

            /// <summary>設定ボタンを押す。</summary>
            public void RequestSettings() => SettingsRequested?.Invoke();
        }

        /// <summary>共通画面とは別に結果の表示内容を記録する。</summary>
        private sealed class ResultDisplay : IResultView
        {
            public string Message { get; private set; }

            /// <summary>最後に受け取った結果を保持する。</summary>
            public void ShowResult(string text) => Message = text;
        }

        /// <summary>シーン操作から独立して案内表示を確認する。</summary>
        private sealed class HintDisplay : IMainGameView
        {
            public string Hint { get; private set; }

            /// <summary>直近の操作案内を保持する。</summary>
            public void ShowHint(string text) => Hint = text;
        }

        /// <summary>表示の有効化と決定操作をテストから通知する。</summary>
        private sealed class PlayScreen : ISceneView
        {
            public bool IsVisible { get; private set; } = true;
            public bool CanAdvance => true;
            public bool HasSelection => false;
            public event Action AdvanceRequested;
            public event Action VisibilityChanged;

            /// <summary>描画を行わず表示要求を受け取る。</summary>
            public void Show(IUIService uiService) { }

            /// <summary>有効状態の変化を通知する。</summary>
            public void SetVisible(bool visible)
            {
                IsVisible = visible;
                VisibilityChanged?.Invoke();
            }

            /// <summary>終了ボタンを押す。</summary>
            public void Finish() => AdvanceRequested?.Invoke();
        }

        /// <summary>テスト用のイベント購読を解除する。</summary>
        private sealed class Subscription : IDisposable
        {
            private readonly Action unsubscribe;

            /// <summary>購読を解除する処理を保持する。</summary>
            public Subscription(Action removeListener) => unsubscribe = removeListener;

            /// <summary>対象のハンドルだけを外す。</summary>
            public void Dispose() => unsubscribe();
        }

        /// <summary>ゲーム入力の切り替えと UI 購読の解放を記録する。</summary>
        private sealed class Controls : IGameInput, IUIInput
        {
            private event Action Submitted;
            private event Action Cancelled;
            public bool IsRebinding => false;
            public bool Gameplay { get; private set; }
            public bool HasListeners => Submitted != null || Cancelled != null;

            /// <summary>ゲーム操作の有効状態を記録する。</summary>
            public void SetGameplay(bool gameplayEnabled) => Gameplay = gameplayEnabled;

            /// <summary>決定操作を登録する。</summary>
            /// <returns>登録の解除ハンドル。</returns>
            public IDisposable SubscribeSubmit(Action onSubmit)
            {
                Submitted += onSubmit;
                return new Subscription(() => Submitted -= onSubmit);
            }

            /// <summary>取り消し操作を登録する。</summary>
            /// <returns>登録の解除ハンドル。</returns>
            public IDisposable SubscribeCancel(Action onCancel)
            {
                Cancelled += onCancel;
                return new Subscription(() => Cancelled -= onCancel);
            }

            /// <summary>取り消しを通知する。</summary>
            public void Cancel() => Cancelled?.Invoke();
        }

        /// <summary>遷移を受理したときに限り保存を実行する。</summary>
        private sealed class Destination : ISceneLoader, IRoundStore
        {
            public bool IsLoading { get; set; }
            public int Saves { get; private set; }
            private ResultData? saved;

            /// <summary>引数なしの遷移はこのテストでは使わない。</summary>
            /// <returns>常に未受理。</returns>
            public bool TryLoad(SceneId scene, Action beforeLoad = null) => false;

            /// <summary>結果への遷移要求を受理する。</summary>
            /// <returns>新しい要求を受け付けた場合は true。</returns>
            public bool TryLoad(SceneContext context, Action beforeLoad = null)
            {
                Assert.AreEqual(SceneId.Result, context.Destination);
                if (IsLoading)
                {
                    return false;
                }
                beforeLoad?.Invoke();
                return true;
            }

            /// <summary>保存された結果と呼び出し回数を記録する。</summary>
            public void SaveRound(ResultData result)
            {
                saved = result;
                Saves++;
            }

            /// <summary>保存された結果を取得する。</summary>
            /// <returns>直前の保存値。</returns>
            public ResultData? LoadRound() => saved;
        }

        /// <summary>設定操作の購読が共通画面の表示状態と破棄に連動する。</summary>
        [Test]
        public void TitleSettingsFollowScreenVisibility()
        {
            var screen = new PlayScreen();
            var buttons = new TitleButtons();
            int opened = 0;
            using var ui = new UIService();
            using (var presenter = new TitlePresenter(screen, buttons, new Destination(), new Controls(),
                new PauseService(), ui, () => opened++, null, string.Empty, default))
            {
                presenter.Initialize(true);
                buttons.RequestSettings();
                Assert.AreEqual(1, opened);
                screen.SetVisible(false);
                buttons.RequestSettings();
                Assert.AreEqual(1, opened);
                screen.SetVisible(true);
                buttons.RequestSettings();
                Assert.AreEqual(2, opened);
            }
            buttons.RequestSettings();
            Assert.AreEqual(2, opened);
        }

        /// <summary>共通画面と別の表示先にラウンドの結果が届く。</summary>
        [Test]
        public void ResultRendersOnSeparateDisplay()
        {
            var display = new ResultDisplay();
            var destination = new Destination();
            using var ui = new UIService();
            using var presenter = new ResultPresenter(new PlayScreen(), display, destination, new Controls(),
                new PauseService(), ui, SceneContext.Result(new ResultData(TimingRule.TargetSeconds)), destination, null);
            presenter.Initialize(true);
            StringAssert.Contains("CLEAR", display.Message);
        }

        /// <summary>画面の再有効化で入力が重複せず、停止中と破棄後は終了できないことを確認する。</summary>
        [Test]
        public void GameplayBindsOnlyWhileVisible()
        {
            var screen = new PlayScreen();
            var hints = new HintDisplay();
            var controls = new Controls();
            var destination = new Destination();
            var timer = new RoundTimer();
            timer.Tick(2.5f);
            using var ui = new UIService();
            using (var presenter = new MainGamePresenter(screen, hints, destination, controls, new PauseService(),
                ui, controls, timer, destination))
            {
                presenter.Initialize(true);
                Assert.IsTrue(controls.Gameplay);
                screen.SetVisible(false);
                Assert.IsFalse(controls.HasListeners);
                Assert.IsFalse(controls.Gameplay);
                screen.SetVisible(true);
                controls.Cancel();
                StringAssert.Contains("PAUSED", hints.Hint);
                screen.Finish();
                Assert.Zero(destination.Saves);
                controls.Cancel();
                screen.Finish();
                Assert.AreEqual(2.5f, destination.LoadRound()?.Seconds);
            }
            screen.Finish();
            Assert.AreEqual(1, destination.Saves);
            Assert.IsFalse(controls.HasListeners);
            Assert.IsFalse(controls.Gameplay);
        }

        /// <summary>表示、保存、入力、設定の契約が独立していることを保証する。</summary>
        [Test]
        public void ContractsStayIndependent()
        {
            Assert.IsFalse(typeof(ISceneView).IsAssignableFrom(typeof(ITitleView)));
            Assert.IsFalse(typeof(ISceneView).IsAssignableFrom(typeof(IMainGameView)));
            Assert.IsFalse(typeof(ISceneView).IsAssignableFrom(typeof(IResultView)));
            Assert.IsFalse(typeof(IRoundStore).IsAssignableFrom(typeof(SaveService)));
            Assert.IsFalse(typeof(IRoundStore).IsAssignableFrom(typeof(ISaveService)));
            Assert.IsFalse(typeof(IKeyBindingService).IsAssignableFrom(typeof(IUIInput)));
            Assert.IsFalse(typeof(IUIInput).IsAssignableFrom(typeof(IGameInput)));
            Assert.AreSame(typeof(ITick).Assembly, typeof(SettingsEditSession).Assembly);
        }
    }
}
