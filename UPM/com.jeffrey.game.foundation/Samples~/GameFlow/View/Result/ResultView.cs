using TMPro;
using UnityEngine;

namespace Game.View
{
    /// <summary>ラウンドの計測結果と画面の決定操作を扱う。</summary>
    public sealed class ResultView : SceneView, IResultView
    {
        [SerializeField] private TMP_Text detail;

        /// <summary>基本画面に加えて表示先の参照を確認する。</summary>
        public override void ValidateReferences()
        {
            base.ValidateReferences();
            if (!detail)
            {
                throw new MissingReferenceException("Assign the Result detail text.");
            }
        }

        /// <summary>ラウンドの計測結果をテキスト欄に反映する。</summary>
        public void ShowResult(string text) => detail.text = text;
    }
}
