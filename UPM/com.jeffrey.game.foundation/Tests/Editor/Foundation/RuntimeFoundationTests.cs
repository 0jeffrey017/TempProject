using Game.Bootstrap;
using System;
using System.IO;
using Game.Core;
using Game.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Test
{
    /// <summary>保存の互換性とシーン資源、時間、ログの独立性を検証する。</summary>
    public sealed class RuntimeFoundationTests
    {
        /// <summary>シーンの解放途中で依存先がまだ利用できるかを確認する。</summary>
        private sealed class CleanupProbe : IDisposable
        {
            public Action Check { get; set; }

            /// <summary>登録した確認処理をシーンからの解放時に実行する。</summary>
            public void Dispose() => Check();
        }

        private string path;
        private SaveService save;

        /// <summary>テスト用の保存先を実際のプレイ記録から分離する。</summary>
        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json");
            save = new SaveService(path);
        }

        /// <summary>テスト用の保存ファイルを後続の検証に残さないようにする。</summary>
        [TearDown]
        public void CleanUp()
        {
            save.Delete();
            save.Delete("settings");
        }

        /// <summary>旧形式の移行後も本体の破損から記録を復旧できることを確認する。</summary>
        [Test]
        public void LegacyRoundSurvivesUpgradeAndDamagedPrimary()
        {
            File.WriteAllText(path, "{\"seconds\":12.5}");
            var timer = save.Load<RoundTimer>();
            Assert.AreEqual(12.5f, timer.Seconds);
            timer.Tick(1);
            save.Save(timer);
            StringAssert.Contains("\"version\":1", File.ReadAllText(path));
            Assert.AreEqual(13.5f, save.Load<RoundTimer>().Seconds);
            File.WriteAllText(path, "{broken");
            Assert.AreEqual(12.5f, save.Load<RoundTimer>().Seconds);
            Assert.AreEqual(File.ReadAllText(path + ".bak"), File.ReadAllText(path));
        }

        /// <summary>移行前の完全修飾名を持つ記録を読み込み、移行後も前世代から復旧できることを確認する。</summary>
        [Test]
        public void LegacyRoundEnvelopeSurvivesMigrationAndBackupRecovery()
        {
            File.WriteAllText(path, "{\"version\":1,\"type\":\"Game.Main.RoundTimer\",\"payload\":\"{\\\"seconds\\\":8.5}\"}");
            var rounds = new RoundStore(save);
            Assert.AreEqual(8.5f, rounds.LoadRound()?.Seconds);
            rounds.SaveRound(new ResultData(16f));
            StringAssert.Contains("\"type\":\"round\"", File.ReadAllText(path));
            Assert.AreEqual(16f, rounds.LoadRound()?.Seconds);
            File.WriteAllText(path, "{broken");
            Assert.AreEqual(8.5f, rounds.LoadRound()?.Seconds);
        }

        /// <summary>旧設定の音量と画面サイズを保持し、型の取り違えを拒否することを確認する。</summary>
        [Test]
        public void LegacySettingsKeepValuesAndRejectUnrelatedTypes()
        {
            string settingsPath = Path.ChangeExtension(path, "settings.json");
            File.WriteAllText(settingsPath, "{\"version\":1,\"type\":\"Game.Main.SettingsService+Data\"," +
                "\"payload\":\"{\\\"music\\\":0.75,\\\"width\\\":1600}\"}");
            Assert.Throws<InvalidDataException>(() => save.Load<RoundTimer>("settings"));
            var store = new SettingsStore(save);
            var data = store.Load().Value;
            Assert.AreEqual(0.75f, data.Music);
            Assert.AreEqual(1600, data.Width);
            store.Save(data);
            StringAssert.Contains("\"type\":\"settings\"", File.ReadAllText(settingsPath));
            Assert.AreEqual(1600, store.Load().Value.Width);
        }

        /// <summary>文字列、入れ子、負数などを旧ラウンドと誤認して上書きしない。</summary>
        [TestCase("{\"meta\":{\"seconds\":12}}")]
        [TestCase("{\"seconds\":\"12\"}")]
        [TestCase("{\"seconds\":-1}")]
        [TestCase("{\"seconds\":1e500}")]
        [TestCase("{\"seconds\":0,\"seconds\":1}")]
        [TestCase("{\"seconds\":0,\"unrelated\":true}")]
        public void InvalidLegacyDataIsNotARound(string json)
        {
            File.WriteAllText(path, json);
            Assert.Throws<InvalidDataException>(() => new RoundStore(save).LoadRound());
            Assert.AreEqual(json, File.ReadAllText(path));
        }

        /// <summary>旧形式のゼロ秒は有効な記録として扱う。</summary>
        [Test]
        public void ZeroIsAValidLegacyTime()
        {
            File.WriteAllText(path, "{ \"seconds\" : 0.0 }");
            Assert.AreEqual(0f, new RoundStore(save).LoadRound()?.Seconds);
        }

        /// <summary>未保存、バックアップ復旧、両方の破損を区別する。</summary>
        [Test]
        public void SettingsStoreDistinguishesMissingAndDamagedRecords()
        {
            var store = new SettingsStore(save);
            Assert.IsNull(store.Load());
            var snapshot = new SettingsData(0.25f, 0.5f, "", 1280, 720, true);
            store.Save(snapshot);
            store.Save(snapshot);
            string settingsPath = Path.ChangeExtension(path, "settings.json");
            File.WriteAllText(settingsPath, "{");
            Assert.AreEqual(snapshot, store.Load().Value);
            File.WriteAllText(settingsPath, "{");
            File.WriteAllText(settingsPath + ".bak", "{");
            Assert.Throws<InvalidDataException>(() => store.Load());
        }

        /// <summary>項目のない設定は破損扱いとし、音量を明示的にゼロにした記録は維持する。</summary>
        [Test]
        public void EmptySettingsAreNotMutedSettings()
        {
            string settingsPath = Path.ChangeExtension(path, "settings.json");
            var store = new SettingsStore(save);
            File.WriteAllText(settingsPath, "{\"version\":1,\"type\":\"settings\",\"payload\":\"{}\"}");
            Assert.Throws<InvalidDataException>(() => store.Load());
            store.Delete();
            store.Save(new SettingsData(0, 0, "", 1280, 720, false));
            Assert.AreEqual(0f, store.Load().Value.Music);
        }

        /// <summary>連続保存時に直前の正常な世代から復元されることを確認する。</summary>
        [Test]
        public void RepeatedSavesRecoverTheMostRecentBackup()
        {
            var timer = new RoundTimer();
            for (int i = 0; i < 4; i++)
            {
                timer.Tick(1);
                save.Save(timer);
            }
            File.WriteAllText(path, "");
            Assert.AreEqual(3f, save.Load<RoundTimer>().Seconds);
            save.Delete();
            Assert.IsNull(save.Load<RoundTimer>());
        }

        /// <summary>未対応の新しい保存形式が上書きされないことを確認する。</summary>
        [Test]
        public void FutureFormatCannotBeOverwritten()
        {
            const string future = "{\"version\":42}";
            File.WriteAllText(path, future);
            Assert.Throws<InvalidDataException>(() => save.Load<RoundTimer>());
            Assert.Throws<InvalidDataException>(() => save.Save(new RoundTimer()));
            Assert.AreEqual(future, File.ReadAllText(path));
        }

        /// <summary>スロット間の分離と保存先の制限を確認する。</summary>
        [Test]
        public void SlotsAreIndependentAndConfined()
        {
            var timer = new RoundTimer();
            timer.Tick(1f);
            save.Save(timer);
            timer.Tick(1f);
            save.Save(timer, "settings");
            Assert.AreEqual(1f, save.Load<RoundTimer>().Seconds);
            Assert.AreEqual(2f, save.Load<RoundTimer>("settings").Seconds);
            Assert.Throws<ArgumentException>(() => save.Save(timer, "../outside"));
        }

        /// <summary>シーン終了時に所有する登録だけが解除されることを確認する。</summary>
        [Test]
        public void SceneScopeCancelsAndDetachesOnlyItsOwnRegistrations()
        {
            var ticks = new TickManager();
            var scope = new SceneScope(ticks);
            var timer = new RoundTimer();
            var permanent = new RoundTimer();
            using var registration = ticks.Register(permanent);
            bool cancelled = false;
            scope.Token.Register(() => cancelled = true);
            scope.RegisterTick(timer);
            ticks.Tick(1);
            scope.Dispose();
            scope.Dispose();
            ticks.Tick(2);
            Assert.IsTrue(cancelled);
            Assert.AreEqual(1f, timer.Seconds);
            Assert.AreEqual(3f, permanent.Seconds);
            Assert.Throws<ObjectDisposedException>(() => scope.RegisterTick(timer));
            using var replacement = ticks.Register(timer);
        }

        /// <summary>遅れて取得した資源も利用側の解放まで保持し、シーン終了後に破棄することを確認する。</summary>
        [Test]
        public void LateAcquiredServicesOutliveRegisteredConsumers()
        {
            using var scope = new SceneScope(new TickManager());
            var probe = scope.Own(new CleanupProbe());
            var pools = scope.Pools;
            var assets = scope.Assets;
            Assert.AreSame(pools, scope.Pools);
            Assert.AreSame(assets, scope.Assets);
            bool checkedCleanup = false;
            probe.Check = () =>
            {
                Assert.IsTrue(scope.Token.IsCancellationRequested);
                Assert.Throws<ArgumentNullException>(() => pools.Create<Transform>(null, null));
                Assert.Throws<ArgumentException>(() => assets.LoadAsync<TextAsset>("").GetAwaiter().GetResult());
                checkedCleanup = true;
            };
            scope.Dispose();
            Assert.IsTrue(checkedCleanup);
            Assert.Throws<ObjectDisposedException>(() => pools.Create<Transform>(null, null));
            Assert.Throws<ObjectDisposedException>(() => assets.LoadAsync<TextAsset>("").GetAwaiter().GetResult());
        }

        /// <summary>未使用のサービスがシーン終了後の参照で新しく生成されないことを確認する。</summary>
        [Test]
        public void ClosedScopeRejectsFirstAccess()
        {
            var scope = new SceneScope(new TickManager());
            scope.Dispose();
            Assert.Throws<ObjectDisposedException>(() => _ = scope.Assets);
            Assert.Throws<ObjectDisposedException>(() => _ = scope.Pools);
        }

        /// <summary>一時停止とロード中も実時間が進むことを確認する。</summary>
        [Test]
        public void PauseAndLoadingOnlyStopGameTime()
        {
            var pause = new PauseService();
            var clock = new TimeService(pause) { Scale = 0.5f };
            clock.Advance(2f, 2f, false);
            Assert.AreEqual(1f, clock.DeltaTime);
            Assert.AreEqual(0.01f, clock.GameDelta(0.02f, false));
            pause.SetPaused(true);
            clock.Advance(2f, 2f, false);
            Assert.Zero(clock.GameDelta(0.02f, false));
            pause.SetPaused(false);
            clock.Advance(2f, 2f, true);
            Assert.Zero(clock.DeltaTime);
            Assert.AreEqual(1d, clock.Elapsed);
            Assert.AreEqual(6d, clock.RealElapsed);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Scale = float.NaN);
        }

        /// <summary>結果画面へ確定した記録が渡ることを確認する。</summary>
        [Test]
        public void ContextCarriesImmutableResult()
        {
            SceneContext<ResultData> result = SceneContext.Result(new ResultData(7.5f));
            Assert.AreEqual(SceneId.Result, result.Destination);
            Assert.AreEqual(7.5f, result.Data.Seconds);
        }

        /// <summary>出力の抑制と分類の付与を確認する。</summary>
        [Test]
        public void LoggerFiltersByThresholdAndAddsCategory()
        {
            var logger = new GameLogger(GameLogLevel.Warning);
            logger.Write(GameLogLevel.Info, "Test", "not shown");
            LogAssert.Expect(LogType.Warning, "[Save] recovered");
            logger.Write(GameLogLevel.Warning, "Save", "recovered");
            new GameLogger(GameLogLevel.Off).Write(GameLogLevel.Error, "Test", "not shown");
            LogAssert.NoUnexpectedReceived();
        }
    }
}
