using System;
using Game.Core;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>ゲームの結果と保存用の秒数を相互変換する。</summary>
    public sealed class RoundStore : IRoundStore
    {
        private readonly ISaveService save;

        /// <summary>通常スロットを扱う保存先を受け取る。</summary>
        public RoundStore(ISaveService saveService) => save = saveService;

        /// <summary>ラウンドの内部状態から独立した旧形式互換の保存項目。</summary>
        [Serializable]
        internal sealed class RoundRecord
        {
            [SerializeField] private float seconds;
            public float Seconds { get => seconds; set => seconds = value; }
        }

        /// <summary>終了時に確定したタイムだけを通常スロットに記録する。</summary>
        public void SaveRound(ResultData result) => save.Save(new RoundRecord { Seconds = result.Seconds });

        /// <summary>通常スロットの記録をゲーム側の結果に変換する。</summary>
        /// <returns>保存済みの結果。記録がない場合は null。</returns>
        public ResultData? LoadRound()
        {
            var record = save.Load<RoundRecord>();
            return record == null ? null : new ResultData(record.Seconds);
        }
    }
}
