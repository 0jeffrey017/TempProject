using Game.Core;

namespace Game.Infrastructure
{
    /// <summary>各シーンで共有するサービスをインターフェースに限定して公開する。</summary>
    public sealed class AppContext
    {
        public ISceneLoader Scenes { get; }
        public ITickRegistry Ticks { get; }
        public IInputHub Input { get; }
        public IMasterDataService MasterData { get; }
        public ILoadingService Loading { get; }
        public IGameSound Sound { get; }
        public IPauseService Pause { get; }
        public ISaveService Save { get; }
        public IRoundStore Rounds { get; }
        public ITimeService Time { get; }
        public ISettingsService Settings { get; }
        public IGameLogger Log { get; }

        /// <summary>Boot で生成したサービスを同じ寿命の参照としてまとめる。</summary>
        public AppContext(ISceneLoader scenes, ITickRegistry ticks, IInputHub input,
            IGameSound sound, IPauseService pause, ISaveService save,
            ITimeService time, ISettingsService settings, IGameLogger log,
            IMasterDataService masterData, ILoadingService loading, IRoundStore rounds)
        {
            Scenes = scenes;
            Ticks = ticks;
            Input = input;
            Sound = sound;
            Pause = pause;
            Save = save;
            Rounds = rounds;
            Time = time;
            Settings = settings;
            Log = log;
            MasterData = masterData;
            Loading = loading;
        }
    }
}
