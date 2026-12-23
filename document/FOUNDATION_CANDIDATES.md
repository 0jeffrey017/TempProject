# TempProject に再利用できる Unity 基盤

上位4件は実装済み。利用方法は [ゲーム基盤](GAME_FOUNDATION.md) に記載している。以下は実装前の調査記録。

Unity の ProjectSettings/ProjectVersion.txt を目印に、TempProject を含む19プロジェクトを確認した。
Assets 以下の C# 1,207件から Plugins、Packages、Samples などのパスを除き、831件のファイル名を検索した。候補はソースと関連 Prefab を抜粋して確認した。移植や動作検証は行っていない。

## 優先順位

| 順 | 参照元 | TempProject に取り込む部分 | 検証項目 |
|---|---|---|---|
| 1 | [FadeManager](../../20260618_HTTPlootbox/Assets/Scripts/FadeManager.cs) と [FadeCanvas](../../2026_12_05_BootLabyrinth/Assets/_Main/Common/Prefabs/FadeCanvas.prefab) | Boot に永続 CanvasGroup を配置。暗転中の入力遮断と時間倍率に依存しない補間を使う。遷移は既存の SceneLoader に集約し、Singleton と LitMotion は追加しない。 | 連打や Submit の同時入力でも1画面だけ進む。ロード失敗時に画面と入力が復帰する。 |
| 2 | [GameplayPauseService](../../Crescent_Moon/Assets/User/Jeffrey/Scripts/Common/GameplayPauseService.cs) と [GameUpdateManager](../../Crescent_Moon/Assets/User/Jeffrey/Scripts/Common/GameUpdateManager.cs) | 状態が変わったときだけ通知。ゲーム用の Tick と FixedTick を停止し、UI と遷移は継続。AppBootstrap 以外に Update を作らない。 | ポーズ中に RoundTimer が進まず、解除後に二重更新されない。 |
| 3 | [AddressableViewFactory](../../Crescent_Moon/Assets/User/Jeffrey/Scripts/AddressableLoad/AddressableViewFactory.cs) | 読み込み中のキャンセル、親の生存確認、生成物とハンドルの追跡を利用。VContainer、マップ分類、敵固有処理を除き、シーンごとに所有する。 | ロード中にシーンを離れても生成物やハンドルが残らない。常駐 BGM は継続する。 |
| 4 | [UniTaskExceptionExtensions](../../Crescent_Moon/Assets/User/Jeffrey/Scripts/Common/UniTaskExceptionExtensions.cs) | 呼び出し元が await できない処理に限定して、想定したキャンセルとエラーを区別する。 | 失敗のログに対象を含め、後始末は finally で実行する。 |
| 5 | [PlayerRebinding](../../SpaceCat_250619/Assets/Scripts/MainGameScripts/PlayerRebinding.cs) | 入力待機と表示更新を分け、変更処理を InputHub に寄せる。再割当の中断・破棄、設定の永続化を追加する。 | キャンセル後も操作できる。キー設定を保存しても demo.json の記録を壊さない。 |
| 6 | [GenericObjectPool](../../Crescent_Moon/Assets/User/Aoshika/Scripts/Mock/Common/GenericObjectPool.cs) | 一括返却と再利用時の初期化を参考にする。生成頻度が高い対象ができたら UnityEngine.Pool も比較する。 | 二重返却を防ぎ、シーン終了時に破棄できる。 |

## 既存構成との重複・注意点

- 調査時は [SceneBootstrap](../Assets/Game/Bootstrap/Scenes/SceneBootstrap.cs) が TryLoad 受理後に OnLeaving を呼び、[MainGameBootstrap](../Assets/Game/Bootstrap/Scenes/MainGameBootstrap.cs) がそこでタイマーを解除し、結果を保存していた。現行の保存と登録解除の流れは [基盤仕様書](GAME_FOUNDATION.md) を参照する。
- [SoundManager](../../Crescent_Moon/Assets/User/Kitazawa/Scripts/SoundManager.cs) の BGM フェードとループ SE は拡張候補。既存の AudioListener と AudioSource は Boot で維持する。シーン用の一括解放に常駐音源を含めない。
- [LoadingProgressPresenter](../../Crescent_Moon/Assets/User/Jeffrey/Scripts/Loading/LoadingProgressPresenter.cs) は LitMotion と VContainer に依存する。隣の LoadingProgressModel は空。表示が必要になった時点で Presenter の表示処理だけ検討する。
- [StateMachine](../../2026_12_05_BootLabyrinth/Assets/_Main/Common/Scripts/FSM/StateMachine.cs) は Enter、Tick、状態切り替えの参考になる。UnityHFSM 導入済みのため別の状態機械を基盤に増やす優先度は低い。
