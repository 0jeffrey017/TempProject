using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View
{
    /// <summary>ロード画面の要素を生成し、指定された進捗と回転を描く。</summary>
    public sealed class LoadingView : IDisposable
    {
        private readonly GameObject root;
        private readonly Image fill;
        private readonly TMP_Text label;
        private readonly RectTransform spinner;
        /// <summary>常駐する親の下に待機表示と進捗バーを用意する。</summary>
        public LoadingView(Transform parent)
        {
            root = new GameObject("LoadingCanvas", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32001;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            var track = Rect("Track", root.transform, 0, -110, 290, 5);
            track.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.18f);
            fill = Rect("Progress", track, 0, 0, 290, 5).gameObject.AddComponent<Image>();
            fill.color = new Color32(98, 229, 193, 255);
            label = Rect("Progress text", root.transform, 8, -74, 260, 38).gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = 20;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            spinner = Rect("Spinner", root.transform, -105, -74, 13, 13);
            spinner.gameObject.AddComponent<Image>().color = fill.color;
            root.SetActive(false);
        }

        /// <summary>親を基準に表示要素の位置と寸法を設定する。</summary>
        /// <returns>配置した矩形の座標を管理するコンポーネント。</returns>
        private static RectTransform Rect(string objectName, Transform parent, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(objectName, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        /// <summary>待機アイコンを表示して進捗の変化に関係なく回転を反映する。</summary>
        public void Show(float elapsed)
        {
            if (!root.activeSelf)
            {
                root.SetActive(true);
            }
            spinner.localRotation = Quaternion.Euler(0, 0, -elapsed * 220);
        }

        /// <summary>進捗バーの長さと割合の表示を更新する。</summary>
        public void ShowProgress(float progress, string format, int percent)
        {
            label.SetText(format, percent);
            var rect = fill.rectTransform;
            rect.sizeDelta = new Vector2(290 * progress, 5);
            rect.anchoredPosition = new Vector2(145 * (progress - 1), 0);
        }

        /// <summary>次のロードまで表示を停止する。</summary>
        public void Hide()
        {
            if (root)
            {
                root.SetActive(false);
            }
        }

        /// <summary>常駐先の終了に合わせて生成した一式を破棄する。</summary>
        public void Dispose()
        {
            if (root)
            {
                Object.Destroy(root);
            }
        }
    }
}
