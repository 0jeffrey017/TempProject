using Game.Core;
using NUnit.Framework;

namespace Game.Test
{
    /// <summary>成功範囲の境界とその前後を確認する。</summary>
    public sealed class TimingRuleTests
    {
        /// <summary>画面に表示する秒数で成功を判定する。</summary>
        [TestCase(4.49f, false)]
        [TestCase(4.50f, true)]
        [TestCase(5.00f, true)]
        [TestCase(5.50f, true)]
        [TestCase(5.51f, false)]
        public void ChecksDisplayedTime(float elapsedSeconds, bool expected)
        {
            decimal time = TimingRule.DisplaySeconds(elapsedSeconds);
            Assert.AreEqual(expected, TimingRule.IsClear(time));
        }
    }
}