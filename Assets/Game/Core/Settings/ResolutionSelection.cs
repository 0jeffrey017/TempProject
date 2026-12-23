using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>現在の解像度を維持しながら、重複しない候補を幅と高さの順に巡回する。</summary>
    public sealed class ResolutionSelection
    {
        private readonly List<(int Width, int Height)> choices = new();
        private int index;

        public (int Width, int Height) Current => choices[index];

        /// <summary>現在値は候補の最小サイズを下回っていても選択可能にする。</summary>
        public ResolutionSelection(int width, int height, IEnumerable<(int Width, int Height)> candidates)
        {
            var current = (width, height);
            choices.Add(current);
            foreach (var size in candidates)
            {
                if (size.Width >= 1024 && size.Height >= 600 && !choices.Contains(size))
                {
                    choices.Add(size);
                }
            }
            choices.Sort();
            index = choices.IndexOf(current);
        }

        /// <summary>末尾の次は先頭、先頭の前は末尾として解像度を選択する。</summary>
        public void Step(int direction)
        {
            index = (index + direction % choices.Count + choices.Count) % choices.Count;
        }
    }
}
