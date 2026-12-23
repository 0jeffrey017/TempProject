using System;
using System.Threading;
using System.Threading.Tasks;

namespace Game.Core
{
    /// <summary>ロード対象となるゲーム画面を識別する。</summary>
    public enum SceneId { Title, MainGame, Result }

    /// <summary>画面の遷移要求と処理中の状態を公開する。</summary>
    public interface ISceneLoader
    {
        bool IsLoading { get; }

        /// <summary>同時に複数の画面遷移が始まらないよう要求を受け付ける。</summary>
        /// <returns>遷移を受理した場合は true。処理中または終了時は false。</returns>
        bool TryLoad(SceneId scene, System.Action beforeLoad = null);

        /// <summary>同時に複数の画面遷移が始まらないよう要求を受け付ける。</summary>
        /// <returns>遷移を受理した場合は true。処理中または終了時は false。</returns>
        bool TryLoad(SceneContext context, System.Action beforeLoad = null);
    }

    /// <summary>確定したラウンド結果だけを保存し、直近の記録を取得する。</summary>
    public interface IRoundStore
    {
        /// <summary>ラウンド終了時の値を保存する。</summary>
        void SaveRound(ResultData result);

        /// <summary>直近のラウンド結果を復元する。</summary>
        /// <returns>保存した結果。記録がない場合は null。</returns>
        ResultData? LoadRound();
    }

    /// <summary>スロットごとに型を指定してプレイ記録を扱う窓口。</summary>
    public interface ISaveService
    {
        /// <summary>データを指定スロットに書き込み、復旧用の前回分を保持する。</summary>
        void Save<T>(T data, string slot = null) where T : class;

        /// <summary>本体を優先して読み込み、破損時はバックアップから復旧する。</summary>
        /// <returns>復元したデータ。ファイルがなければ null。復旧不能な破損時は例外。</returns>
        T Load<T>(string slot = null) where T : class;

        /// <summary>スロットの本体と復旧用ファイルを削除する。</summary>
        void Delete(string slot = null);
    }

    /// <summary>アセットの形式に依存せず効果音の再生を依頼する窓口。</summary>
    public interface IEffectPlayer
    {
        /// <summary>所有者の有効期間内に指定した効果音を一度再生する。</summary>
        void PlayEffectByKey(string effectKey, CancellationToken token);
    }

    /// <summary>音源の種類を指定して音量と音楽・効果音の再生を制御する。</summary>
    public interface ISoundService<in TClip>
    {
        float MusicVolume { get; set; }
        float EffectsVolume { get; set; }

        /// <summary>指定した曲へ既定の切り替え時間で移行する。</summary>
        void PlayMusic(TClip clip);

        /// <summary>切り替え途中の曲を含めて音楽を停止する。</summary>
        void StopMusic();

        /// <summary>指定した効果音を一度だけ再生する。</summary>
        void PlayEffect(TClip clip);
    }

    /// <summary>ゲーム中の操作の受付を切り替える。</summary>
    public interface IGameInput
    {
        /// <summary>画面操作を維持したままゲーム用の入力受付を切り替える。</summary>
        void SetGameplay(bool gameplayEnabled);
    }

    /// <summary>画面の決定と取り消しを通知し、キー待機中の誤操作を防ぐ。</summary>
    public interface IUIInput
    {
        /// <summary>決定操作が届いたときの処理を登録する。</summary>
        /// <returns>登録を解除するためのハンドル。</returns>
        IDisposable SubscribeSubmit(Action onSubmit);

        /// <summary>取り消し操作が届いたときの処理を登録する。</summary>
        /// <returns>登録を解除するためのハンドル。</returns>
        IDisposable SubscribeCancel(Action onCancel);

        bool IsRebinding { get; }
    }

    /// <summary>キーの割り当てと競合判定、変更の復元を担当する。</summary>
    public interface IKeyBindingService
    {
        /// <summary>通常の入力を一時停止して次の操作を割り当てる。</summary>
        /// <returns>新しい操作が確定した場合は true、取り消した場合は false を返す処理。</returns>
        Task<bool> RebindAsync(Guid bindingId, CancellationToken token = default);

        /// <summary>上書きを反映した操作表示を取得する。</summary>
        /// <returns>画面に表示する割り当て名。</returns>
        string BindingName(Guid bindingId);

        /// <summary>同じ操作マップ内に同一の入力パスがあるか調べる。</summary>
        /// <returns>他の割り当てと重複する場合は true。</returns>
        bool HasKeyboardConflict(Guid bindingId);

        /// <summary>指定した割り当てだけを既定の操作に戻す。</summary>
        void ResetBinding(Guid bindingId);

        /// <summary>進行中のキー待ちを取り消す。</summary>
        void CancelRebind();

        /// <summary>個別の割り当てに新しい入力パスを適用する。</summary>
        void SetBinding(System.Guid bindingId, string controlPath);

        /// <summary>変更した操作設定を保存可能な形式に変換する。</summary>
        /// <returns>入力の上書き設定を表す JSON。</returns>
        string ExportBindings();

        /// <summary>保存済みの上書きを反映し、空の場合は既定値に戻す。</summary>
        void RestoreBindings(string json);
    }
}
