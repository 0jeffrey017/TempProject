using Game.View;
using System;
using Game.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Test
{
    /// <summary>ミキサーと共有データ、モーダルの所有関係を検証する。</summary>
    public sealed class AdditionalServiceTests
    {
        /// <summary>音楽と効果音の出力先が実アセットに存在することを確認する。</summary>
        [Test]
        public void MixerContainsBothOutputGroups()
        {
            var mixer = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioMixer>("Packages/com.jeffrey.game.foundation/Runtime/Infrastructure/Resources/Game/GameAudio.mixer");
            Assert.IsNotNull(mixer);
            Assert.AreEqual("BGM", mixer.FindMatchingGroups("BGM")[0].name);
            Assert.AreEqual("SE", mixer.FindMatchingGroups("SE")[0].name);
        }

        /// <summary>初期登録の再利用と型違い、解放後の拒否を確認する。</summary>
        [Test]
        public void PreloadedMasterDataIsTypedAndReleased()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "TestInput";
            try
            {
                using var masters = new MasterDataService(new ScriptableObject[] { asset });
                Assert.AreSame(asset, masters.Get<InputActionAsset>(asset.name));
                Assert.AreSame(asset, masters.LoadAsync<InputActionAsset>(asset.name).GetAwaiter().GetResult());
                Assert.Throws<InvalidCastException>(() => masters.Get<GUISkin>(asset.name));
                masters.Dispose();
                Assert.Throws<ObjectDisposedException>(() => masters.Get<InputActionAsset>(asset.name));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        /// <summary>破棄されたアセットを有効な登録として返さないことを確認する。</summary>
        [Test]
        public void DestroyedMasterDataCannotBeReturned()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "Removed";
            using var masters = new MasterDataService(new ScriptableObject[] { asset });
            Object.DestroyImmediate(asset);
            Assert.Throws<MissingReferenceException>(() => masters.Get<InputActionAsset>("Removed"));
        }

        /// <summary>入れ子の画面で入力の復元とボタン購読の解除を確認する。</summary>
        [Test]
        public void NestedDialogRestoresScreenAndUnsubscribesButtons()
        {
            var screen = new GameObject("Screen", typeof(RectTransform));
            try
            {
                T Add<T>(string objectName) where T : Component
                {
                    var child = new GameObject(objectName, typeof(RectTransform));
                    child.transform.SetParent(screen.transform, false);
                    return child.AddComponent<T>();
                }

                using var ui = new UIService();
                var panel = screen.AddComponent<CanvasGroup>();
                var popup = Add<CanvasGroup>("Popup");
                var dialog = Add<CanvasGroup>("Dialog");
                var accept = Add<Button>("OK");
                var reject = Add<Button>("Cancel");
                int count = 0;
                ui.ShowScreen(panel);
                ui.ShowPopup(popup);
                ui.ShowDialog(dialog, accept, reject, result => count += result ? 1 : -1);
                Assert.IsFalse(panel.interactable);
                Assert.IsFalse(popup.interactable);
                Assert.IsTrue(dialog.ignoreParentGroups);
                accept.onClick.Invoke();
                reject.onClick.Invoke();
                Assert.AreEqual(1, count);
                Assert.IsFalse(dialog.ignoreParentGroups);
                Assert.IsTrue(popup.interactable);
                Assert.IsTrue(ui.CloseTop());
                Assert.IsTrue(panel.interactable);
                Assert.IsFalse(ui.HasModal);
            }
            finally
            {
                Object.DestroyImmediate(screen);
            }
        }

        /// <summary>別々のルートにある画面と View が、再表示と破棄を含めて連動する。</summary>
        [Test]
        public void ScreenAndPopupToggleTheirViewRoots()
        {
            var canvas = new GameObject("Canvas", typeof(CanvasGroup));
            var screenRoot = new GameObject("TitleView");
            var popup = new GameObject("Popup", typeof(CanvasGroup));
            var popupRoot = new GameObject("SettingsView");
            try
            {
                var screen = canvas.GetComponent<CanvasGroup>();
                var panel = popup.GetComponent<CanvasGroup>();
                screenRoot.SetActive(false);
                popupRoot.SetActive(false);
                using (var ui = new UIService())
                {
                    ui.ShowScreen(screen, screenRoot);
                    Assert.IsTrue(screenRoot.activeSelf);
                    ui.ShowPopup(panel, popupRoot);
                    Assert.IsTrue(popupRoot.activeSelf);
                    Assert.IsTrue(ui.CloseTop());
                    Assert.IsFalse(popupRoot.activeSelf);
                    Assert.IsFalse(popup.activeSelf);
                    Assert.IsTrue(screenRoot.activeSelf);
                    ui.ShowPopup(panel, popupRoot);
                    Assert.IsTrue(popupRoot.activeSelf);
                    Assert.IsTrue(popup.activeSelf);
                }
                Assert.IsFalse(popupRoot.activeSelf);
                Assert.IsFalse(popup.activeSelf);
                Assert.IsFalse(screenRoot.activeSelf);
                Assert.IsFalse(canvas.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(popupRoot);
                Object.DestroyImmediate(popup);
                Object.DestroyImmediate(screenRoot);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
