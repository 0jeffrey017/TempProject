using System;
using System.Threading;
using Game.Core;
using Game.View;

namespace Game.Presenter
{
    /// <summary>タイトルからの設定表示とゲーム開始を仲介する。</summary>
    public sealed class TitlePresenter : ScenePresenter
    {
        private readonly ITitleView view;
        private readonly Action openSettings;
        private readonly IEffectPlayer sound;
        private readonly string startEffect;
        private readonly CancellationToken lifetime;

        /// <summary>設定を開く操作とゲーム開始時の効果音を受け取る。</summary>
        public TitlePresenter(ISceneView sceneView, ITitleView titleView,
            ISceneLoader scenes, IUIInput input, IPauseService pause,
            IUIService ui, Action showSettings, IEffectPlayer soundService, string startEffectKey, CancellationToken sceneLifetime)
            : base(sceneView, scenes, input, pause, ui)
        {
            view = titleView ?? throw new ArgumentNullException(nameof(titleView));
            openSettings = showSettings;
            sound = soundService;
            startEffect = startEffectKey;
            lifetime = sceneLifetime;
        }

        /// <summary>タイトルの表示中だけ設定画面を開く操作を受け付ける。</summary>
        protected override void OnBind() => view.SettingsRequested += OpenSettings;

        /// <summary>非表示になったタイトルからの設定操作を停止する。</summary>
        protected override void OnUnbind() => view.SettingsRequested -= OpenSettings;

        /// <summary>ロード中やモーダル表示中の二重操作を防ぐ。</summary>
        private void OpenSettings()
        {
            if (!Scenes.IsLoading && !UI.HasModal)
            {
                openSettings();
            }
        }

        /// <summary>新しいラウンドへの遷移が受理された場合だけ開始音を鳴らす。</summary>
        protected override void OnAdvance()
        {
            if (Scenes.TryLoad(SceneId.MainGame) && !string.IsNullOrWhiteSpace(startEffect))
            {
                sound.PlayEffectByKey(startEffect, lifetime);
            }
        }
    }
}
