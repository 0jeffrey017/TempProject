using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using LitMotion;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Infrastructure
{
    /// <summary>遷移中の表示と入力遮断を協調させる窓口。</summary>
    public interface IFadeService
    {
        /// <summary>遷移先に一致する最初の演出を選び、描画パラメーターを設定する。</summary>
        void Prepare(SceneId destination);

        /// <summary>入力を遮断して画面全体を覆う。</summary>
        /// <returns>画面が完全に隠れた時点で完了する処理。</returns>
        UniTask FadeOutAsync(CancellationToken token);

        /// <summary>遷移後の画面を表示して入力遮断を解除する。</summary>
        /// <returns>表示が完了するまでの処理。</returns>
        UniTask FadeInAsync(CancellationToken token);

        /// <summary>中断された演出を解除して画面への入力を許可する。</summary>
        void Clear();
    }

    /// <summary>共通のオーバーレイで単色とマスクの切り替え演出を描く。</summary>
    public sealed class FadeService : IFadeService, IDisposable
    {
        private static readonly int CoverageId = Shader.PropertyToID("_Coverage");
        private static readonly int StyleId = Shader.PropertyToID("_Style");
        private static readonly int SoftnessId = Shader.PropertyToID("_Softness");
        private static readonly int DivisionsId = Shader.PropertyToID("_Divisions");

        private readonly CanvasGroup overlay;
        private readonly Image image;
        private readonly Material material;
        private readonly Material originalMaterial;
        private readonly Color originalColor;
        private readonly FadeProfile[] profiles;
        private readonly FadeProfile fallback;
        private FadeProfile active;
        private float coverage = 1f;
        private MotionHandle motion = MotionHandle.None;

        /// <summary>演出用の描画先を保持し、画面が完全に覆われた状態にする。</summary>
        public FadeService(CanvasGroup fadeOverlay, float duration, FadeProfile[] fadeProfiles = null)
            : this(fadeOverlay, duration, fadeProfiles, null, null)
        {
        }

        /// <summary>指定した画像とシェーダーで演出用マテリアルを準備する。</summary>
        public FadeService(CanvasGroup fadeOverlay, float duration, FadeProfile[] fadeProfiles,
            Image fadeImage, Shader shader)
        {
            overlay = fadeOverlay;
            profiles = fadeProfiles ?? Array.Empty<FadeProfile>();
            fallback = new FadeProfile(default, FadeStyle.Solid, FadeStyle.Solid, Color.black, duration, duration);
            active = fallback;
            image = fadeImage;
            if (fadeImage)
            {
                originalColor = fadeImage.color;
                originalMaterial = fadeImage.material;
                if (shader && shader.isSupported)
                {
                    material = new Material(shader) { name = "Scene Fade (Runtime)" };
                    fadeImage.material = material;
                }
            }
            fadeOverlay.blocksRaycasts = true;
            Draw(FadeStyle.Solid, 1f);
        }

        /// <summary>遷移先に一致する最初の演出を選び、描画パラメーターを設定する。</summary>
        public void Prepare(SceneId destination)
        {
            active = fallback;
            foreach (var profile in profiles)
            {
                if (profile != null && profile.Destination == destination)
                {
                    active = profile;
                    break;
                }
            }
            if (image)
            {
                image.color = active.Color;
            }
            if (material)
            {
                material.SetFloat(SoftnessId, active.Softness);
                material.SetFloat(DivisionsId, active.Divisions);
            }
        }

        /// <summary>入力を遮断して画面全体を覆う。</summary>
        /// <returns>画面が完全に隠れた時点で完了する処理。</returns>
        public UniTask FadeOutAsync(CancellationToken token) =>
            FadeAsync(active.Cover, 1f, active.CoverSeconds, token);

        /// <summary>遷移後の画面を表示して入力遮断を解除する。</summary>
        /// <returns>表示が完了するまでの処理。</returns>
        public UniTask FadeInAsync(CancellationToken token) =>
            FadeAsync(active.Reveal, 0f, active.RevealSeconds, token);

        /// <summary>実時間で現在の被覆率から目標値まで補間する。</summary>
        /// <returns>目標の被覆率に達すると完了する処理。</returns>
        private async UniTask FadeAsync(FadeStyle style, float target, float seconds, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            motion.TryCancel();
            overlay.blocksRaycasts = true;
            float start = coverage;
            if (seconds > 0f && !Mathf.Approximately(start, target))
            {
                var profile = active;
                motion = LMotion.Create(0f, 1f, seconds)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .Bind(t => Draw(style, Mathf.Lerp(start, target, profile.Evaluate(t))));
                await motion.ToUniTask(token);
                token.ThrowIfCancellationRequested();
            }
            Draw(style, target);
            overlay.blocksRaycasts = target > 0f;
        }

        /// <summary>被覆率に応じて透明度とマスクの描画状態を更新する。</summary>
        private void Draw(FadeStyle style, float value)
        {
            coverage = value;
            // マスク演出はピクセル単位で透明度を変え、入力は画面全体で遮断する。
            bool mask = material && style != FadeStyle.Solid;
            overlay.alpha = mask && value > 0f ? 1f : value;
            if (material)
            {
                material.SetFloat(StyleId, (float)style);
                material.SetFloat(CoverageId, value);
            }
        }

        /// <summary>中断された演出を解除して画面への入力を許可する。</summary>
        public void Clear()
        {
            motion.TryCancel();
            if (!overlay)
            {
                return;
            }
            Draw(FadeStyle.Solid, 0f);
            overlay.blocksRaycasts = false;
        }

        /// <summary>元の色とマテリアルを復元し、演出用の複製を破棄する。</summary>
        public void Dispose()
        {
            Clear();
            if (image)
            {
                image.color = originalColor;
                image.material = originalMaterial;
            }
            if (material)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(material);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(material);
                }
            }
        }
    }
}
