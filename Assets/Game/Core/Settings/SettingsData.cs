namespace Game.Core
{
    /// <summary>実行時の設定と編集前の復元値を保存形式に依存せず保持する。</summary>
    public readonly struct SettingsData
    {
        public float Music { get; }
        public float Effects { get; }
        public string Bindings { get; }
        public int Width { get; }
        public int Height { get; }
        public bool Fullscreen { get; }

        /// <summary>編集中の変更から独立した値を記録する。</summary>
        public SettingsData(float musicVolume, float effectsVolume, string bindingOverrides,
            int width, int height, bool fullscreen)
        {
            Music = musicVolume;
            Effects = effectsVolume;
            Bindings = bindingOverrides;
            Width = width;
            Height = height;
            Fullscreen = fullscreen;
        }
    }
}
