using Game.Core;
using Game.Infrastructure;
using Game.Presenter;
using Game.View;
using UnityEngine;

namespace Game.Bootstrap
{
    /// <summary>タイトルと設定画面の依存を組み立てる。</summary>
    public sealed class TitleBootstrap : SceneBootstrap
    {
        [SerializeField] private TitleView view;
        [SerializeField] private SettingsPanel settingsPanel;
        [SerializeField, Tooltip("ゲーム開始時に鳴らす SE の Addressables アドレス。空欄で無効")]
        private string startEffect;

        /// <summary>設定画面を開く操作と常駐サービスをタイトルに渡す。</summary>
        /// <returns>設定画面と同じシーンに属するタイトルの Presenter。</returns>
        protected override ScenePresenter CreatePresenter(AppContext context, SceneContext arrival)
        {
            if (!settingsPanel)
            {
                throw new MissingReferenceException("Assign the settings panel.");
            }
            var settings = new SettingsPresenter(settingsPanel,
                Scope.UI,
                context.Settings,
                context.Input,
                context.Log,
                Scope.Token);
            
            return new TitlePresenter(sceneView: view, titleView: view,
                context.Scenes,
                context.Input,
                context.Pause,
                Scope.UI,
                settings.Open,
                context.Sound,
                startEffect,
                Scope.Token);
        }
    }
}
