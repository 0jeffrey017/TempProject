using System;
using System.IO;
using System.Text;

namespace Foundation.Editor
{
    /// <summary>パッケージ内の資料を、チームで共有できるプロジェクト内の場所に複製する。</summary>
    internal static class GuideInstaller
    {
        internal const string Folder = "document/GameFoundation";
        internal const string Entry = Folder + "/README.md";
        internal const string Instruction = "Game Foundation に関わる調査・設計・実装・レビューの前に、" +
            "[導入先ガイド](" + Entry + ") を読み、導入先の規約を優先してください。";

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        /// <summary>既存の資料が異なる場合は書き込み前に中止する。AI 向けの案内は選択時だけ追加する。</summary>
        internal static void Install(string source, string project, bool includeInstructions)
        {
            if (!File.Exists(Path.Combine(source, "README.md")))
            {
                throw new FileNotFoundException("Game Foundation のガイドが見つかりません。", source);
            }
            var destination = Path.Combine(project, Folder);
            var files = Directory.GetFiles(source, "*.md", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                var target = Path.Combine(destination, Path.GetRelativePath(source, file));
                if (File.Exists(target) && ReadText(target) != ReadText(file))
                {
                    throw new IOException($"既存の資料と内容が異なります。差分を確認してから統合してください。\n{target}");
                }
            }

            var agents = Path.Combine(project, "AGENTS.md");
            var previous = includeInstructions && File.Exists(agents) ? ReadText(agents) : string.Empty;
            foreach (var file in files)
            {
                var target = Path.Combine(destination, Path.GetRelativePath(source, file));
                if (!File.Exists(target))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(file, target);
                }
            }
            if (includeInstructions && !previous.Contains(Entry))
            {
                var separator = previous.Length == 0 ? string.Empty : Environment.NewLine + Environment.NewLine;
                File.AppendAllText(agents, separator + "## Game Foundation" + Environment.NewLine +
                    Environment.NewLine + Instruction + Environment.NewLine, Utf8);
            }
        }

        /// <summary>改行の差を無視し、UTF-8 以外のファイルへの追記を防ぐ。</summary>
        private static string ReadText(string path)
        {
            var text = Utf8.GetString(File.ReadAllBytes(path));
            if (text.Contains('\0'))
            {
                throw new IOException($"UTF-8 のファイルを指定してください。\n{path}");
            }
            return text.TrimStart('\uFEFF').Replace("\r\n", "\n");
        }
    }
}
