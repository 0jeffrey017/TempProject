using TMPro;
using UnityEngine;

namespace Game.View
{
    /// <summary>ゲーム中の操作案内と画面の決定操作を扱う。</summary>
    public sealed class MainGameView : SceneView, IMainGameView
    {
        [SerializeField] private TMP_Text detail;

        /// <summary>基本画面に加えて表示先の参照を確認する。</summary>
        public override void ValidateReferences()
        {
            base.ValidateReferences();
            if (!detail)
            {
                throw new MissingReferenceException("Assign the MainGame detail text.");
            }
        }

        /// <summary>ゲーム中の操作案内をテキスト欄に反映する。</summary>
        public void ShowHint(string text) => detail.text = text;
    }
}
