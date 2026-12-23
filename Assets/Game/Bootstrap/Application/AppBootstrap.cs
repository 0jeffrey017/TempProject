using System.IO;
using Game.Core;
using Game.Infrastructure;
using Game.Presenter;
using Game.View;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace Game.Bootstrap
{
    /// <summary>常駐サービスを構築し、各更新フェーズとシーン初期化の起点を担う。</summary>
    [DisallowMultipleComponent]
    public sealed class AppBootstrap : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource seSource;
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField, Tooltip("起動時に再生する BGM の Addressables アドレス。空欄で無効")]
        private string startupMusic;
        [SerializeField, Min(0)] private float crossFadeSeconds = 0.75f;

        [Header("Data")]
        [SerializeField] private ScriptableObject[] masterData;

        [Header("Scene transition")]
        [SerializeField] private CanvasGroup fadeOverlay;
        [SerializeField] private Image fadeImage;
        [SerializeField] private Shader fadeShader;
        [SerializeField, Min(0)] private float loadingDelay = 0.15f;
        [SerializeField, Min(0), Tooltip("プロファイル未設定時の片道の秒数")]
        private float fadeSeconds = 0.25f;
        [SerializeField, Tooltip("遷移先ごとに最初に一致した設定を使用")]
        private FadeProfile[] fadeProfiles =
        {
            new FadeProfile(SceneId.Title, FadeStyle.Solid, FadeStyle.Solid, Color.black, 0.25f, 0.25f),
            new FadeProfile(SceneId.MainGame, FadeStyle.Diagonal, FadeStyle.Diagonal, new Color32(19, 43, 73, 255)),
            new FadeProfile(SceneId.Result, FadeStyle.Iris, FadeStyle.Iris, new Color32(30, 24, 48, 255), 0.45f, 0.45f)
        };

        [Header("Logging")]
        [SerializeField] private GameLogLevel developmentLevel = GameLogLevel.Info;
        [SerializeField] private GameLogLevel releaseLevel = GameLogLevel.Error;

        private readonly TickManager ticks = new();
        private readonly PoolService audioPools = new();
        private readonly PauseService pause = new();
        private SceneLoader loader;
        private FadeService fade;
        private InputHub input;
        private SoundService sound;
        private MasterDataService masters;
        private LoadingPresenter loading;
        private TimeService clock;
        private bool initialized;
        private bool released;

        /// <summary>Boot の参照を検証し、設定を復元してから依存関係を組み立てる。</summary>
        private void Awake()
        {
            var log = new GameLogger(Debug.isDebugBuild ? developmentLevel : releaseLevel);
            if (!ValidateReferences(log))
            {
                enabled = false;
                return;
            }
            try
            {
                InitializeServices(log);
                DontDestroyOnLoad(gameObject);
                initialized = true;
            }
            catch (System.Exception error)
            {
                enabled = false;
                ReleaseServices();
                Debug.LogException(error, this);
            }
        }

        /// <summary>サービスの生成前に音声と画面遷移に必要な参照を検証する。</summary>
        /// <returns>すべての参照を使用可能な場合は true。</returns>
        private bool ValidateReferences(IGameLogger log)
        {
            if (!bgmSource || !seSource || bgmSource == seSource)
            {
                log.Write(GameLogLevel.Error, "Boot", "Assign separate BGM and SE AudioSources.");
                return false;
            }
            if (!fadeOverlay || !fadeImage || !fadeShader || !audioMixer)
            {
                log.Write(GameLogLevel.Error, "Boot", "Assign fade overlay, image, shader and audio mixer.");
                return false;
            }
            return true;
        }

        /// <summary>常駐サービスを生成し、起動時の設定を復元して遷移先への依存を確定する。</summary>
        private void InitializeServices(IGameLogger log)
        {
            input = new InputHub();
            fade = new FadeService(fadeOverlay, fadeSeconds, fadeProfiles, fadeImage, fadeShader);
            loading = new LoadingPresenter(new LoadingView(transform), loadingDelay, () => Time.realtimeSinceStartup);
            loader = new SceneLoader(fade, destroyCancellationToken, loadingService: loading);
            masters = new MasterDataService(masterData);
            sound = new SoundService(bgmSource, seSource, audioPools, audioMixer, crossFadeSeconds);
            clock = new TimeService(pause);
            var save = new SaveService(Path.Combine(Application.persistentDataPath, "demo.json"), log);
            var settings = new SettingsService(new SettingsStore(save), sound, input, log);
            settings.Load();
            var context = new AppContext(loader, ticks, input, sound, pause, save, clock, settings, log,
                masters, loading, new RoundStore(save));
            loader.Initialize(context);
        }

        /// <summary>再生開始時の遷移先を決めて最初のロードを依頼する。</summary>
        private void Start()
        {
            if (!initialized)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(startupMusic))
            {
                sound.PlayMusicAsync(startupMusic, destroyCancellationToken)
                    .ForgetSafely(destroyCancellationToken, this);
            }
            var destination = SceneId.Title;
#if UNITY_EDITOR
            destination = BootPlayMode.Destination;
#endif
            loader.TryLoad(destination);
        }

        /// <summary>実時間で音声を更新し、ゲーム時間が進むフレームだけ通常処理を呼ぶ。</summary>
        private void Update()
        {
            if (!initialized)
            {
                return;
            }
            clock.Advance(Time.deltaTime, Time.unscaledDeltaTime, loader.IsLoading);
            sound.Tick(clock.UnscaledDeltaTime);
            if (clock.DeltaTime > 0f)
            {
                ticks.Tick(clock.DeltaTime);
            }
        }

        /// <summary>ポーズとロードを考慮して固定間隔の処理を進める。</summary>
        private void FixedUpdate()
        {
            if (!initialized)
            {
                return;
            }
            float delta = clock.GameDelta(Time.fixedDeltaTime, loader.IsLoading);
            if (delta > 0f)
            {
                ticks.FixedTick(delta);
            }
        }

        /// <summary>ゲームが進行中のフレームだけ後処理を呼ぶ。</summary>
        private void LateUpdate()
        {
            if (!initialized)
            {
                return;
            }
            if (!pause.IsPaused && !loader.IsLoading && clock.DeltaTime > 0f)
            {
                ticks.LateTick(clock.DeltaTime);
            }
        }

        /// <summary>常駐サービスの購読と保有リソースを解放する。</summary>
        private void OnDestroy() => ReleaseServices();

        /// <summary>初期化の中断と通常終了で同じ順序を使い、利用側から一度だけ解放する。</summary>
        private void ReleaseServices()
        {
            if (released)
            {
                return;
            }
            released = true;
            initialized = false;
            Release(loader);
            Release(loading);
            Release(masters);
            Release(fade);
            Release(sound);
            Release(audioPools);
            Release(input);
        }

        /// <summary>個別の解放に失敗しても後続のサービスの解放を続ける。</summary>
        private void Release(System.IDisposable resource)
        {
            try
            {
                resource?.Dispose();
            }
            catch (System.Exception error)
            {
                Debug.LogException(error, this);
            }
        }
    }
}
