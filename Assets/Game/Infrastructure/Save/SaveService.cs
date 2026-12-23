using System;
using System.IO;
using Game.Core;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>世代と型を検証しながらスロットごとに JSON ファイルを管理する。</summary>
    public sealed class SaveService : ISaveService
    {
        /// <summary>保存形式の世代とデータ型を本文に添えて保持する。</summary>
        [Serializable]
        private sealed class Envelope
        {
            [SerializeField] private int version;
            public int Version { get => version; set => version = value; }
            [SerializeField] private string type;
            public string Type { get => type; set => type = value; }
            [SerializeField] private string payload;
            public string Payload { get => payload; set => payload = value; }
        }

        private const int CurrentVersion = 1;
        private readonly string path;
        private readonly IGameLogger log;

        /// <summary>保存先を絶対パスに固定し、復旧時の通知先を保持する。</summary>
        public SaveService(string savePath, IGameLogger logger = null)
        {
            path = Path.GetFullPath(savePath);
            log = logger;
        }

        /// <summary>スロット名を検証して保存先を同一ディレクトリに制限する。</summary>
        /// <returns>対象の保存ファイルの絶対パス。</returns>
        private string SlotPath(string slot)
        {
            if (slot == null)
            {
                return path;
            }
            if (slot.Length == 0 || slot.Length > 64)
            {
                throw new ArgumentException(nameof(slot));
            }
            foreach (char c in slot)
            {
                if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-'))
                {
                    throw new ArgumentException("Invalid save slot.", nameof(slot));
                }
            }
            return Path.Combine(Path.GetDirectoryName(path),
                Path.GetFileNameWithoutExtension(path) + "." + slot + ".json");
        }

        /// <summary>データを指定スロットに書き込み、復旧用の前回分を保持する。</summary>
        public void Save<T>(T data, string slot = null) where T : class
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }
            string file = SlotPath(slot);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var envelope = new Envelope
            {
                Version = CurrentVersion,
                Type = SaveMigration.Identifiers<T>().Current,
                Payload = JsonUtility.ToJson(SaveMigration.ToRecord(data))
            };
            // 壊れた本体や未知の形式で正常なバックアップを上書きしない。
            bool backup = File.Exists(file) && Read<T>(file, slot) != null;
            Commit(file, JsonUtility.ToJson(envelope), backup);
        }

        /// <summary>一時ファイルへの書き込みが完了してから本体を置き換える。</summary>
        private static void Commit(string file, string json, bool backup)
        {
            string temp = file + ".tmp";
            try
            {
                File.WriteAllText(temp, json);
                if (File.Exists(file))
                {
                    File.Replace(temp, file, backup ? file + ".bak" : null);
                }
                else
                {
                    File.Move(temp, file);
                }
            }
            finally
            {
                File.Delete(temp);
            }
        }

        /// <summary>本体を優先して読み込み、破損時はバックアップから復旧する。</summary>
        /// <returns>復元したデータ。ファイルがなければ null。復旧不能な破損時は例外。</returns>
        public T Load<T>(string slot = null) where T : class
        {
            string file = SlotPath(slot);
            var data = Read<T>(file, slot);
            if (data != null)
            {
                return data;
            }

            string backup = file + ".bak";
            data = Read<T>(backup, slot);
            if (data != null)
            {
                log?.Write(GameLogLevel.Warning, "Save", $"Recovered {Path.GetFileName(file)} from backup.");
                Commit(file, File.ReadAllText(backup), false);
            }
            else if (File.Exists(file) || File.Exists(backup))
            {
                throw new InvalidDataException($"No valid copy of {Path.GetFileName(file)}.");
            }
            return data;
        }

        /// <summary>旧形式の互換性を保ちながらバージョンと型を検証する。</summary>
        /// <returns>復元したデータ。ファイルがない場合や破損時は null。</returns>
        private static T Read<T>(string file, string slot) where T : class
        {
            if (!File.Exists(file))
            {
                return null;
            }
            string json = File.ReadAllText(file);
            try
            {
                var envelope = JsonUtility.FromJson<Envelope>(json);
                if (envelope == null)
                {
                    return null;
                }
                if (envelope.Version == 0)
                {
                    return envelope.Payload == null ? SaveMigration.ReadLegacy<T>(json, slot) : null;
                }
                if (envelope.Version != CurrentVersion)
                {
                    throw new InvalidDataException($"Unsupported save version {envelope.Version}.");
                }
                if (string.IsNullOrEmpty(envelope.Payload) || string.IsNullOrEmpty(envelope.Type))
                {
                    return null;
                }
                var ids = SaveMigration.Identifiers<T>();
                if (envelope.Type != ids.Current && envelope.Type != ids.Legacy)
                {
                    throw new InvalidDataException($"Expected {ids.Current}, found {envelope.Type}.");
                }
                return SaveMigration.FromPayload<T>(envelope.Payload);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        /// <summary>スロットの本体と復旧用ファイルを削除する。</summary>
        public void Delete(string slot = null)
        {
            string file = SlotPath(slot);
            File.Delete(file);
            File.Delete(file + ".bak");
            File.Delete(file + ".tmp");
        }
    }
}
