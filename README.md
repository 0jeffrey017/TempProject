# Unity Game Template

Unity 6.3 でゲームを作り始めるための GitHub テンプレートです。シーン遷移、設定画面、入力、音声、保存を組み込んだ「5秒チャレンジ」が動きます。作成したリポジトリでは [Assets/Game](Assets/Game/) 以下の基盤とゲームコードを自由に編集できます。

**対象環境**　Unity 6000.3.8f1 · URP 2D · Git · PowerShell 7（初期化用）

## 新しいゲームを作る

1. GitHub の **Use this template → Create a new repository** でゲーム用のリポジトリを作成します。通常はデフォルトブランチだけで十分です。
2. **作成したリポジトリ**をローカルにクローンします。Unity を開く前に、プロジェクト直下で PowerShell 7 を起動します。
3. 最初の担当者が一度だけ次のコマンドを実行します。ゲーム名と会社名は自分のものに変更してください。

   ```powershell
   .\New-Game.ps1 -InPlace -Name MoonQuest -Company MyStudio
   ```

4. 変更された `ProjectSettings/ProjectSettings.asset` を新しいリポジトリにコミットし、チームで共有します。参加者は初期化済みのリポジトリをクローンして次の手順から始めます。
5. Unity Hub でリポジトリのルートを追加し、Unity 6000.3.8f1 で開きます。初回は Git とネット接続が必要です。
6. [Boot.unity](Assets/Game/Scenes/Boot.unity) を開いて再生します。

> [!TIP]
> ローカルに別フォルダーを作る場合は `-InPlace` を省略します。オプション、初期化の確認方法、テンプレート管理者向けの設定は [TEMPLATE.md](TEMPLATE.md) にまとめています。

## サンプルで動作を確認する

```mermaid
flowchart LR
    Boot --> Title
    Title -->|SETTINGS| Settings[設定画面]
    Settings -->|閉じる| Title
    Title -->|START| MainGame
    MainGame -->|FINISH| Result
    Result -->|BACK TO TITLE| Title
```

Title で音量、解像度、キー設定を確認します。START を押し、5秒を目安に FINISH を押すと、Result に秒数と判定が表示されます。目標時間と許容範囲は [TimingRule.cs](Assets/Game/Core/MainGame/TimingRule.cs) で変更できます。

## 使える機能

| 分野 | 主な機能 |
| --- | --- |
| 起動・更新 | AppBootstrap、SceneLoader、TickManager、シーン単位の登録と解放 |
| UI・演出 | UIService、設定画面、ダイアログ、フェード、ロード進捗 |
| 入力・音声 | Input System、キー再割り当て、AudioMixer、BGM クロスフェード、SE プール |
| データ・アセット | セーブ、設定復元、Addressables、マスターデータ、オブジェクトプール |

外部パッケージは [Packages/manifest.json](Packages/manifest.json) に定義しています。R3、ZLinq、ZString と依存 DLL は [Assets/Plugins/NuGet](Assets/Plugins/NuGet/) に含まれます。基盤の追加インストールは不要です。

## コードの入口

| アセンブリ | 役割 |
| --- | --- |
| [Game.Core](Assets/Game/Core/) | 純粋な C# のゲームルール、計算、共通契約 |
| [Game.Presenter](Assets/Game/Presenter/) | 入力、ルール、画面更新、保存、遷移の仲介 |
| [Game.View](Assets/Game/View/) | 表示と UI 操作の通知 |
| [Game.Infrastructure](Assets/Game/Infrastructure/) | 入力機器、音声、保存先、アセットの実装 |
| [Game.Bootstrap](Assets/Game/Bootstrap/) | 起動と依存関係の組み立て |
| [Game.Test](Assets/Game/Test/) | Editor の EditMode テスト |

Bootstrap と View は別々のルート GameObject に配置します。UI 部品は Inspector で参照し、定期処理は AppBootstrap から TickManager に渡します。

## 開発者と AI 向け資料

- [開発規約と読む順番](document/README.md)
- [基盤仕様・サービスの使用例](document/GAME_FOUNDATION.md)
- [AI エージェントへの指示](AGENTS.md)

AI に作業を依頼するときは、リポジトリ直下を作業フォルダーにします。AGENTS.md を自動で読まないツールには、最初に `document/README.md` を指定してください。
