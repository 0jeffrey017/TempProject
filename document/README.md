# Unity ゲーム基盤の開発ガイド

**AI は作業開始時にこのページを最初に読み、以下の必読資料を確認してから作業する。** パスの起点はリポジトリのルートとする。

## 必読資料と読む順番

1. [Unity 6.3 開発規約](skills/unity-conventions/SKILL.md) で入力、Inspector 参照、ライフサイクル、Hierarchy のルールを確認する。
2. [OOP の Unity 向け規約](skills/oop-architect/references/unity.md) で Unity と純粋な C# の境界、UI、非同期処理、購読の扱いを確認する。
3. [OOP 設計・実装ガイド](skills/oop-architect/SKILL.md) で責務分離、依存関係、コーディング規約、完了条件を確認する。
4. [ゲーム基盤仕様書](GAME_FOUNDATION.md) で現在の起動経路、サービスの使い方、シーンごとの所有権と解放手順を確認する。

## このプロジェクトでの適用

- 起動は Boot の AppBootstrap に集約する。自作の `Update`、`FixedUpdate`、`LateUpdate` は AppBootstrap にだけ置く。ゲーム側は対応する Tick インターフェースを実装し、シーンに属する処理は `Scope.RegisterTick` で登録する。
- ゲーム時間の配信には TickManager を1つ使う。音声だけは AppBootstrap.Update から実時間で直接更新する。プールの利用側は借りたオブジェクトを返却し、プール本体の破棄は生成元の PoolService に任せる。
- [6 アセンブリの依存表](GAME_FOUNDATION.md#機能別フォルダー構成) に従う。Game.Bootstrap が各層を組み立て、Game.Test は Editor 専用とする。実行コードからテストを参照しない。
- Game.Core は純粋な C# で状態・計算・ゲームルールと共通契約を定義する。Unity、R3、UniTask や他のゲームアセンブリへの参照を追加しない。
- Game.Presenter は Game.Core と Game.View を参照し、入力に応じてルールの実行、画面更新、保存、遷移を仲介する。サービス実装を直接参照しない。
- Game.View は描画、演出、UI 入力の受付と操作通知を担当する。他のゲームアセンブリを参照しない。画面ごとに Presenter/<機能名>/ と View/<機能名>/ を対応させる。
- Game.Infrastructure は Game.Core のみをゲーム側の依存先とし、Input System、音声、ファイル、シーンロードなどの外部機能を実装する。デバイス入力は InputHub に集約する。
- 画面の Presenter は ISceneView と画面固有の契約を通じて描画を依頼する。設定の編集と復元は Core の SettingsEditSession、データの形式と保存先は Infrastructure の各 Store が管理する。汎用の ISaveService と IRoundStore は相互に継承しない。
- 各シーンの Bootstrap は初期化と DI に限定する。`CreatePresenter` で View と必要なサービスを渡し、シーン所有の更新処理を登録する。ボタンの購読や描画は View、入力判定・保存・画面遷移は Presenter に置く。共通の SceneBootstrap は有効状態と寿命を管理する。
- 新しいコードは [機能別フォルダー構成](GAME_FOUNDATION.md#機能別フォルダー構成) に従い、所属アセンブリの下の機能フォルダーに置く。アセンブリ直下には `.asmdef` を残す。ファイルを移動するときは Unity の参照を保つため `.meta` も一緒に移動する。
- サービスは手動 DI で渡す。共通サービスは AppContext と SceneScope から Bootstrap が受け取り、利用側には必要な契約だけを注入する。生成された `GameInput.cs` は手で編集せず、アクセスを InputHub に集約する。AppBootstrap が InputHub を一つ生成・破棄する。利用側にはゲーム操作の IGameInput、画面操作の IUIInput、キー設定の IKeyBindingService を必要な分だけ渡す。
- Unity の参照取得には `unity-conventions` の制約を適用する。新しい参照は原則として `[SerializeField] private` または初期化引数で渡す。既存コードと規約に差があっても、依頼の範囲を超えて一括移行しない。
- シーン起動時の例外として、`SceneLoader` だけがロード完了時に対象シーンのルートを一度走査し、`TryGetComponent<ISceneBootstrap>` で初期化先を取得できる。ゲームロジックや毎フレームの探索には適用しない。
- 型とメソッドには日本語の XML コメントを付ける。制御構文は1行でも波括弧を付け、条件分岐は3段以内に収める。
- フィールド・引数・ローカル変数には、クラスや基底クラスの既存メンバーと同じ名前を使わない。`name` や `action` は避け、`sceneName` や `confirmAction` のように用途を明示する。詳細は [命名規約](skills/oop-architect/SKILL.md#命名規約) を参照する。
- 変更に応じて Game.Test の EditMode テスト、Boot 経由の Play モード、対象シーンの動作を確認する。実行できなかった確認は理由とともに報告する。

## テンプレートから開発を始める

新しいリポジトリの作成者は [初期化手順](../TEMPLATE.md) に従い、Unity を開く前に一度だけ製品情報を設定する。初期化済みのリポジトリを取得したメンバーや AI は製品 GUID を再発行しない。

ゲームと基盤の編集元は [Assets/Game](../Assets/Game/) にある。サンプルを含めてゲームごとに変更できる。外部依存は [Packages/manifest.json](../Packages/manifest.json) と [NuGet の復元定義](../Tools/NuGet/GamePackages.csproj) を確認する。Library や生成済みの入力クラスを直接編集しない。

AI への依頼例　「document/README.md の順に規約を確認し、5秒チャレンジの目標を10秒に変更してください。案内文と結果判定に同じ値が使われ、境界値のテストが通ることを確認してください。」

## 規約の管理

`document/skills/` には2つのスキルと補足資料を同梱している。個人環境の変更は自動反映されない。更新時は `SKILL.md` と関連資料を一緒に確認し、相対リンクを維持する。
