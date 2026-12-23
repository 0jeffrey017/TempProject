using System;
using Game.Core;
using UnityEngine;

namespace Game.Infrastructure
{
    // 数値は SceneFade.shader の _Style に対応する。
    /// <summary>シーン切り替え時の画面の覆い方を指定する。</summary>
    public enum FadeStyle
    {
        Solid = 0, FromLeft = 1, FromRight = 2, FromTop = 3, FromBottom = 4,
        Curtains = 5, Letterbox = 6, Iris = 7, Diagonal = 8, Blinds = 9, Mosaic = 10
    }

    /// <summary>遷移先ごとに覆う演出と表示する演出を設定する。</summary>
    [Serializable]
    public sealed class FadeProfile
    {
        [SerializeField] private SceneId destination;
        [SerializeField] private FadeStyle cover;
        [SerializeField] private FadeStyle reveal;
        [SerializeField, ColorUsage(false)] private Color color = Color.black;
        [SerializeField, Min(0)] private float coverSeconds = 0.35f;
        [SerializeField, Min(0)] private float revealSeconds = 0.35f;
        [SerializeField, Range(0, 0.25f)] private float softness = 0.012f;
        [SerializeField, Range(2, 32)] private int divisions = 10;
        [SerializeField] private AnimationCurve easing = AnimationCurve.EaseInOut(0, 0, 1, 1);

        public SceneId Destination => destination;
        public FadeStyle Cover => cover;
        public FadeStyle Reveal => reveal;
        public Color Color => new Color(color.r, color.g, color.b, 1f);
        public float CoverSeconds => coverSeconds;
        public float RevealSeconds => revealSeconds;
        public float Softness => softness;
        public int Divisions => divisions;

        /// <summary>指定された画面の往復の演出と色、所要時間を設定する。</summary>
        public FadeProfile(SceneId targetScene, FadeStyle coverStyle, FadeStyle revealStyle, Color fadeColor,
            float coverDuration = 0.35f, float revealDuration = 0.35f)
        {
            destination = targetScene;
            cover = coverStyle;
            reveal = revealStyle;
            color = fadeColor;
            coverSeconds = coverDuration;
            revealSeconds = revealDuration;
        }

        /// <summary>進行度を演出曲線に沿って補間し、両端の値を保証する。</summary>
        /// <returns>ゼロから一までの補間値。</returns>
        public float Evaluate(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }
            if (t >= 1f)
            {
                return 1f;
            }
            return easing == null || easing.length == 0 ? t : Mathf.Clamp01(easing.Evaluate(t));
        }
    }
}
