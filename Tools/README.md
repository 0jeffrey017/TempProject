# 配布ファイルの更新

配布元のプロジェクトで Unity の変更を保存し、PowerShell 7.2 以降でルートから実行します。Windows の tar.exe を使用します。

```powershell
.\Tools\Export-Foundation.ps1 -Output .\Builds\Release01 -SyncGitPackages
```

未使用の出力先を指定してください。出力先の直下に次の3ファイルと作業用ディレクトリができます。元のプロジェクトにはパッケージをインストールしません。

`-SyncGitPackages` は同じ配布内容をリポジトリの `UPM/` にも反映します。ここは生成先なので直接編集しません。古いファイルが残っている場合はエラーに表示されたパスを確認してください。配布時は `UPM/.gitattributes` と両パッケージの全ファイルを含めてコミットし、URL が指すブランチに反映します。ローカルでアーカイブだけを作る場合はこのオプションを省略します。

| 配布物 | 用途 |
| --- | --- |
| UnityGameTemplate.zip | [新規プロジェクトの生成](../TEMPLATE.md) |
| com.jeffrey.game.foundation-1.0.0.tgz | [既存プロジェクトへの導入](../document/UPM.md) |
| com.jeffrey.game.foundation.r3-1.3.1.tgz | R3 と依存 DLL が未導入の場合の補助パッケージ |

基盤コードの編集元は Assets/Game です。UPM 版は5つの実行用アセンブリを Runtime に、ゲーム固有の処理を Samples~ に分けます。Editor メニューとパッケージ定義は Tools/Foundation で管理します。リリースごとに package.json の version を更新し、依存 DLL のバージョンを変更するときはエクスポート処理、ライセンス、導入手順も確認します。

## 配布前の確認

- 新規用は ZIP の展開先から New-Game.ps1 を実行し、製品名、Cloud 設定、Boot からの遷移を確認します。
- UPM は別プロジェクトで tgz を導入します。Import Samples 実行前に再生開始シーンとビルドリストが変わらないことを確認します。
- Game Flow の取り込み後に Setup Project を2回実行し、4シーンの重複がないことを確認します。同名の既存シーンがある場合は上書きしません。
- サンプルのテストは EditMode で実行します。パッケージ内部のテストも実行する場合は検証専用プロジェクトでパッケージを埋め込み、Game.Test のテストを実行します。Tests の asmdef を Assets に重複コピーしないでください。
