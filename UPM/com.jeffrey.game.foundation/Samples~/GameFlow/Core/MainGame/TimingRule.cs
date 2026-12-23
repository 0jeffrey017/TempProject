using System;

namespace Game.Core
{
    public class TimingRule
    {
        public const int TargetSeconds = 5;
        public const decimal Tolerance = 0.50m;

        /// <summary>計測値を表示と判定に共通の精度に丸める。</summary>
        /// <returns>小数第2位までの秒数。</returns>
        public static decimal DisplaySeconds(float elapsedSeconds)
        {
            return Math.Round((decimal)elapsedSeconds, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>目標からのずれが許容範囲に収まるか調べる。</summary>
        /// <returns>境界を含めて成功なら true。</returns>
        public static bool IsClear(decimal displayedSeconds)
        {
            return Math.Abs(displayedSeconds - TargetSeconds) <= Tolerance;
        }
    }
}