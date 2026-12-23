# Unity 6.3向け規約

## Unityとの境界

- MonoBehaviourは入力の受け取り、表示への反映、コンポーネント参照などUnityとの接点に絞る。ルール・状態・計算は純粋なC#クラスに置き、Editモードで検証できるようにする。
- 状態を持つ処理はModel（状態とルール）、Presenter（仲介）、View（表示）を基本にする。小規模な処理まで機械的に分けない。GameObjectのコンポーネントもPlayerMover、PlayerHealth、PlayerViewなど責務で分ける。
- Inspectorの設定値は`[SerializeField] private`とし、publicフィールドを作らない。
- Updateは毎フレーム必要な処理に限る。状態変化で足りる処理はR3で通知する。自作の Unity 更新メソッドは AppBootstrap のみとし、シーンの更新は Scope.RegisterTick で登録する。
- 参照取得は [Unity 開発規約](../../unity-conventions/SKILL.md) に従う。Find 系は禁止する。シーン起動時のルート探索は SceneLoader に限定し、ISceneBootstrap を通して依存と遷移引数を渡す。Game.Infrastructure から各シーンの具象 Bootstrap は参照しない。
- 廃止予定APIを避ける。例: FindObjectOfTypeに代えてFindFirstObjectByType / FindAnyObjectByType、Rigidbody2D.velocityに代えてlinearVelocity。
- 以下はこのスキルのライブラリ方針。導入済みのバージョンを確認し、不足パッケージを設計依頼だけで勝手に追加・移行しない。APIの正確なシグネチャは導入済みソースや公式ドキュメントで確認する。

## Input System

入力は [unity-conventions](../../unity-conventions/SKILL.md) に従う。

## TextMeshPro

- using TMProを宣言し、文字表示のフィールド型はTMP_Textを基本にする。入力欄・ドロップダウンはTMP_InputField / TMP_Dropdownを使う。UnityEngine.UI.Text / InputField / Dropdownは使わない。
- 表示文字列はPresenterで組み立て、Viewは反映に絞る。毎フレーム連結せず、値が変わったときに更新する。
- 頻繁な数値更新では`SetText("HP {0}", value)`などで文字列生成を抑える。表示書式の責務を明確にし、Viewへゲームルールを混ぜない。
- テキストはScriptableObjectやローカライズ機構などのデータから渡す。日本語には必要な文字を含むTMP_FontAsset（Dynamic SDFなど）を用意する。

## UniTask

- 非同期処理はUniTask / UniTask<T>を使う。コルーチン、async void、標準Taskを新規実装の基本にしない。外部APIとの境界では必要な変換を行う。
- 待たない起動はForgetで意図を明示する。専用の起動境界はasync UniTaskVoid、呼び出し側が待機・合成する処理はUniTaskを返す。
- MonoBehaviourから開始する処理にはCancellationTokenを渡す。破棄までの処理はGetCancellationTokenOnDestroyを基本とし、無効化で止める処理には対応する寿命のトークンを用意する。
- 待機にはUniTask.Delay / Yield / WaitUntilなどを使い、トークンを末端まで渡す。
- OperationCanceledExceptionは正常なキャンセルとして扱い、エラーログを出さない。必要ならSuppressCancellationThrowを使い、キャンセル後に後続処理を続けない。個別のtry-catchで黙って握りつぶさない。

## R3

- 状態通知はR3のReactiveProperty<T> / Subject<T> / Observable<T>で表す。UniRxやC# eventの乱用を避ける。
- Model内部のReactivePropertyはReadOnlyReactivePropertyまたはObservableとして公開し、外から値を書き換えさせない。
- Subscribeの戻り値は必ず管理する。MonoBehaviourはAddTo(this)、純粋なC#はCompositeDisposable / DisposableBagなどを使い、破棄時にDisposeする。
- OnDisableで終える購読は、破棄まで残るAddTo(this)だけで済ませず、有効期間ごとの破棄管理を行う。Bindを再実行する場合は前の購読を解除する。所有するSubjectやReactivePropertyも破棄する。
- Subscribe内はメソッド呼び出しを中心にし、重い処理や深いロジックは名前付きメソッドへ移す。EveryUpdateは必要に応じて使う。

## LitMotion

- 補間・演出はLitMotionを使う。コルーチン補間や他Tweenライブラリとの併用を新たに導入しない。
- MotionHandleを保持し、再生し直す前や不要になった時にTryCancelなど対象バージョンで安全な方法で停止する。
- AddTo(gameObject)や利用可能なトークン連携で寿命を結び付ける。完了待ちはUniTask連携のToUniTaskを使い、キャンセル時にモーションも停止するか確認する。
- 時間・イージング・移動量はViewまたは専用演出クラスにまとめ、ゲームルールから分離する。調整値はSerializeFieldで設定できるようにする。

## 最終確認

変更範囲の旧API・方針外ライブラリ、入力/R3の解除漏れ、通知元の破棄漏れ、再Bindの重複、モーション停止漏れ、CancellationTokenの渡し忘れ、ルールを抱えるMonoBehaviourを確認する。
