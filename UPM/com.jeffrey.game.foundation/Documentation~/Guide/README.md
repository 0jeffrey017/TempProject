# Game Foundation を使う

このガイドは UPM 版 `com.jeffrey.game.foundation` を追加したプロジェクト向けです。**AI は基盤を使う作業の前に、このページと[実装規約](AI.md)を読み、導入先の指示と既存コードを確認してください。** テンプレート版とはフォルダー構成と起動方法が異なります。

## 最初に選ぶこと

| 目的 | 最初の操作 |
| --- | --- |
| 一部のサービスだけを使う | 利用側の asmdef に必要なアセンブリを追加する。シーン登録は不要 |
| 動く画面を確認する | 下の「サンプルを動かす」を実行する |
| チームや AI と資料を共有する | **Tools → Game Foundation → Getting Started** で資料を書き出す |

### サンプルを動かす

URP 17、Input System、TMP Essential Resources を用意します。**Tools → Game Foundation** から以下の順で操作します。

1. **Import Samples** で Game Flow を `Assets/Samples/Game Foundation/<バージョン>/Game Flow/` に取り込みます。
2. **Setup Project** で Boot、Title、MainGame、Result をビルドリストの末尾に追加します。同名のシーンがあれば自動登録を中止します。既存のシーンを上書きせず、競合する場合は検証用プロジェクトで試してください。
3. **Validate Project** で登録を確認します。サンプルの `Scenes/Boot.unity` を開いて再生します。UPM 版は再生開始シーンを固定しません。
4. Title で設定の開閉を確認し、MainGame で5秒を目安に終了します。Result の表示を確認し、Title に戻ります。

BGM と SE のアドレスは初期状態で空です。音を出す場合は既存の Addressables キーを Boot の Startup Music と Title の Start Effect に設定します。サンプルは `game-foundation-demo.json` に保存します。

## 例1　シーンを使わずに時間を計測する

利用側の asmdef に `Game.Core` を追加します。次の例は呼び出し元が渡す秒数を合計します。既存ゲームの更新処理や EditMode テストから使えます。

```csharp
using Game.Core;

var ticks = new TickManager();
var timer = new RoundTimer();
using (ticks.Register(timer))
{
    ticks.Tick(0.25f);
    ticks.Tick(0.75f);
}
// timer.Seconds は 1。using を抜けた後は登録が解除される。
```

`using Game.Core;` はファイル先頭に、残りの処理はメソッド内に置きます。AppBootstrap で起動している場合は既存の TickManager を使います。

## 例2　MainGame に処理を追加する

サンプルの `Bootstrap/Scenes/MainGameBootstrap.cs` を起点に読みます。`CreatePresenter` 内の次の2行でタイマーを生成し、シーンの更新対象に登録しています。

```csharp
var timer = new RoundTimer();
Scope.RegisterTick(timer);
```

同じ timer を MainGamePresenter に渡します。登録はシーン終了時に SceneScope が解除します。既存のタイマーを二重登録しないでください。

| 変更したいもの | 参照するコード |
| --- | --- |
| 目標秒数・成功判定 | サンプルの Core/MainGame/TimingRule.cs |
| ポーズ・終了条件・結果の受け渡し | サンプルの Presenter/MainGame/MainGamePresenter.cs |
| ボタン・案内文 | サンプルの View/MainGame とシーンの MainGameView の Inspector |
| 設定操作と復元 | パッケージの Runtime/Presenter/Settings と Runtime/Core/Settings |
| 音源や入力の処理 | パッケージの Runtime/Infrastructure/Audio と Input |

## サービスを使う場所

SceneBootstrap の `CreatePresenter` は `AppContext context` とシーンごとの `Scope` を利用できます。Presenter には必要な機能だけを渡します。

| 目的 | API | 注意点 |
| --- | --- | --- |
| シーン切り替え | `context.Scenes.TryLoad(SceneId.Result)` | 標準の SceneId は Title、MainGame、Result。記録付きなら SceneContext.Result を使う |
| ポップアップ | `Scope.UI.ShowPopup(panel, viewRoot)` | CanvasGroup と独立した View の GameObject を一緒に渡す |
| SE | `context.Sound.PlayEffectByKey(key, Scope.Token)` | Addressables 登録済みのキーを使う |
| アセット | `Scope.Assets.LoadAsync<T>(key, Scope.Token)` | T は UnityEngine.Object 派生型。シーン終了時に解放される |
| プール | `Scope.Pools.Create(prefab, parent)` | Rent した要素は同じプールへ Return する |
| 購読の解除 | `Scope.Own(subscription)` | シーンの寿命を持つ IDisposable を渡す |

## AI に作業を依頼する

**Getting Started → AI への依頼文をコピー** でガイドの参照先を取得し、目的と完了条件を追記します。チームで使う場合は `document/GameFoundation/` を書き出して共有します。AGENTS.md を読まないツールにはガイドを直接指定します。

> Game Foundation のサンプルで目標時間を5秒から10秒に変えてください。既存の判定ロジックを確認し、案内文と結果判定の両方が10秒を使うことをテストしてください。変更したファイルと確認結果を教えてください。

導入先で追記した変更点は別ファイルに記録してください。パッケージ更新後は新旧の資料を比較してから統合します。削除時は不要になった共有資料と AGENTS.md の Game Foundation の案内も確認してください。
