# テンプレートの初期化と管理

## クローンしたリポジトリで初期化する

GitHub の **Use this template** で作ったリポジトリをクローンし、Unity を閉じた状態でルートから実行します。動作確認環境は Windows と PowerShell 7 です。

```powershell
.\New-Game.ps1 -InPlace -Name MoonQuest -Company MyStudio
```

`-InPlace` は現在のプロジェクトの `ProjectSettings/ProjectSettings.asset` を更新します。フォルダー名、Git 履歴、リモート、シーンやアセットの GUID は維持します。テンプレート原本では実行しないでください。

| 項目 | 初期化後の例 |
| --- | --- |
| Product Name / Company Name | MoonQuest / MyStudio |
| Standalone の識別子 | `com.mystudio.moonquest` |
| 製品 GUID | ゲーム単位で新規発行 |
| Unity Cloud | 元のプロジェクト・組織への紐付けなし |
| 初期シーン | `Assets/Game/Scenes/Boot.unity` |

名前は英字で始まる半角英数字50文字以内です。会社名を省略すると `DefaultCompany` になります。セーブ先が重複しないよう、ゲームごとに異なる製品名を使います。

初期化した設定をコミットして共有します。初期化済みの製品 GUID を検出した場合は再実行を中止します。チームの参加者はそのまま Unity Hub で開いてください。

## ローカルに独立したコピーを作る

GitHub を使わず、手元で別のゲームを作るときのコマンドです。

```powershell
.\New-Game.ps1 -Name MoonQuest -Company MyStudio -Parent "D:\Games"
```

既存の親フォルダーを指定します。省略時はテンプレートの隣に生成します。同名のフォルダーは上書きしません。実行元の Assets、Packages、ProjectSettings、規約、NuGet 復元ツールをコピーします。Git 履歴、Library、UserSettings はコピーしません。生成先で初期化も完了します。

## 初回の確認

1. Unity Hub で生成先を開き、Console にコンパイルエラーがないことを確認します。Git 依存の取得に失敗したら Git が実行できることとネット接続を確認します。
2. Boot から再生し、Title の設定画面を開閉します。MainGame で一時停止と再開を試し、Result から Title に戻ります。
3. Test Runner の EditMode で Game.Test を実行します。
4. ゲーム用に README と仕様書を更新します。起動や画面の規約は [開発ガイド](document/README.md) を参照してください。

## テンプレート管理者向け

- 最新の配布内容をデフォルトブランチに反映した後、GitHub の **Settings → General → Template repository** を有効にします。管理権限が必要です。[GitHub の設定手順](https://docs.github.com/en/repositories/creating-and-managing-repositories/creating-a-template-repository)
- GitHub のテンプレートには Git LFS のファイルを含められません。音源、DLL、フォント、画像は通常の Git バイナリとして管理します。公開前に `git lfs ls-files HEAD` で対象が残っていないことを確認します。
- 原本の製品 GUID は初期化の判定に使用します。変更するときは [New-Game.ps1](New-Game.ps1) の判定も合わせて更新してください。個別ゲームの Cloud 設定や IDE の個人設定を原本に含めないでください。
- 基盤を変更したら [基盤仕様書](document/GAME_FOUNDATION.md) とテストを更新します。作成済みのゲームに変更は自動配信されません。必要な修正だけを各ゲームに取り込みます。
