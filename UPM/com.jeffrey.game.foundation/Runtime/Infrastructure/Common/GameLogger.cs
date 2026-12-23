using Game.Core;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>重要度に応じて Unity のログ出力先を選ぶ。</summary>
    public sealed class GameLogger : IGameLogger
    {
        private readonly GameLogLevel minimum;

        /// <summary>出力を許可する最低重要度を設定する。</summary>
        public GameLogger(GameLogLevel minimumLevel) => minimum = minimumLevel;

        /// <summary>出力基準を満たすメッセージに分類を付けて記録する。</summary>
        public void Write(GameLogLevel level, string category, string message)
        {
            if (level < minimum || level == GameLogLevel.Off)
            {
                return;
            }
            string text = $"[{category}] {message}";
            switch (level)
            {
                case GameLogLevel.Info:
                    WriteInfo(text);
                    break;
                case GameLogLevel.Warning:
                    Debug.LogWarning(text);
                    break;
                case GameLogLevel.Error:
                    Debug.LogError(text);
                    break;
            }
        }
        /// <summary>通常の診断ログをエディターと開発ビルドだけに含める。</summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private static void WriteInfo(string text) => Debug.Log(text);
    }
}
