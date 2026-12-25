# Unity ゲーム基盤

このリポジトリは GitHub の Template Repository 用の Unity プロジェクトです。ゲームごとに [初期化](../TEMPLATE.md) し、基盤とサンプルのソースを Assets/Game 以下で管理します。起動、シーン、テスト、AI 向け資料は最初から含まれています。

Unity 6000.3.8f1 では Editor でもビルドでも Boot から起動する。
Editor で Title、MainGame、Result を編集中に再生すると、Boot で初期化後にその画面を開く。
Boot や登録外のシーンからの再生、およびビルドでは Title へ進む。

| 画面 | ボタン | 次の画面 |
| --- | --- | --- |
| Title | START | MainGame |
| MainGame | FINISH | Result |
| Result | BACK TO TITLE | Title |

MainGame ではゲーム内時間を計測する。FINISH では SceneContext.Result(new ResultData(timer.Seconds))
で次の Result にだけ時間を渡し、直近の記録も保存する。Result を直接再生した場合だけ保存済みの記録を読む。
記録がない場合は NO RECORD を表示する。

サンプルの目標時間と許容範囲は [TimingRule](../Assets/Game/Core/MainGame/TimingRule.cs) で管理します。秒数を小数第2位に丸めてから、5秒との差が0.50秒以内なら CLEAR、早ければ EARLY、遅ければ LATE を表示します。変更時は [判定テスト](../Assets/Game/Test/Foundation/TimingRuleTests.cs) も確認します。

## 機能別フォルダー構成

`Assets/Game/` を起点に以下の6アセンブリに分ける。Presenter と View は独立した `.asmdef` を持ち、同じ機能名のフォルダーを対応させる。名前空間はアセンブリ名に合わせる。

| アセンブリ | 参照可能なゲームアセンブリ |
| --- | --- |
| Game.Core | なし。UnityEngine にも依存しない |
| Game.Infrastructure | Game.Core |
| Game.View | なし。描画と操作通知に必要な Unity UI と TextMeshPro を使用 |
| Game.Presenter | Game.Core、Game.View |
| Game.Bootstrap | Game.Core、Game.Infrastructure、Game.Presenter、Game.View |
| Game.Test | 上記の5つ。Editor 専用 |

| 配置先 | 機能フォルダー | 主な配置例 |
| --- | --- | --- |
| [Core](../Assets/Game/Core/) | MainGame、Tick、Time、Scene、Settings、Loading、Interfaces | RoundTimer、TickManager、TimeService、SceneContext、ResolutionSelection、ILoadingService、共有契約 |
| [Presenter](../Assets/Game/Presenter/) | Scene、Title、MainGame、Result、Settings、Loading | ScenePresenter と各画面の Presenter |
| [View](../Assets/Game/View/) | Scene、Title、MainGame、Result、Settings、Loading、UI | SceneView と各画面の View、SettingsPanel、ISettingsActions、UIService |
| [Infrastructure](../Assets/Game/Infrastructure/) | Audio、Input、Scene、Fade、Common | SoundService、InputHub、SceneLoader、FadeService、GameLogger |
| Infrastructure | Save、Settings、Pool、Asset、MasterData | SaveService、RoundStore、SettingsStore、SaveMigration、SettingsService、PoolService、AssetLoader、MasterDataService |
| [Bootstrap](../Assets/Game/Bootstrap/) | Application、Scenes | AppBootstrap と BootPlayMode は Application、SceneScope と各画面の Bootstrap は Scenes |
| [Test](../Assets/Game/Test/) | Foundation、Scene、Fade、Services | 基盤全体、シーン起動、フェード、各サービスの EditMode テスト |

シーン本体は `Assets/Game/Scenes/`、ミキサーとフェードシェーダーは `Assets/Game/Infrastructure/Resources/Game/` に置く。シーンの起動コードは [Bootstrap/Scenes](../Assets/Game/Bootstrap/Scenes/) に置く。

## 各シーンの組み立て

| 起動元 | Presenter の役割 | 専用 GameObject の View と参照 |
| --- | --- | --- |
| TitleBootstrap | TitlePresenter が設定を開き、ゲーム開始が受理された場合に SE を鳴らす | TitleView に Settings Button を割り当てる。Settings Panel と Start Effect は TitleBootstrap に設定する |
| MainGameBootstrap | MainGamePresenter がポーズ、操作案内、結果の引き渡し、保存を扱う | MainGameView の Detail に操作案内用 TMP_Text を割り当てる |
| ResultBootstrap | ResultPresenter が遷移引数を優先し、直接再生時は保存値を読み、タイトルへ戻る | ResultView の Detail に記録用 TMP_Text を割り当てる |

AppBootstrap、各 SceneBootstrap、各 View はそれぞれ独立した空の GameObject をシーンのルートに置き、Transform と対象スクリプトだけを付ける。Title の SettingsView には SettingsPanel スクリプトを付け、Panel に設定パネルの CanvasGroup を指定する。SettingsView と設定パネルは初期状態で両方とも無効にする。

各シーンの Inspector には具体的な View を設定する。SceneView.Show が検証・表示・初期フォーカスを担当し、ScenePresenter は ISceneView に依存する。

画面固有の ITitleView（設定操作の通知）、IMainGameView（操作案内の表示）、IResultView（結果の表示）は、いずれも ISceneView を継承しない。各 Bootstrap は Inspector に設定した 1 つの View を、ISceneView と画面固有のインターフェースの 2 つの引数として Presenter に渡す。テストではそれぞれ別の実装を渡せる。

シーンごとに SceneBootstrap がゲーム入力を停止してから初期化し、MainGamePresenter が有効状態とポーズに合わせて再開する。

各 Bootstrap は `CreatePresenter` で必要なサービスと View を渡す。MainGameBootstrap は RoundTimer を生成し、シーンごとに一度だけ Scope.RegisterTick に登録する。Presenter はシーンにアタッチしない。

## 拡張方法

- Game.Core は純粋な C# で計算、状態、ゲームルールを扱う。Unity のシリアライズ属性は付けず、外部機能の契約には標準ライブラリと Core の型だけを使う。asmdef の noEngineReferences と overrideReferences を維持する。
- Game.Presenter は View の操作と Core の処理を仲介する。画面遷移や保存は契約経由で依頼する。LoadingPresenter の実時間は AppBootstrap が渡す。解像度一覧は SettingsService が取得し、Core の ResolutionSelection が候補を整理する。
- Game.View は UI の入力を受け、状態を表示し、操作を通知する。UIService は表示順とフォーカスを管理する。機器別の入力は Infrastructure の InputHub が受け、Core の IUIInput を通じて SubscribeSubmit と SubscribeCancel を提供する。ゲーム操作の切り替えには IGameInput、キー変更と復元には IKeyBindingService を使う。購読ハンドルは無効化時に解除する。R3 の通知は IInputHub から利用できる。キー変更の IKeyBindingService.RebindAsync は Core から UniTask を参照しないために Task&lt;bool&gt; を返す。Unity 側のフレーム待機には UniTask、キャンセルにはシーンのトークンを使う。
- Game.Infrastructure に外部機能とサービスの実装を置く。`Assets/InputSystem_Actions.inputactions` の Generate C# Class の出力先は `Assets/Game/Infrastructure/Input/GameInput.cs` に固定し、同じフォルダーの [InputHub](../Assets/Game/Infrastructure/Input/InputHub.cs) から使用する。
- Game.Bootstrap の AppBootstrap は Boot のルートに1個だけ配置し、シーン遷移後も保持する。
- AudioListener は Boot の AppBootstrap/AudioManager に1個置く。各シーンのカメラには付けない。
- AudioManager 配下の BGM と SE の AudioSource を AppBootstrap の Bgm Source と Se Source に割り当てる。音量や出力先は各 AudioSource の Inspector で調整する。初期設定は両方とも 2D、Play On Awake は無効、Loop は BGM のみ有効。
- AppContext と ISceneBootstrap は Game.Infrastructure に置く。AppContext はシーンの組み立てに使う。ロジックには必要なインターフェースだけを引数で渡す。
- 毎フレームの処理には ITick、IFixedTick、ILateTick を実装し、Scope.RegisterTick(target) で登録する。登録中の追加は次の該当フェーズから有効になる。
- 画面を追加するには SceneId と同名のシーンをビルドリストに追加し、ルートに有効な SceneBootstrap 派生コンポーネントを1個配置する。同じシーンのルートに TitleView、MainGameView、ResultView などの専用の空 GameObject を作り、SceneView 派生コンポーネントを付ける。Next に決定用 Button、Screen に表示対象の Canvas の CanvasGroup を設定する。Bootstrap の View に対応するルートの View コンポーネントを割り当てる。
- AppBootstrap.Awake は ValidateReferences で Inspector の参照を検証してから InitializeServices で常駐サービスを生成する。設定の復元後、SceneLoader 自身を含む AppContext を `loader.Initialize(context)` で一度だけ渡す。全サービスの初期化が完了してから永続化し、Start から最初の `TryLoad` を呼ぶ。初期化途中の例外では Bootstrap を無効化し、生成済みサービスを通常終了と同じ順で一度だけ解放する。初期化が完了するまでは Start と各更新処理を実行しない。各画面に起動用の共有アセットや自己登録処理は不要。
- SceneLoader の生成例は `new SceneLoader(fade, destroyCancellationToken, loadingService: loading)`。第3引数の `canLoadScene` を省略すると Unity のビルド設定を使ってロード可否を判定する。
- SceneLoader はロード要求に対応する単独ロードの sceneLoaded で、対象シーンのルートだけを一度走査する。各ルートの `TryGetComponent<ISceneBootstrap>` で起動先を確定し、ポーズ解除と時間倍率のリセット後に `Initialize(context, arrival)` を直接呼ぶ。遷移引数がない場合は arrival が null になる。
- 初期化のタイミングは Awake の後、Start の前。ルートに Bootstrap がない場合、複数のルートにある場合、または無効な場合は初期化せずシーン名付きのエラーを出す。子階層は探索しない。
- SceneBootstrap は Presenter を Scope に登録して初期化し、起動元の有効状態を伝える。SceneView は OnEnable と OnDisable でボタンの購読を管理する。ScenePresenter は View と起動元が両方有効な間だけ入力を購読する。初回表示は OnInitialize、再表示時も必要な購読と解除は OnBind と OnUnbind に置く。
- ScenePresenter は選択中の UI が処理する決定入力を重ねて処理しない。キャンセルは最前面のモーダルを優先する。画面固有の OnAdvance から Scenes.TryLoad を呼ぶ。遷移引数が必要な場合は SceneContext に生成メソッドを追加し、CreatePresenter の第2引数を Presenter に渡す。
- 画面とロード表示は TextMeshPro を使う。既存の英字表示には TMP Essential Resources の LiberationSans SDF を使用する。
- Game.Test は Editor 用。Test Runner の EditMode で Game.Test 全体を実行する。

## 保存と設定

Title の SETTINGS から UIService.ShowPopup で SettingsPanel を開く。表示中は背面の START を無効にする。
TitleBootstrap が SettingsPresenter に SettingsPanel、各サービス、シーンの寿命を渡す。SettingsPanel は Inspector 参照、イベントの接続、表示とフォーカスを担当し、ISettingsActions を通じて操作を通知する。SettingsPresenter は通常の C# クラスで、シーンへの追加は不要。表示文言と入力待機、画面の開閉を仲介する。Core の SettingsData は音量、解像度、全画面設定、キー割り当てを表す実行用の値で、SettingsEditSession.Begin が編集開始時の値を保持する。保存専用の Data と SettingsData の変換は SettingsStore に閉じる。キー競合時は直前の割り当て、Cancel 時は編集開始時の値に戻す。Apply に失敗したら画面設定だけを戻して再試行できる。SettingsService は端末への反映を担当し、SettingsStore が設定専用スロットを扱う。
Music と Sound effects は 0〜100% で即時試聴できる。Resolution の左右ボタンで解像度、
Screen mode でウィンドウと全画面を切り替える。画面設定は APPLY 時に反映する。
ResolutionSelection は標準候補と端末の解像度から重複を除き、幅と高さの順に並べる。幅 1024 未満または高さ 600 未満でも、現在の解像度は候補に残す。

Keyboard の各ボタンを選び、新しいキーを押す。移動4方向、ジャンプ、攻撃、ダッシュ、インタラクトが対象。
Player 内で使用中のキーは拒否する。RESET KEYS は表示中の8項目だけを初期化する。
キー待機中の Esc は再割り当てだけを中止する。通常時の Esc と CANCEL は未保存変更を破棄する。
APPLY は全項目を保存して閉じる。入力アセットのバインディングを作り直した場合は
Title の SettingsPanel にある Rows の Binding Id も合わせて更新する。
保存失敗時は適用前の解像度と表示モードに戻し、画面を開いたまま再試行できる。未確定の状態で画面が無効になると、キー待機を中止し、音量とキーを編集開始時の値に戻す。保存成功後に閉じた場合は復元しない。

### 設定の保護と初期化

- 設定ファイルが存在しない場合は起動時の既定値を使う。解析できない場合はバックアップからの復元を試みる。未対応のバージョンや型の不一致では元ファイルを保護する。
- SettingsService は値を検証し、キー割り当て、音量、画面設定の順で反映する。途中で失敗したら適用前の状態に戻す。復旧できない場合は IsReadOnly を有効にし、保存と編集を止める。画面は RESET ALL と CANCEL を受け付ける。
- RESET KEYS は編集中のキーだけを変更する。RESET ALL は UIService.ShowDialog で確認する。既定選択は CANCEL。確認を取り消すと編集状態を維持する。承認すると音量、画面、キーの起動時の既定値を復元し、設定スロットとそのバックアップだけを削除して画面を閉じる。ラウンド記録や他のスロットには触れない。

保存先は Application.persistentDataPath。スロット未指定の demo.json は直近のプレイ記録に使う。
context.Save.Save(data, "profile") は demo.profile.json を更新し、context.Save.Load&lt;Profile&gt;("profile") で読む。
スロットは英数字、ハイフン、アンダースコアで64文字まで。settings は設定専用。
同じスロットには同じ型の JsonUtility 対応データを保存する。型名変更時は移行処理を追加する。

MainGamePresenter は終了時点の ResultData を遷移引数と IRoundStore.SaveRound に渡す。ResultPresenter は直接起動時に LoadRound で補う。AppContext.Rounds は IRoundStore、AppContext.Save は汎用の ISaveService として別々に渡す。RoundStore は保存専用の RoundRecord と結果を相互変換する。SaveService はファイル、JSON、世代確認、バックアップを担当し、旧型名や旧 API の変換は SaveMigration に集約する。ラウンドと設定の型識別子はそれぞれ round と settings に固定する。初期形式はルートに seconds が一つだけある JSON に限定し、有限の非負数だけを受け付ける。この形式と、旧完全修飾名を持つバージョン1の記録・設定を読み込み、次の保存時に新識別子で書き出す。上書き時には前回の正常なファイルを
.bak に残す。本体が欠損または解析不能ならバックアップから復旧する。復旧不能な破損、未対応バージョン、型不一致は
InvalidDataException で処理を止める。Delete はそのスロットのバックアップも削除する。

設定は Boot で自動読込する。変更後は明示的に Save を呼ぶ。Reset は設定だけを削除して起動時の初期値へ戻す。
解像度は Editor では保存値だけを確認でき、プレイヤーで Screen.SetResolution を実行する。

```csharp
context.Settings.SetVolume(0.6f, 0.8f);
context.Settings.SetResolution(1280, 720, false);
// bindingId は Input Actions の個別バインディングの GUID
context.Settings.SetBinding(bindingId, "<Keyboard>/f");
context.Settings.Save();
```

## 時間とログ

context.Time.Scale = 0.5f でゲーム用の3種類の Tick に渡す時間を半分にする。シーン切り替えで1に戻る。
Elapsed は起動以降のゲーム時間、RealElapsed はポーズと遷移を含む unscaledDeltaTime の累計。
倍率は Unity の物理ステップや Animator に影響しない。
context.Log.Write(GameLogLevel.Info, "Scene", "Ready") の出力下限は Boot の AppBootstrap で
開発用とリリース用に指定する。初期値はそれぞれ Info と Error。Info はエディターと開発ビルドだけで出力する。Off は GameLogger の出力を止める。

## フェードと一時停止

Boot の AppBootstrap にある Fade Profiles で遷移先ごとに演出を指定する。
Fade Overlay には FadeCanvas の CanvasGroup、Fade Image には Black の Image、Fade Shader には SceneFade.shader を指定する。
FadeService を単独で生成する場合、マスクと色変更には画像とシェーダーを渡す。従来の3引数版は CanvasGroup の透明度だけを制御する。
同じ Destination が複数ある場合は先頭を使う。該当設定がない場合は Fade Seconds（初期値 0.25 秒）で黒にフェードする。

| Destination | 初期演出 | 片道 |
| --- | --- | --- |
| Title | Solid（黒） | 0.25 秒 |
| MainGame | Diagonal（紺） | 0.35 秒 |
| Result | Iris（暗い紫） | 0.45 秒 |

Cover は遷移前に画面を覆う演出、Reveal はロード後に画面を見せる演出。
それぞれの Seconds が 0 なら即時に切り替わる。Boot は覆われた状態から始まり、最初は Reveal のみ再生する。
Color は両方の共通色。Easing は横軸が経過時間、縦軸が進行度で、いずれも 0〜1。

- Solid は指定色へのフェード。白も指定できる。
- FromLeft、FromRight、FromTop、FromBottom は指定した辺から覆う。Reveal では反対の辺から見える。同じ向きに流し続けるには Cover と Reveal に逆の辺を指定する。
- Curtains は左右、Letterbox は上下から中央へ閉じる。Iris は中央の円を縮め、Diagonal は斜めに覆う。
- Blinds は横縞、Mosaic はタイル単位で切り替える。Divisions は縦の分割数。Softness は境界のぼかし幅。

FadeCanvas の全画面 Image を使い、実行時だけ専用マテリアルを割り当てる。シェーダーが使えない環境では Solid に切り替える。
SceneLoader は遷移を受理すると同時に入力を制限し、保存、暗転、ロード、明転の順に実行する。
TryLoad の戻り値は要求を受理したかを表す。処理中は IsLoading が true になる。
保存が失敗するとロードを開始せず、元の画面で再試行できる。
LoadSceneAsync はロード中だけ sceneLoaded を購読する。Bootstrap の初期化結果を確認し、成功時だけ明転する。読み込みの終了時に購読を解除し、ロード表示を一度閉じる。初期化失敗時も入力制限と遷移ロックを解除して例外を記録する。単独ロード完了後に元のシーンへ自動で戻る処理はない。Dispose は演出と待機を中断するが、Unity が開始したロード自体は停止しない。

MainGame の Esc（Input System の UI/Cancel）で一時停止と再開を切り替える。
コードからは context.Pause.SetPaused(true) を使う。PauseChanged は変更時だけ通知する。
一時停止中と遷移中は Tick、FixedTick、LateTick の配信を止める。
Time.timeScale は変更しないので、Unity の物理、Animator、音声は個別に制御する。
フェードは LitMotion 2.0.2 の UpdateIgnoreTimeScale で進める。遷移中止と破棄時には補間も止める。シーン初期化時にポーズを解除する。

## シーン用のアセットと非同期処理

SceneScope は画面表示に必要な UIService を最初に用意する。Scope.Assets と Scope.Pools はそれぞれ初回参照で生成し、同じシーン内で再利用する。使用しなかったサービスは生成しない。
SceneBootstrap の Scope.Own(disposable) に購読や破棄対象を登録する。終了時は Scope.Token をキャンセルし、登録と逆の順で利用側と UI を解放する。その後、取得順にかかわらずプール、アセットの順で解放する。破棄後に Scope.Assets や Scope.Pools を取得すると ObjectDisposedException になる。
SceneBootstrap の派生クラスから Scope.Assets を取得し、必要なクラスへ IAssetLoader として渡す。
以下は Addressables に登録済みのキーを使う例。

```csharp
var icon = await Scope.Assets.LoadAsync<Sprite>("ItemIcon", Scope.Token);
var hud = await Scope.Assets.InstantiateAsync("Hud", parent, Scope.Token);
```

取得済みのアセットは型とアドレスごとに保持する。生成物とハンドルは SceneBootstrap の
OnDestroy でまとめて解放するため、派生クラスは base.OnDestroy() を必ず呼ぶ。
常駐音声用の AssetLoader は SoundService が別に所有する。
非同期処理は原則 await する。イベントなどで待てない場合は
task.ForgetSafely(destroyCancellationToken, this) を使い、寿命終了によるキャンセル以外を記録する。

## Addressables で音声を再生する

Addressables Groups の BGM または SE に音源を追加し、プロジェクト内で重複しないアドレスを設定する。
グループ名はアドレスに自動付加されない。テスト用に次の2本を登録済み。

- Boot の AppBootstrap の Startup Music は `BGM_light_song`。起動時に一度再生し、シーンをまたいでループする。BGM の初期音量は 22% で、保存済みの設定があればそちらを優先する。
- Title の TitleBootstrap の Start Effect は `SE_test`。START でゲーム開始が受理されたときに一度鳴らす。

それぞれ Inspector でアドレスを差し替えられる。空欄にすると自動再生を無効にできる。

```csharp
await context.Sound.PlayMusicAsync("BGM_light_song", destroyCancellationToken);
await context.Sound.PlayEffectAsync("SE_test", destroyCancellationToken);
context.Sound.StopMusic();
```

初回再生時に AudioResource を取得し、AppBootstrap の破棄時に解放する。
Inspector の SE は複製元で、通常 SE とループ SE はともに常駐プールから
AudioSource を借りる。通常 SE は再生終了時に自動返却する。ループは AudioClip を指定して
戻り値を Dispose する。シーンに属するループは Scope.Own に登録するとシーン終了時に止まる。

```csharp
var loop = Scope.Own(await context.Sound.PlayLoopAsync("SE_Wind", Scope.Token));
loop.Dispose(); // 途中で止める場合
context.Sound.StopAllEffects();
context.Sound.CrossFade(nextMusic, 1.2f);
```

Game/Infrastructure/Resources/Game/GameAudio.mixer は Master 配下に BGM と SE を持つ。
出力は各 AudioSource の Inspector 指定を優先し、未指定なら実行時にグループ名で割り当てる。
AppBootstrap の Audio Mixer は必須。GameAudio.mixer または同名のグループを持つ別のミキサーを割り当てる。
音量設定は各 AudioSource に適用する。AppBootstrap.Update が `sound.Tick(clock.UnscaledDeltaTime)` を直接呼ぶ。ゲーム用 TickManager が止まるポーズ中やロード中も BGM のクロスフェードと SE の回収は進む。
常駐 SE のプールは AppBootstrap が所有する音声用 PoolService が管理する。終了時は SoundService が先に音源を停止・返却し、その後で音声用 PoolService がプールを破棄する。シーン用 Scope.Pools とは寿命が異なる。
Cross Fade Seconds の初期値は 0.75 秒。最初の曲は即再生する。

## シーンのプールと UI

シーンの初期化時にプレハブごとに一度だけプールを作成する。Rent の初期化は有効化より前に実行する。
capacity は返却済みオブジェクトの保持上限。貸出中のものもシーン終了時に破棄される。

```csharp
var bullets = Scope.Pools.Create(bulletPrefab, stageParent, capacity: 32);
var bullet = bullets.Rent(item => item.transform.position = spawnPosition);
bullets.Return(bullet);
```

SceneView の Screen には画面の CanvasGroup を指定する。表示の切り替えは UIService に集約する。ShowScreen と ShowPopup の第2引数には対応する View のルート GameObject を渡す。表示時は UI、次に View を有効にする。閉じるときは View を先に無効にして購読を解除する。Canvas やパネルだけを直接 SetActive で切り替えない。実行時の探索や自動追加は行わない。
ポップアップとダイアログには CanvasGroup を持つパネルを用意する。閉じる順番は後から開いたものが先。
Cancel 入力で最前面のパネルを閉じ、表示中は背面のボタンとシーン遷移を無効化する。

```csharp
Scope.UI.ShowScreen(mainPanel, mainView.gameObject);
Scope.UI.ShowPopup(optionsPanel, optionsView.gameObject);
Scope.UI.ShowDialog(confirmPanel, acceptButton, cancelButton, accepted =>
{
    if (accepted) context.Settings.Save();
});
Scope.UI.CloseTop(); // コードから閉じる場合
```

## ロード進捗・入力・マスターデータ

AppBootstrap が LoadingView と LoadingPresenter を生成する。従来の LoadingService の実装をこの2つに分け、SceneLoader は引き続き ILoadingService だけを参照する。暗転後に LoadingPresenter が進捗と表示開始時刻を管理し、LoadingView は Loading Delay（初期値 0.15 秒）を超えたときだけ
回転アイコン、進捗バー、パーセントを表示する。context.Loading.Progress は 0〜1 のシーン読み込み進捗。
シーンは従来どおりビルドリストから SceneManager で読み込む。

各シーンの SceneBootstrap に無効状態の InputSystemUIInputModule を割り当てる。InputHub.BindUI で実行時のアクションを共有し、UI とゲームの入力をキー変更中にまとめて停止する。詳しくは [入力規約](skills/unity-conventions/SKILL.md) を参照する。

context.Input.Device.CurrentValue は KeyboardMouse、Gamepad、Touch のいずれか。
直近のボタン入力や Move 操作で切り替わる。接続先を固定する機能ではない。
RebindAsync は個別バインディングの GUID を受け取り、Esc または CancelRebind で中止できる。

```csharp
Scope.Own(context.Input.Device.Subscribe(device => RefreshHints(device)));
if (await context.Input.RebindAsync(bindingId, Scope.Token))
    context.Settings.Save();
```

AppBootstrap の Master Data に ScriptableObject を登録すると、アセット名をキーに
context.MasterData.Get&lt;ItemTable&gt;("Items") で参照できる。名前の重複は不可。
未登録のデータは await context.MasterData.LoadAsync&lt;ItemTable&gt;("Items", Scope.Token) で
Addressables から取得してアプリ終了まで保持する。ItemTable はゲーム側で用意する型の例。

## 依存ライブラリ

UniTask 2.5.10 と UnityHFSM 2.3.0 は UPM の Git 依存。UnityHFSM は導入済みだが現行の基盤では未使用のため asmdef から参照しない。
R3 1.3.1、ZLinq 1.6.1、ZString 2.6.0 は NuGet の .NET Standard 2.1 向け DLL を
Assets/Plugins/NuGet に同梱する。依存バージョンは Tools/NuGet/packages.lock.json で固定する。
再取得する場合はプロジェクトルートで次を実行する。

```sh
dotnet restore Tools/NuGet/GamePackages.csproj --locked-mode
dotnet build Tools/NuGet/GamePackages.csproj --no-restore -t:SyncUnity
```
