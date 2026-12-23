using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Game.Core;
using Game.Infrastructure;
using NUnit.Framework;
using UnityEngine;

namespace Game.Test
{
    /// <summary>画面と端末に依存せず編集の確定、失敗、取り消しを検証する。</summary>
    public sealed class SettingsEditTests
    {
        /// <summary>保存エラーとキー競合を再現する設定先。</summary>
        private sealed class Target : ISettingsService, IKeyBindingService, ISoundService<AudioClip>
        {
            public int Width { get; private set; } = 1280;
            public int Height { get; private set; } = 720;
            public bool Fullscreen { get; private set; }
            public float MusicVolume { get; set; } = 1;
            public float EffectsVolume { get; set; } = 1;
            /// <summary>音楽の再生は対象外。</summary>
            public void PlayMusic(AudioClip clip) => throw new NotSupportedException();
            /// <summary>音楽の停止は対象外。</summary>
            public void StopMusic() => throw new NotSupportedException();
            /// <summary>効果音は対象外。</summary>
            public void PlayEffect(AudioClip clip) => throw new NotSupportedException();
            public bool IsReadOnly => false;
            public bool FailSave { get; set; }
            public string Keys { get; set; } = "original";

            /// <summary>切り替え先のサイズを提供する。</summary>
            /// <returns>現在値以外の解像度。</returns>
            public IEnumerable<(int Width, int Height)> GetCandidates() => new[] { (1920, 1080) };

            /// <summary>設定された画面サイズを保持する。</summary>
            public void SetResolution(int width, int height, bool fullscreen) =>
                (Width, Height, Fullscreen) = (width, height, fullscreen);

            /// <summary>試聴中の音量を保持する。</summary>
            public void SetVolume(float music, float effects) => (MusicVolume, EffectsVolume) = (music, effects);

            /// <summary>必要な場合のみ書き込み失敗を再現する。</summary>
            public void Save()
            {
                if (FailSave)
                {
                    throw new IOException();
                }
            }

            /// <summary>現在のキーを取得する。</summary>
            /// <returns>保存可能な割り当て。</returns>
            public string ExportBindings() => Keys;

            /// <summary>キーを一括変更する。</summary>
            public void SetBindings(string overridesJson) => Keys = overridesJson;

            /// <summary>割り当てを復元する。</summary>
            public void RestoreBindings(string json)
            {
                Keys = json;
                if (json == "broken")
                {
                    throw new ArgumentException("Invalid overrides.");
                }
            }

            /// <summary>テスト用の競合値を確認する。</summary>
            /// <returns>競合を指定した場合は true。</returns>
            public bool HasKeyboardConflict(Guid bindingId) => Keys == "conflict";

            /// <summary>指定キーの変更は対象外。</summary>
            public void SetBinding(Guid bindingId, string controlPath) => throw new NotSupportedException();

            /// <summary>設定の削除は対象外。</summary>
            public void Reset() => throw new NotSupportedException();

            /// <summary>割り当ての削除は対象外。</summary>
            public void ResetBinding(Guid bindingId) => throw new NotSupportedException();

            /// <summary>入力待機は対象外。</summary>
            public void CancelRebind() => throw new NotSupportedException();

            /// <summary>キー名の表示は対象外。</summary>
            /// <returns>呼び出された場合は例外。</returns>
            public string BindingName(Guid bindingId) => throw new NotSupportedException();

            /// <summary>デバイスによる入力は対象外。</summary>
            /// <returns>呼び出された場合は例外。</returns>
            public Task<bool> RebindAsync(Guid bindingId, CancellationToken token = default) =>
                throw new NotSupportedException();
        }

        /// <summary>設定復元中の例外でも変更を残さず、明示的な初期化で設定だけを復旧する。</summary>
        [Test]
        public void FailedLoadProtectsSettingsUntilResetAndKeepsRound()
        {
            var storage = new SaveService(Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json"));
            var store = new SettingsStore(storage);
            try
            {
                var target = new Target();
                var service = new SettingsService(store, target, target, new GameLogger(GameLogLevel.Off));
                var rounds = new RoundStore(storage);
                rounds.SaveRound(new ResultData(13f));
                service.SetResolution(1280, 720, false);
                store.Save(new SettingsData(0.3f, 0.4f, "broken", 1920, 1080, true));
                service.Load();
                Assert.IsTrue(service.IsReadOnly);
                Assert.AreEqual(1f, target.MusicVolume);
                Assert.AreEqual(1f, target.EffectsVolume);
                Assert.AreEqual("original", target.Keys);
                Assert.AreEqual(1280, service.Width);
                Assert.IsFalse(service.Fullscreen);
                Assert.Throws<InvalidOperationException>(service.Save);
                Assert.AreEqual("broken", store.Load().Value.Bindings);
                var session = new SettingsEditSession(service, target);
                session.Begin();
                session.Reset();
                session.Cancel();
                Assert.IsFalse(service.IsReadOnly);
                Assert.IsNull(store.Load());
                service.Save();
                Assert.IsTrue(store.Load().HasValue);
                Assert.AreEqual(13f, rounds.LoadRound()?.Seconds);
            }
            finally
            {
                storage.Delete();
                store.Delete();
            }
        }

        /// <summary>保存失敗時の画面復元と再試行後の確定を確認する。</summary>
        [Test]
        public void FailedApplyRestoresDisplayAndAllowsRetry()
        {
            var target = new Target { FailSave = true };
            var session = new SettingsEditSession(target, target);
            session.Begin();
            session.Step(1);
            session.ToggleMode();
            session.PreviewVolume(0.5f, 0.75f);
            Assert.Throws<IOException>(session.Apply);
            Assert.AreEqual(1280, target.Width);
            Assert.IsFalse(target.Fullscreen);
            Assert.IsTrue(session.IsEditing);
            target.FailSave = false;
            session.Apply();
            session.Cancel();
            Assert.AreEqual(1920, target.Width);
            Assert.IsTrue(target.Fullscreen);
            Assert.AreEqual(0.5f, target.MusicVolume);
            Assert.IsFalse(session.IsEditing);
        }

        /// <summary>競合時は直前、キャンセル時は編集開始時の状態に戻す。</summary>
        [Test]
        public void ConflictAndCancellationUseDifferentSnapshots()
        {
            var target = new Target();
            var session = new SettingsEditSession(target, target);
            session.Begin();
            session.PreviewVolume(0.1f, 0.2f);
            target.Keys = "conflict";
            Assert.IsFalse(session.AcceptBinding(Guid.NewGuid(), "previous"));
            Assert.AreEqual("previous", target.Keys);
            session.Cancel();
            Assert.AreEqual("original", target.Keys);
            Assert.AreEqual(1f, target.EffectsVolume);
        }
    }
}
