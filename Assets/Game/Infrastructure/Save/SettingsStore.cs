using System;
using Game.Core;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>設定専用スロットの保存形式と読み書きを管理する。</summary>
    public sealed class SettingsStore
    {
        /// <summary>既存の設定ファイルと互換性のある項目名で値を保持する。</summary>
        [Serializable]
        internal sealed class Data
        {
            [SerializeField] private float music;
            public float Music { get => music; set => music = value; }
            [SerializeField] private float effects;
            public float Effects { get => effects; set => effects = value; }
            [SerializeField] private int width;
            public int Width { get => width; set => width = value; }
            [SerializeField] private int height;
            public int Height { get => height; set => height = value; }
            [SerializeField] private bool fullscreen;
            public bool Fullscreen { get => fullscreen; set => fullscreen = value; }
            [SerializeField] private string bindings;
            public string Bindings { get => bindings; set => bindings = value; }
        }

        private const string Slot = "settings";
        private readonly ISaveService save;

        /// <summary>設定の保存に使うストレージを受け取る。</summary>
        public SettingsStore(ISaveService saveService) => save = saveService;

        /// <summary>空のオブジェクトと明示的な音量ゼロを区別し、無効な本体はバックアップ復旧へ回す。</summary>
        /// <returns>有効な保存項目。設定値を認識できない場合は null。</returns>
        internal static Data Decode(string payload)
        {
            var record = new Data { Music = float.NaN, Effects = float.NaN };
            JsonUtility.FromJsonOverwrite(payload, record);
            if (float.IsNaN(record.Music) && float.IsNaN(record.Effects))
            {
                return null;
            }
            // 旧形式で片方のみ保存された場合は従来の JsonUtility の既定値を使う。
            if (float.IsNaN(record.Music))
            {
                record.Music = 0f;
            }
            if (float.IsNaN(record.Effects))
            {
                record.Effects = 0f;
            }
            return record;
        }

        /// <summary>保存済みの設定を取得する。</summary>
        /// <returns>記録が存在しない場合は null。</returns>
        internal SettingsData? Load()
        {
            var record = save.Load<Data>(Slot);
            if (record == null)
            {
                return null;
            }
            return new SettingsData(record.Music, record.Effects, record.Bindings,
                record.Width, record.Height, record.Fullscreen);
        }

        /// <summary>現在の設定を専用スロットへ保存する。</summary>
        internal void Save(SettingsData snapshot) => save.Save(new Data
        {
            Music = snapshot.Music, Effects = snapshot.Effects, Bindings = snapshot.Bindings,
            Width = snapshot.Width, Height = snapshot.Height, Fullscreen = snapshot.Fullscreen
        }, Slot);

        /// <summary>設定とそのバックアップだけを削除する。</summary>
        internal void Delete() => save.Delete(Slot);
    }
}
