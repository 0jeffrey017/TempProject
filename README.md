# Game Foundation for Unity

Unity 6.3 向けのゲーム開発基盤です。シーン遷移、入力、音声、セーブ、設定画面をまとめて使えます。付属の「5秒チャレンジ」では、ゲーム開始からリザルト表示までの処理を追えます。

**対象環境**　Unity 6000.3.8f1 ｜ **UPM**　`com.jeffrey.game.foundation` 1.0.0

## どちらを使うか

| 目的 | ダウンロード | 手順 |
| --- | --- | --- |
| 新しいゲームを作る | [UnityGameTemplate.zip](./UnityGameTemplate.zip) | [テンプレートから生成](./TEMPLATE.md) |
| 既存プロジェクトに基盤を追加する | [com.jeffrey.game.foundation-1.0.0.tgz](./com.jeffrey.game.foundation-1.0.0.tgz) | [UPM 導入ガイド](./document/UPM.md) |
| 既存プロジェクトに R3 と依存 DLL がない | [com.jeffrey.game.foundation.r3-1.3.1.tgz](./com.jeffrey.game.foundation.r3-1.3.1.tgz) | UPM 本体より先に追加 |

既存プロジェクトには [Git URL から直接追加](#既存プロジェクトにインストールする) できます。ファイルを使う場合は GitHub で **Download raw file** から保存します。ZIP は展開し、`.tgz` はそのまま使います。

> [!IMPORTANT]
> テンプレートには基盤と R3 が含まれています。同じプロジェクトにテンプレート版と UPM 版を重ねるとアセンブリが重複します。

## 新規プロジェクトを作る

1. Unity Hub で Unity 6000.3.8f1 を用意し、Git と PowerShell 7 をインストールします。
2. ZIP を展開し、`New-Game.ps1` があるフォルダーで以下を実行します。

   ```powershell
   .\New-Game.ps1 -Name MoonQuest -Company MyStudio
   ```

3. テンプレートと同じ階層にできた `MoonQuest` を Unity Hub に追加します。初回のパッケージ取得にはネット接続が必要です。
4. `Assets/Game/Scenes/Boot.unity` を開いて再生します。

製品 GUID は生成ごとに変わり、元の Unity Cloud 設定と Git 履歴は引き継ぎません。[保存先や名前の指定方法](./TEMPLATE.md)も確認できます。

## 既存プロジェクトにインストールする

Unity の **Window → Package Manager** で左上の **＋** から追加します。すでに導入済みの依存ライブラリは重複させないでください。

1. **Install package from git URL** で以下の URL を1つずつ追加します。

   **UniTask 2.5.10**
   ```text
   https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.10
   ```

   **LitMotion 2.0.2**
   ```text
   https://github.com/AnnulusGames/LitMotion.git?path=src/LitMotion/Assets/LitMotion#v2.0.2
   ```

2. R3 と依存 DLL が未導入の場合だけ、同じ **Install package from git URL** で補助パッケージを追加します。

   ```text
   https://github.com/0jeffrey017/TempProject.git?path=/UPM/com.jeffrey.game.foundation.r3#main
   ```

3. 同じ操作で **Game Foundation 本体** を追加します。

   ```text
   https://github.com/0jeffrey017/TempProject.git?path=/UPM/com.jeffrey.game.foundation#main
   ```

コンパイル後に **Tools → Game Foundation** が表示されます。基盤のみならここまでです。手順2と3は **Install package from tarball** で対応する `.tgz` を選んでも導入できます。[依存関係・サンプル・更新と削除](./document/UPM.md)を参照してください。

## 導入後にチームや AI と使う

Unity で **Tools → Game Foundation → Getting Started** を開くと、開発ガイドの閲覧、AI への依頼文のコピー、規約の書き出しができます。チームで共有するときは、書き出した `document/GameFoundation/` をソース管理に含めます。必要に応じて、既存の `AGENTS.md` にガイドへの案内を追加できます。

[開発ガイド](./UPM/com.jeffrey.game.foundation/Documentation~/Guide/README.md) · [AI 向け実装規約](./UPM/com.jeffrey.game.foundation/Documentation~/Guide/AI.md)

## インストールされる機能

| 分野 | 主な機能 |
| --- | --- |
| 起動と更新 | AppBootstrap、SceneLoader、シーン単位の破棄管理、TickManager |
| 画面と演出 | UIService、ダイアログ、フェード、ロード進捗 |
| 入力と設定 | Input System、デバイス切り替え、キー変更、音量・解像度の設定 |
| 音声 | AudioMixer、BGM クロスフェード、SE プール、ループ再生 |
| データとアセット | セーブ、設定の復元、Addressables、マスターデータ、オブジェクトプール |

### サンプルを動かす

テンプレートには4シーンとテスト音源が含まれます。UPM では URP 17 と TMP Essential Resources を用意し、**Tools → Game Foundation** の **Import Samples → Setup Project → Validate Project** を順に実行します。最後にサンプルの `Boot.unity` を開いて再生します。

```mermaid
flowchart LR
    Boot --> Title
    Title -->|設定| Settings[設定画面]
    Settings -->|閉じる| Title
    Title -->|開始| MainGame
    MainGame -->|終了| Result
    Result -->|決定| Title
```

UPM 版は再生開始シーンを自動変更しません。**Setup Project** を選んだときだけビルドリストにシーンを追加します。音源のアドレスは空なので、必要に応じて設定してください。

## コードの構成

| アセンブリ | 責務 |
| --- | --- |
| [Game.Core](./Assets/Game/Core/) | Unity に依存しないルール、計算、共通インターフェース |
| [Game.Presenter](./Assets/Game/Presenter/) | 入力、ルール、画面更新、保存、遷移の仲介 |
| [Game.View](./Assets/Game/View/) | 表示、UI 操作の通知 |
| [Game.Infrastructure](./Assets/Game/Infrastructure/) | ファイル、入力機器、音声、アセットの実装 |
| [Game.Bootstrap](./Assets/Game/Bootstrap/) | サービスの初期化と依存関係の組み立て |
| [Game.Test](./Assets/Game/Test/) | Editor 用の EditMode テスト |

Bootstrap と View はそれぞれ専用のルート GameObject に配置し、UI 部品を Inspector から参照します。更新処理は AppBootstrap に集約します。

[開発規約](./document/README.md) · [基盤仕様書](./document/GAME_FOUNDATION.md) · [配布ファイルの再生成とテスト](./Tools/README.md)
