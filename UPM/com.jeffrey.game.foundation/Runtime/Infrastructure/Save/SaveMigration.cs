using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using Game.Core;
using UnityEngine;
using RoundRecord = Game.Infrastructure.RoundStore.RoundRecord;

namespace Game.Infrastructure
{
    /// <summary>旧データの型名とタイマーを現在の保存形式に対応付ける。</summary>
    internal static class SaveMigration
    {
        /// <summary>基盤の保存形式にはクラス名の変更に影響されない識別子を使う。</summary>
        /// <returns>現在の識別子と読み込みを許可する旧識別子。</returns>
        internal static (string Current, string Legacy) Identifiers<T>()
        {
            if (typeof(T) == typeof(RoundRecord) || typeof(T) == typeof(RoundTimer))
            {
                return ("round", "Game.Main.RoundTimer");
            }
            if (typeof(T) == typeof(SettingsStore.Data))
            {
                return ("settings", "Game.Main.SettingsService+Data");
            }
            return (typeof(T).FullName, null);
        }

        /// <summary>旧 API にタイマーを渡した場合も秒数だけを書き出す。</summary>
        /// <returns>シリアライズするデータ。</returns>
        internal static object ToRecord<T>(T data) where T : class =>
            typeof(T) == typeof(RoundTimer) && data is RoundTimer timer
                ? new RoundRecord { Seconds = timer.Seconds } : data;

        /// <summary>旧 API の要求時だけ保存済みの秒数からタイマーを復元する。</summary>
        /// <returns>呼び出し元が指定した型に変換したデータ。</returns>
        internal static T FromPayload<T>(string payload) where T : class
        {
            if (typeof(T) == typeof(SettingsStore.Data))
            {
                return SettingsStore.Decode(payload) as T;
            }
            if (typeof(T) != typeof(RoundTimer))
            {
                return JsonUtility.FromJson<T>(payload);
            }
            var record = JsonUtility.FromJson<RoundRecord>(payload);
            if (record == null)
            {
                return null;
            }
            var timer = new RoundTimer();
            timer.Tick(record.Seconds);
            return timer as T;
        }

        /// <summary>初期版のバージョン情報を持たないラウンド記録を読み込む。</summary>
        /// <returns>認識できない場合は null。</returns>
        internal static T ReadLegacy<T>(string json, string slot) where T : class
        {
            if (slot != null)
            {
                return null;
            }
            // 初期版は seconds 一項目だけの JSON。入れ子、重複、文字列、非有限値は受け付けない。
            var match = Regex.Match(json,
                @"\A\s*\{\s*""seconds""\s*:\s*((?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?)\s*\}\s*\z",
                RegexOptions.CultureInvariant);
            if (!match.Success || !float.TryParse(match.Groups[1].Value,
                NumberStyles.Float, CultureInfo.InvariantCulture, out float elapsed) || float.IsInfinity(elapsed))
            {
                return null;
            }
            if (typeof(T) != typeof(RoundRecord) && typeof(T) != typeof(RoundTimer))
            {
                throw new InvalidDataException("Legacy round data.");
            }
            return FromPayload<T>(json);
        }
    }
}
