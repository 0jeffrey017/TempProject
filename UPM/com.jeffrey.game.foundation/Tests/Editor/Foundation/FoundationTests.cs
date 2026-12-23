using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.Core;
using Game.Infrastructure;
using Game.Presenter;
using Game.View;
using Game.Bootstrap;
using NUnit.Framework;
using UnityEngine;

namespace Game.Test
{
    /// <summary>更新の所有権と保存処理、基盤の公開範囲を検証する。</summary>
    public sealed class FoundationTests
    {
        /// <summary>更新順序と各フェーズの経過時間を観測するテスト用の対象。</summary>
        private sealed class Probe : ITick, IFixedTick, ILateTick
        {
            public Action Run { get; set; } = () => { };
            public float FixedTime { get; private set; }
            public float LateTime { get; private set; }

            /// <summary>通常更新の経過時間を対象の処理に反映する。</summary>
            public void Tick(float dt) => Run();

            /// <summary>固定間隔の経過時間を対象の処理に反映する。</summary>
            public void FixedTick(float dt) => FixedTime += dt;

            /// <summary>通常更新後の処理に経過時間を反映する。</summary>
            public void LateTick(float dt) => LateTime += dt;
        }

        /// <summary>小さい現在値を残し、重複と小さい候補を除いて両方向に巡回できることを確認する。</summary>
        [Test]
        public void ResolutionChoicesRetainCurrentAndWrap()
        {
            var sizes = new ResolutionSelection(800, 450,
                new[] { (1920, 1080), (640, 360), (1280, 720), (1280, 720) });
            Assert.AreEqual((800, 450), sizes.Current);
            sizes.Step(-1);
            Assert.AreEqual((1920, 1080), sizes.Current);
            sizes.Step(-1);
            Assert.AreEqual((1280, 720), sizes.Current);
            sizes.Step(-1);
            Assert.AreEqual((800, 450), sizes.Current);
            sizes.Step(1);
            Assert.AreEqual((1280, 720), sizes.Current);
        }

        /// <summary>更新中の解除は即時に、追加は次回から有効になることを確認する。</summary>
        [Test]
        public void RemovalIsImmediateAndAdditionsWaitForNextDispatch()
        {
            var ticks = new TickManager();
            var order = new List<int>();
            var first = new Probe();
            ticks.Register(first);
            var second = ticks.Register(new Probe { Run = () => order.Add(2) });
            first.Run = () =>
            {
                order.Add(1);
                second.Dispose();
                ticks.Register(new Probe { Run = () => order.Add(3) });
                first.Run = () => order.Add(1);
            };
            ticks.Tick(1);
            CollectionAssert.AreEqual(new[] { 1 }, order);
            ticks.Tick(1);
            CollectionAssert.AreEqual(new[] { 1, 1, 3 }, order);
        }

        /// <summary>一度の登録と解除が全更新フェーズに適用されることを確認する。</summary>
        [Test]
        public void OneRegistrationControlsAllPhases()
        {
            var ticks = new TickManager();
            var probe = new Probe();
            var handle = ticks.Register(probe);
            Assert.Throws<InvalidOperationException>(() => ticks.Register(probe));
            ticks.FixedTick(2);
            ticks.LateTick(3);
            handle.Dispose();
            ticks.FixedTick(2);
            ticks.LateTick(3);
            Assert.AreEqual(2, probe.FixedTime);
            Assert.AreEqual(3, probe.LateTime);
        }

        /// <summary>更新したタイムの再読み込みと削除を確認する。</summary>
        [Test]
        public void RoundTripSave()
        {
            var save = new SaveService(Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json"));
            try
            {
                var timer = new RoundTimer();
                timer.Tick(2);
                save.Save(timer);
                timer.Tick(1);
                save.Save(timer);
                Assert.AreEqual(3, save.Load<RoundTimer>().Seconds);
            }
            finally
            {
                save.Delete();
            }
            Assert.IsNull(save.Load<RoundTimer>());
        }

        /// <summary>基盤の状態が公開インスタンスフィールドとして露出しないことを確認する。</summary>
        [Test]
        public void FoundationHidesMutableFields()
        {
            var fields = new[] { typeof(AppBootstrap).Assembly, typeof(InputHub).Assembly, typeof(ITick).Assembly,
                    typeof(SettingsPresenter).Assembly, typeof(SettingsPanel).Assembly }
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type.Namespace is "Game.Core" or "Game.Infrastructure" or "Game.Bootstrap" or
                    "Game.Presenter" or "Game.View")
                .Where(type => !type.IsEnum && !type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute)))
                .SelectMany(type => type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                .Select(field => $"{field.DeclaringType}.{field.Name}");
            CollectionAssert.IsEmpty(fields);
        }

        /// <summary>表示と制御の所属を確認し、表示側からゲーム実装への逆参照を検出する。</summary>
        [Test]
        public void PresentationAssembliesHaveOneWayDependencies()
        {
            var view = typeof(SettingsPanel).Assembly;
            var presenter = typeof(SettingsPresenter).Assembly;
            Assert.AreEqual("Game.View", view.GetName().Name);
            Assert.AreEqual("Game.Presenter", presenter.GetName().Name);
            Assert.AreSame(view, typeof(LoadingView).Assembly);
            Assert.AreSame(view, typeof(UIService).Assembly);
            Assert.AreSame(presenter, typeof(LoadingPresenter).Assembly);
            Assert.AreSame(typeof(AppBootstrap).Assembly, typeof(SceneScope).Assembly);
            Assert.AreSame(typeof(ITick).Assembly, typeof(RoundTimer).Assembly);
            Assert.IsFalse(typeof(RoundTimer).Assembly.GetReferencedAssemblies().Any(a =>
                a.Name.StartsWith("Unity") || a.Name is "R3" or "UniTask"));
            Assert.IsFalse(view.GetReferencedAssemblies().Any(a => a.Name.StartsWith("Game.")));
            Assert.IsFalse(typeof(InputHub).Assembly.GetReferencedAssemblies()
                .Any(a => a.Name == view.GetName().Name || a.Name == presenter.GetName().Name));
        }

        /// <summary>未使用の参照も含めて六つのアセンブリ間の依存方向を検証する。</summary>
        [Test]
        public void AssemblyDefinitionsRespectLayerBoundaries()
        {
            var expected = new Dictionary<string, string[]>
            {
                ["Game.Core"] = Array.Empty<string>(),
                ["Game.View"] = Array.Empty<string>(),
                ["Game.Presenter"] = new[] { "Game.Core", "Game.View" },
                ["Game.Infrastructure"] = new[] { "Game.Core" },
                ["Game.Bootstrap"] = new[] { "Game.Core", "Game.View", "Game.Presenter", "Game.Infrastructure" },
                ["Game.Test"] = new[] { "Game.Core", "Game.View", "Game.Presenter", "Game.Infrastructure", "Game.Bootstrap" }
            };
            var assemblies = UnityEditor.Compilation.CompilationPipeline.GetAssemblies(UnityEditor.Compilation.AssembliesType.Editor)
                .Where(a => expected.ContainsKey(a.name)).ToArray();
            CollectionAssert.AreEquivalent(expected.Keys, assemblies.Select(a => a.name));
            foreach (var assembly in assemblies)
            {
                var dependencies = assembly.assemblyReferences.Select(a => a.name).Where(n => n.StartsWith("Game."));
                CollectionAssert.AreEquivalent(expected[assembly.name], dependencies, assembly.name);
            }
        }

        /// <summary>Unity の各更新メッセージを受け取るクラスが一つだけであることを確認する。</summary>
        [TestCase("Update")]
        [TestCase("FixedUpdate")]
        [TestCase("LateUpdate")]
        public void AppOwnsUnityUpdates(string phase)
        {
            var owners = new[] { typeof(AppBootstrap).Assembly, typeof(InputHub).Assembly,
                    typeof(SettingsPresenter).Assembly, typeof(SettingsPanel).Assembly }
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(MonoBehaviour).IsAssignableFrom(t))
                .Where(t => t.GetMethod(phase, BindingFlags.Instance | BindingFlags.DeclaredOnly |
                    BindingFlags.Public | BindingFlags.NonPublic) != null);
            CollectionAssert.AreEqual(new[] { typeof(AppBootstrap) }, owners);
        }
    }
}
