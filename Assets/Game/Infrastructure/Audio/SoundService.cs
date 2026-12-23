using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace Game.Infrastructure
{
    /// <summary>音楽の切り替えと効果音の再生期間を制御する窓口。</summary>
    public interface IGameSound : ISoundService<AudioClip>, IEffectPlayer
    {
        /// <summary>アドレスから曲を取得し、最新の要求だけを再生する。</summary>
        /// <returns>曲の読み込みと再生要求の処理。</returns>
        UniTask PlayMusicAsync(string address, CancellationToken token = default);

        /// <summary>指定した時間で現在の曲から次の曲へ音量を移す。</summary>
        void CrossFade(AudioResource resource, float seconds);

        /// <summary>アドレスから取得した効果音を一度だけ再生する。</summary>
        /// <returns>効果音の再生開始までの処理。</returns>
        UniTask PlayEffectAsync(string address, CancellationToken token = default);

        /// <summary>繰り返し再生を開始し、同じ音源の再利用後の誤停止を防ぐ。</summary>
        /// <returns>破棄すると今回の再生だけを停止するハンドル。</returns>
        IDisposable PlayLoop(AudioClip clip);

        /// <summary>アドレスから効果音を取得して繰り返し再生する。</summary>
        /// <returns>今回の再生を停止するハンドルを返す処理。</returns>
        UniTask<IDisposable> PlayLoopAsync(string address, CancellationToken token = default);

        /// <summary>繰り返し再生を含む全効果音の音源を回収する。</summary>
        void StopAllEffects();
    }

    /// <summary>音楽のクロスフェードとプールを使った効果音の再生を管理する。</summary>
    public sealed class SoundService : IGameSound, ITick, IDisposable
    {
        /// <summary>呼び出し元が待機しない効果音の失敗を記録する。</summary>
        public void PlayEffectByKey(string effectKey, CancellationToken token) =>
            PlayEffectAsync(effectKey, token).ForgetSafely(token);

        private readonly AssetLoader assets = new();
        private readonly AudioSource template;
        private readonly AudioSource second;
        private readonly ComponentPool<AudioSource> voices;
        private readonly List<AudioSource> playing = new();
        private readonly Dictionary<AudioSource, int> loops = new();
        private readonly float defaultFade;
        private AudioSource current;
        private AudioSource previous;
        private float duration, elapsed, musicVolume;
        private int musicRequest, nextId;
        private bool disposed;

        /// <summary>音楽用の二系統と効果音の貸し出し先を準備する。</summary>
        public SoundService(AudioSource music, AudioSource effects, IPoolService pools,
            AudioMixer mixer, float crossFadeSeconds)
        {
            Route(music, mixer, "BGM");
            Route(effects, mixer, "SE");
            template = effects;
            defaultFade = crossFadeSeconds;
            musicVolume = music.volume;
            current = music;
            second = Object.Instantiate(music, music.transform.parent);
            second.name = "BGM Crossfade";
            second.Stop();
            second.playOnAwake = false;
            previous = second;
            voices = pools.Create(effects, effects.transform.parent, 32,
                onReturn: source =>
                {
                    source.Stop();
                    source.resource = null;
                    source.loop = false;
                });
        }

        /// <summary>指定したミキサーグループへ音源の出力を割り当てる。</summary>
        private static void Route(AudioSource source, AudioMixer mixer, string group)
        {
            if (source.outputAudioMixerGroup || !mixer)
            {
                return;
            }
            foreach (var candidate in mixer.FindMatchingGroups(group))
            {
                if (candidate.name != group)
                {
                    continue;
                }
                source.outputAudioMixerGroup = candidate;
                return;
            }
        }

        public float MusicVolume
        {
            get => musicVolume;
            set { musicVolume = Mathf.Clamp01(value); ApplyMix(); }
        }

        public float EffectsVolume
        {
            get => template.volume;
            set
            {
                template.volume = Mathf.Clamp01(value);
                foreach (var source in playing)
                {
                    source.volume = template.volume;
                }
            }
        }

        /// <summary>指定した曲へ既定の切り替え時間で移行する。</summary>
        public void PlayMusic(AudioClip clip) => CrossFade(clip, defaultFade);

        /// <summary>アドレスから曲を取得し、最新の要求だけを再生する。</summary>
        /// <returns>曲の読み込みと再生要求の処理。</returns>
        public async UniTask PlayMusicAsync(string address, CancellationToken token = default)
        {
            int request = ++musicRequest;
            var resource = await assets.LoadAsync<AudioResource>(address, token);
            if (!disposed && request == musicRequest)
            {
                CrossFade(resource, defaultFade);
            }
        }

        /// <summary>指定した時間で現在の曲から次の曲へ音量を移す。</summary>
        public void CrossFade(AudioResource resource, float seconds)
        {
            if (!resource)
            {
                throw new ArgumentNullException(nameof(resource));
            }
            musicRequest++;
            if (current.resource == resource && current.isPlaying)
            {
                return;
            }
            // 連続した曲変更では音量の大きい方を残す。
            if (!previous.isPlaying || current.volume >= previous.volume)
            {
                (previous, current) = (current, previous);
            }
            current.Stop();
            current.resource = resource;
            duration = previous.isPlaying ? Mathf.Max(0f, seconds) : 0f;
            elapsed = 0;
            ApplyMix();
            current.Play();
        }

        /// <summary>切り替えの進行度に応じて二つの音源の音量を調整する。</summary>
        private void ApplyMix()
        {
            float t = duration > 0 ? Mathf.Clamp01(elapsed / duration) : 1f;
            current.volume = musicVolume * t;
            previous.volume = musicVolume * (1f - t);
            if (t >= 1f)
            {
                duration = 0;
                previous.Stop();
                previous.resource = null;
            }
        }

        /// <summary>切り替え途中の曲を含めて音楽を停止する。</summary>
        public void StopMusic()
        {
            musicRequest++;
            duration = 0;
            current.Stop();
            previous.Stop();
            current.resource = previous.resource = null;
        }

        /// <summary>指定した効果音を一度だけ再生する。</summary>
        public void PlayEffect(AudioClip clip) => StartVoice(clip, false);

        /// <summary>アドレスから取得した効果音を一度だけ再生する。</summary>
        /// <returns>効果音の再生開始までの処理。</returns>
        public async UniTask PlayEffectAsync(string address, CancellationToken token = default)
        {
            var resource = await assets.LoadAsync<AudioResource>(address, token);
            StartVoice(resource, false);
        }

        /// <summary>プールから音源を借りて再生対象に加える。</summary>
        /// <returns>再生を開始した音源。</returns>
        private AudioSource StartVoice(AudioResource resource, bool loop)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(SoundService));
            }
            if (!resource)
            {
                throw new ArgumentNullException(nameof(resource));
            }
            var voice = voices.Rent();
            voice.volume = template.volume;
            voice.resource = resource;
            voice.loop = loop;
            playing.Add(voice);
            voice.Play();
            return voice;
        }

        /// <summary>繰り返し再生を開始し、同じ音源の再利用後の誤停止を防ぐ。</summary>
        /// <returns>破棄すると今回の再生だけを停止するハンドル。</returns>
        public IDisposable PlayLoop(AudioClip clip)
        {
            var voice = StartVoice(clip, true);
            int id = ++nextId;
            loops.Add(voice, id);
            return R3.Disposable.Create(() =>
            {
                if (loops.TryGetValue(voice, out int activeId) && activeId == id)
                {
                    Release(playing.IndexOf(voice));
                }
            });
        }

        /// <summary>アドレスから効果音を取得して繰り返し再生する。</summary>
        /// <returns>今回の再生を停止するハンドルを返す処理。</returns>
        public async UniTask<IDisposable> PlayLoopAsync(string address, CancellationToken token = default)
        {
            var clip = await assets.LoadAsync<AudioClip>(address, token);
            return PlayLoop(clip);
        }

        /// <summary>再生中の一覧から対象を外して音源を返却する。</summary>
        private void Release(int index)
        {
            var voice = playing[index];
            playing.RemoveAt(index);
            loops.Remove(voice);
            voices.Return(voice);
        }

        /// <summary>繰り返し再生を含む全効果音の音源を回収する。</summary>
        public void StopAllEffects()
        {
            while (playing.Count > 0)
            {
                Release(playing.Count - 1);
            }
        }

        /// <summary>実時間で音楽の切り替えを進め、再生済みの効果音を回収する。</summary>
        public void Tick(float deltaTime)
        {
            if (duration > 0)
            {
                elapsed += deltaTime;
                ApplyMix();
            }
            if (AudioListener.pause)
            {
                return;
            }
            for (int i = playing.Count - 1; i >= 0; i--)
            {
                var voice = playing[i];
                if (!voice || (!voice.isPlaying && !loops.ContainsKey(voice)))
                {
                    Release(i);
                }
            }
        }

        /// <summary>再生を停止し、借用した音源を返却して自分で生成・取得した資源を解放する。</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            musicRequest++;
            if (current)
            {
                current.Stop();
            }
            if (previous)
            {
                previous.Stop();
            }
            StopAllEffects();
            if (second)
            {
                Object.Destroy(second.gameObject);
            }
            assets.Dispose();
        }
    }
}
