using System;
using Game.Core;
using Cysharp.Threading.Tasks;
using System.Threading;
using R3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.InputSystem.UI;

namespace Game.Infrastructure
{
    /// <summary>最後に使われた操作機器を表示用に分類する。</summary>
    public enum ControlDevice { KeyboardMouse, Gamepad, Touch }

    /// <summary>操作機器の変更通知と対話式のキー変更を提供する。</summary>
    public interface IInputHub : IGameInput, IUIInput, IKeyBindingService
    {
        /// <summary>シーンの UI モジュールを入力窓口と同じアクションに接続する。</summary>
        void BindUI(InputSystemUIInputModule module);

        ReadOnlyReactiveProperty<ControlDevice> Device { get; }
        Observable<Unit> Submit { get; }
        Observable<Unit> Cancel { get; }
        ReadOnlyReactiveProperty<(float X, float Y)> Move { get; }
    }

    /// <summary>生成された入力アクションを一元管理し、ゲーム向けの通知へ変換する。</summary>
    public sealed class InputHub : IInputHub, IDisposable
    {
        private readonly GameInput actions = new();
        private readonly Subject<Unit> submit = new();
        private readonly Subject<Unit> cancel = new();
        private readonly ReactiveProperty<(float, float)> move = new();
        private readonly ReactiveProperty<ControlDevice> device = new(ControlDevice.KeyboardMouse);
        private readonly IDisposable buttonListener;
        private InputActionRebindingExtensions.RebindingOperation rebinding;
        private bool gameplay;
        private bool disposed;

        public ReadOnlyReactiveProperty<ControlDevice> Device => device;
        public bool IsRebinding => rebinding != null;

        public Observable<Unit> Submit => submit;
        public Observable<Unit> Cancel => cancel;
        public ReadOnlyReactiveProperty<(float X, float Y)> Move => move;

        /// <summary>決定通知を購読して解除用のハンドルを返す。</summary>
        /// <returns>購読を停止するためのハンドル。</returns>
        public IDisposable SubscribeSubmit(Action onSubmit) => submit.Subscribe(_ => onSubmit());

        /// <summary>取り消し通知を購読して解除用のハンドルを返す。</summary>
        /// <returns>購読を停止するためのハンドル。</returns>
        public IDisposable SubscribeCancel(Action onCancel) => cancel.Subscribe(_ => onCancel());

        /// <summary>機器と入力の通知を購読して画面操作を有効にする。</summary>
        public InputHub()
        {
            buttonListener = InputSystem.onAnyButtonPress.Call(OnButtonPress);
            InputSystem.onDeviceChange += OnDeviceChange;
            actions.UI.Submit.performed += OnSubmit;
            actions.UI.Cancel.performed += OnCancel;
            actions.Player.Move.performed += OnMove;
            actions.Player.Move.canceled += OnMove;
            actions.UI.Enable();
        }

        /// <summary>シーンで無効にしてある UI モジュールに共通の実行時アセットを割り当ててから有効化する。</summary>
        public void BindUI(InputSystemUIInputModule module)
        {
            if (!module)
            {
                throw new MissingReferenceException("Assign the scene UI input module.");
            }
            module.actionsAsset = actions.asset;
            module.enabled = true;
        }

        /// <summary>画面操作を維持したままゲーム用の入力受付を切り替える。</summary>
        public void SetGameplay(bool gameplayEnabled)
        {
            gameplay = gameplayEnabled;
            if (IsRebinding)
            {
                return;
            }
            if (gameplayEnabled)
            {
                actions.Player.Enable();
            }
            else
            {
                actions.Player.Disable();
            }
        }

        /// <summary>入力元から現在の操作機器の分類を更新する。</summary>
        private void Track(InputDevice source)
        {
            if (source is Gamepad)
            {
                device.Value = ControlDevice.Gamepad;
            }
            else if (source is Touchscreen)
            {
                device.Value = ControlDevice.Touch;
            }
            else if (source is Keyboard or Mouse)
            {
                device.Value = ControlDevice.KeyboardMouse;
            }
        }

        /// <summary>最後のゲームパッドを外したときに表示用の機器を切り替える。</summary>
        private void OnDeviceChange(InputDevice source, InputDeviceChange change)
        {
            if (change is not (InputDeviceChange.Removed or InputDeviceChange.Disconnected))
            {
                return;
            }
            if (source is Gamepad && device.Value == ControlDevice.Gamepad && Gamepad.all.Count == 0)
            {
                device.Value = ControlDevice.KeyboardMouse;
            }
        }

        /// <summary>単独で変更できる割り当てかどうかを検証する。</summary>
        /// <returns>対象のアクションとその中の割り当て位置。</returns>
        private (InputAction boundAction, int index) FindBinding(Guid bindingId)
        {
            if (bindingId == Guid.Empty)
            {
                throw new ArgumentException(nameof(bindingId));
            }
            int index = actions.FindBinding(new InputBinding { id = bindingId }, out var boundAction);
            if (index < 0 || boundAction.bindings[index].isComposite)
            {
                throw new ArgumentException("Select an individual binding.", nameof(bindingId));
            }
            return (boundAction, index);
        }

        /// <summary>上書きを反映した操作表示を取得する。</summary>
        /// <returns>画面に表示する割り当て名。</returns>
        public string BindingName(Guid bindingId)
        {
            var (boundAction, index) = FindBinding(bindingId);
            return boundAction.GetBindingDisplayString(index);
        }

        /// <summary>同じ操作マップ内に同一の入力パスがあるか調べる。</summary>
        /// <returns>他の割り当てと重複する場合は true。</returns>
        public bool HasKeyboardConflict(Guid bindingId)
        {
            var (boundAction, index) = FindBinding(bindingId);
            string path = boundAction.bindings[index].effectivePath;
            foreach (var binding in boundAction.actionMap.bindings)
            {
                if (binding.id != bindingId && string.Equals(binding.effectivePath, path,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>指定した割り当てだけを既定の操作に戻す。</summary>
        public void ResetBinding(Guid bindingId)
        {
            var (boundAction, index) = FindBinding(bindingId);
            boundAction.RemoveBindingOverride(index);
        }

        /// <summary>通常の入力を一時停止して次の操作を割り当てる。</summary>
        /// <returns>新しい操作が確定した場合は true、取り消した場合は false を返す処理。</returns>
        public async System.Threading.Tasks.Task<bool> RebindAsync(Guid bindingId, CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(InputHub));
            }
            if (IsRebinding)
            {
                throw new InvalidOperationException("Rebinding already active.");
            }
            var (boundAction, index) = FindBinding(bindingId);

            actions.Disable();
            try
            {
                rebinding = boundAction.PerformInteractiveRebinding(index)
                    .WithCancelingThrough("<Keyboard>/escape");
                if (boundAction.bindings[index].path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase))
                {
                    rebinding.WithControlsHavingToMatchPath("<Keyboard>");
                }
                rebinding.Start();
                while (!disposed && !rebinding.completed && !rebinding.canceled)
                {
                    await UniTask.NextFrame(cancellationToken: token);
                }
                return !disposed && rebinding.completed;
            }
            finally
            {
                rebinding?.Dispose();
                rebinding = null;
                if (!disposed)
                {
                    actions.UI.Enable();
                    SetGameplay(gameplay);
                }
            }
        }

        /// <summary>進行中のキー待ちを取り消す。</summary>
        public void CancelRebind() => rebinding?.Cancel();

        /// <summary>ボタンを押した機器を最後に使った機器として記録する。</summary>
        private void OnButtonPress(InputControl control) => Track(control.device);

        /// <summary>決定操作を画面へ通知する。</summary>
        private void OnSubmit(InputAction.CallbackContext context) => submit.OnNext(Unit.Default);

        /// <summary>取り消し操作を画面へ通知する。</summary>
        private void OnCancel(InputAction.CallbackContext context) => cancel.OnNext(Unit.Default);

        /// <summary>個別の割り当てに新しい入力パスを適用する。</summary>
        public void SetBinding(Guid bindingId, string controlPath)
        {
            if (bindingId == Guid.Empty || string.IsNullOrWhiteSpace(controlPath))
            {
                throw new ArgumentException("A binding ID and control path are required.");
            }
            var (boundAction, index) = FindBinding(bindingId);
            boundAction.ApplyBindingOverride(index, controlPath);
        }

        /// <summary>変更した操作設定を保存可能な形式に変換する。</summary>
        /// <returns>入力の上書き設定を表す JSON。</returns>
        public string ExportBindings() => actions.asset.SaveBindingOverridesAsJson();

        /// <summary>復元前に入力アセットと照合する上書き設定の一覧。</summary>
        [Serializable]
        private sealed class Overrides
        {
            [SerializeField] private Entry[] bindings;
            public Entry[] Bindings => bindings;
        }

        /// <summary>保存時の割り当てを識別する項目。</summary>
        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private string id;
            [SerializeField] private string path;
            public string Id => id;
            public string Path => path;
        }

        /// <summary>保存済みの上書きを反映し、空の場合は既定値に戻す。</summary>
        public void RestoreBindings(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                actions.asset.RemoveAllBindingOverrides();
                return;
            }
            var entries = JsonUtility.FromJson<Overrides>(json)?.Bindings;
            if (entries == null)
            {
                throw new ArgumentException("Invalid binding overrides.");
            }
            foreach (var entry in entries)
            {
                if (entry == null || !Guid.TryParse(entry.Id, out var bindingId) || string.IsNullOrEmpty(entry.Path))
                {
                    throw new ArgumentException("Invalid binding entry.");
                }
                FindBinding(bindingId);
            }
            actions.asset.LoadBindingOverridesFromJson(json);
        }

        /// <summary>移動量の変化と入力解除を購読者へ反映する。</summary>
        private void OnMove(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                Track(context.control.device);
            }
            var value = context.ReadValue<Vector2>();
            move.Value = (value.x, value.y);
        }

        /// <summary>キー待ちと入力通知を停止し、生成したアクションと購読元を解放する。</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            CancelRebind();
            rebinding?.Dispose();
            rebinding = null;
            buttonListener.Dispose();
            InputSystem.onDeviceChange -= OnDeviceChange;
            device.Dispose();
            actions.UI.Submit.performed -= OnSubmit;
            actions.UI.Cancel.performed -= OnCancel;
            actions.Player.Move.performed -= OnMove;
            actions.Player.Move.canceled -= OnMove;
            actions.Disable();
            actions.Dispose();
            submit.Dispose();
            cancel.Dispose();
            move.Dispose();
        }
    }
}
