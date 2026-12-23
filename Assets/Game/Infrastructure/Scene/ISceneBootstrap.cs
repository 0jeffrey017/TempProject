using Game.Core;

namespace Game.Infrastructure
{
    /// <summary>ロードしたシーンがアプリのサービスと遷移引数を受け取るための入口。</summary>
    public interface ISceneBootstrap
    {
        /// <summary>シーンの初回表示に必要な依存を組み立て、操作を開始する。</summary>
        void Initialize(AppContext context, SceneContext arrival);
    }
}
