---
name: unity-conventions
description: Unity 6.3 のC#ゲーム開発で、Input System の入力集中管理、[SerializeField] による参照取得、ライフサイクル・パフォーマンス・Hierarchy整理・アセンブリ構成の規約に沿ってコードを書く／レビューする。「Unityで実装して」「入力を追加して」「参照の取り方」「MonoBehaviourを整理して」「Hierarchyを整理して」という依頼に使用する。Unityと無関係なC#や、設計全般（クラス分割・SOLID）の相談には適用しない（後者は oop-architect を使う）。
---

# Unity 6.3 開発規約

Unity固有の「書き方の決まり」を定める。クラス設計の原則、コメント・`{}`・`if` ネストなどの共通規約は `oop-architect` に従い、このスキルはUnity特有の部分だけを扱う。既存プロジェクトの構成や命名を尊重し、依頼されていない箇所は変更しない。

## 1. 入力は生成した Input C# クラスで集中管理する

### 基本方針

- Input Actions アセットの **Generate C# Class** で生成したクラス（例: `GameInput`）を使う。文字列によるアクション名検索（`FindAction("Move")`）や、旧 `UnityEngine.Input` は使わない。
- 生成クラスを直接触るのは、**入力の窓口となる1クラス（例: `InputHub`）だけ**にする。ほかのクラスは生成クラスを知らず、窓口が公開するインターフェース経由で入力を受け取る。
- 窓口のインスタンスは1つだけ作り、必要なクラスへ `[SerializeField]` や初期化時の引数で渡す。`static` なシングルトンにはしない。
- 入力の受け取り（窓口）と、入力で何をするか（移動・攻撃などのルール）は別クラスに分ける。

### 構成

| 役割 | クラス | 責務 |
|---|---|---|
| 生成クラス | `GameInput`（自動生成） | 手で編集しない。再生成で上書きされる |
| 窓口 | InputHub | AppBootstrap が生成・解放する通常の C# クラス。Input System と R3 を内部で扱う |
| ゲーム入力 | IGameInput | ゲーム操作の受付を切り替える |
| UI 入力 | IUIInput | 決定・取り消しの購読とキー変更中の状態を提供する |
| キー設定 | IKeyBindingService | 割り当て、競合確認、保存用の出力と復元を行う |

### ルール

- 生成先は Assets/Game/Infrastructure/Input/GameInput.cs に固定する。InputHub は必要なイベントだけを購読する。UI.Submit と UI.Cancel は performed、Player.Move は performed と canceled を使い、Dispose で同じハンドラーを解除してから入力を停止・破棄する。未使用の空コールバックは追加しない。
- 各シーンの EventSystem には InputSystemUIInputModule を無効状態で配置し、Assets/InputSystem_Actions.inputactions の UI マップを設定する。SceneBootstrap の UI Input Module に割り当てる。初期化時に InputHub.BindUI が生成済みの実行時アセットに差し替えて有効化する。リバインド中は同じアセットを停止し、終了時に UI とゲーム操作の有効状態を復元する。
- ゲーム操作の切り替えは Action Map 単位で行う。UI の決定・取り消しは表示中だけ購読し、表示が無効になったら購読ハンドルを解放する。
- InputHub は IInputHub として各契約を実装する。機器別の R3 通知を Core に持ち込まない。キー変更にはシーンのキャンセルトークンを渡す。
- 実装例は [InputHub](../../../Assets/Game/Infrastructure/Input/InputHub.cs) と [ScenePresenter](../../../Assets/Game/Presenter/Scene/ScenePresenter.cs) を参照する。

## 2. 参照は基本 `[SerializeField]` で取る

### 基本方針

- 他のコンポーネントやアセットへの参照は、`[SerializeField] private` で宣言し、Inspector（またはPrefab）で設定する。
- `public` フィールドは作らない。外部へ見せる必要がある場合は、プロパティやメソッドで公開する。
- `Find` 系（`GameObject.Find`、`FindFirstObjectByType` など）、`FindWithTag`、`SendMessage`、`Resources.Load` は使わない。
- `GetComponent` は、同じGameObject上の必須コンポーネントを `Awake` で1回だけ取得する場合に限る（`[RequireComponent]` と併用する）。それ以外は `[SerializeField]` にする。`Update` 内では呼ばない。
- このプロジェクトではシーンの起動時に限り、`SceneLoader` が自分でロードしたシーンの `sceneLoaded` で `scene.GetRootGameObjects()` を一度走査し、各ルートに `TryGetComponent<ISceneBootstrap>` を使うことを許可する。有効な初期化先はシーンに1個とし、未配置・重複・無効をエラーにする。子階層、別シーン、他のサービスや UI への探索には広げない。
- 参照の設定漏れは実行時に気づけるようにする。`Awake` で `null` を検査するか、`OnValidate` で警告を出す。
- `static` なシングルトンで参照を取らない。共有したいものは、`[SerializeField]` で渡す、または `ScriptableObject` に置く。

### 書き方

- 複数のフィールドは `[Header]` で意味ごとにまとめる。単位や範囲が分かりにくい値には `[Tooltip]` や `[Range]` を付ける。
- フィールド名を変更するときは `[FormerlySerializedAs("旧名")]` を付け、Inspectorの設定が消えないようにする。
- インターフェース型は `[SerializeField]` で直接設定できない。次のどちらかにする。
  - インターフェースを実装した `MonoBehaviour` 型（または抽象基底クラス）で受け、内部ではインターフェースとして扱う。
  - 実装を差し替える必要がない場合は、具象クラスを参照して構わない。
- シーンをまたぐ参照は `[SerializeField]` では設定できない。`ScriptableObject` に置くか、読み込み後に引数で渡す。
- Prefabから生成するオブジェクトは、生成時の `Initialize(...)` 引数で依存を渡す。生成後に `Find` で探さない。

InputHub のような通常の C# サービスは Inspector に設定せず、Bootstrap から初期化引数で渡す。View は Inspector に具象クラスを設定し、Presenter では画面のインターフェースを使う。

## 3. その他のUnity規約

### ライフサイクル

- 初期化は、自分自身の準備を `Awake`、他オブジェクトに依存する準備を `Start` に置く。他クラスの `Awake` の実行順に依存しない。
- 購読・登録は `OnEnable`、解除は `OnDisable` で対にする。`OnDestroy` では、保持している `IDisposable`（`GameInput`、`CompositeDisposable` など）を破棄する。
- 更新メソッドは AppBootstrap だけに置く。ゲーム側の定期更新は ITick、物理演算は IFixedTick、後処理は ILateTick に分け、シーンの Scope.RegisterTick で登録する。
- Unityオブジェクトの `null` 判定は `== null` または暗黙の `bool` 変換を使い、`?.` や `??` は使わない（破棄済みオブジェクトを正しく判定できないため）。

### データとアセット

- ステータス・設定値・敵の定義などの固定データは `ScriptableObject` に置き、コードに数値を直書きしない。
- 実行時に変わる状態は `ScriptableObject` に書き込まない（エディタで保存されてしまうため）。状態は Model クラスが持つ。
- タグ・レイヤー・アニメーターのパラメータ名などの文字列は、定数または `Animator.StringToHash` の結果を `static readonly` に1回だけ作って使い回す。

### パフォーマンス

- `Update` などの毎フレーム処理では、メモリ確保（`new`、文字列連結、LINQ、ラムダ式のキャプチャ）を避ける。
- 頻繁に生成・破棄するオブジェクト（弾、エフェクト、ダメージ表示など）は `ObjectPool<T>`（`UnityEngine.Pool`）で再利用する。
- `Camera.main` は新しいバージョンでキャッシュされるが、頻繁に使う参照は `[SerializeField]` で持つ。
- `Debug.Log` はリリースビルドで残さない。`[Conditional("UNITY_EDITOR")]` を付けた専用メソッドへ集約する。

### Hierarchyの整理

- Bootstrap と View はそれぞれ専用の空 GameObject に付ける。Bootstrap と View はどちらもシーンのルートに置く。UIService で表示対象と View の有効状態を同期する。UI 部品は Inspector から参照する。

- シーンを作成・整理するときは、環境・プレイヤー・マネージャーなどの役割ごとに、空のGameObjectを区切りとして配置する。
- 区切り名は英語の `=====Name=====` に統一する（例: `=====Environment=====`、`=====Player=====`、`=====Managers=====`）。区分はシーンに必要なものを使う。
- 区切り用オブジェクトはTransformのみとし、対象のまとまりと同じ階層の直前に置く。
- 同じ種類・役割のオブジェクトは、空の親GameObjectを1つ作ってその子にまとめる。親の名前は `stageParent`、`enemyParent` など、英語のcamelCaseで役割名に `Parent` を付ける。ステージを構成するオブジェクトは、すべて1つの `stageParent` の下に置く。
- 既に対応する親があれば再利用する。親を追加・変更するときはワールド座標を維持し、物理・アニメーション・スクリプトの親子関係への依存を確認して、動作を保つ。

```text
=====Environment=====
Main Camera
Directional Light
stageParent
├── Floor
├── Walls
└── Props
=====Player=====
playerParent
└── Player
=====Managers=====
managerParent
└── GameManager
```

### プロジェクト構成

- 機能ごとに Assembly Definition（`.asmdef`）を分け、依存の向きを一方向に保つ（例: `Core` ← `Gameplay` ← `UI`）。コンパイル時間の短縮と、意図しない依存の防止になる。
- ゲームルールの純粋なC#クラスは、Unityに依存しない `asmdef` に置き、Editモードのテストを書く。
- フォルダは種類別（Scripts / Prefabs）より機能別（Player / Enemy / UI）でまとめる。
- 外部パッケージ（UniTask / R3 / LitMotion）のバージョンはチームで固定し、更新は意図して行う。

## 作業手順

1. **現状確認**: 対象コードが入力・参照取得・ライフサイクルのどれに関係するかを確認する。旧Inputや `Find` 系が使われている箇所を洗い出す。
2. **入力の整理**: 入力が必要な場合は、まず既存の InputHub と用途別の入力契約を確認する。生成クラスを窓口以外から使っている箇所は、窓口経由に置き換える。
3. **参照の整理**: `Find` / `GetComponent` / `static` 参照を `[SerializeField]` へ置き換える。設定が必要なPrefabやシーンの手順（Inspectorでの設定）も合わせて伝える。
4. **実装**: 規約に沿って実装する。`oop-architect` のコメント・`{}`・ネストの規約も守る。
5. **最終確認**: 出力前に次の項目を確認する。
   - 生成クラス（`GameInput`）が `InputHub` 以外から使われていない
   - `public` フィールド、`Find` 系、`static` シングルトンが残っていない
   - `[SerializeField]` の設定漏れを検出できる（`Awake` / `OnValidate`）
   - 購読・登録の解除、`Dispose` の漏れがない
   - 毎フレーム処理でメモリ確保をしていない
