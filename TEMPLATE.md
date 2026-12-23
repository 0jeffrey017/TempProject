# Unity ゲーム基盤テンプレート

Unity **6000.3.8f1** 用。Windows、PowerShell 7（pwsh）、Git、初回のネット接続が必要です。ZIP を展開し、`New-Game.ps1` があるフォルダーで PowerShell 7 を開いて実行します。

```powershell
.\New-Game.ps1 -Name MoonQuest -Company MyStudio
```

同じ親フォルダーに `MoonQuest` ができます。Unity Hub で作成先のフォルダーを追加し、初回のインポートが終わったら `Assets/Game/Scenes/Boot.unity` を開いて再生します。

## 含まれるもの

- URP 2D、Input System、Addressables、uGUI、UniTask、LitMotion、UnityHFSM、NuGetForUnity のパッケージ設定
- R3、ZLinq、ZString と依存 DLL、テスト用 BGM・SE、AudioMixer
- 5つの実行用アセンブリと Editor 用の Game.Test、4シーン、設定画面、開発規約

基盤と R3 は含まれています。Game Foundation の `.tgz` を重ねてインストールするとアセンブリが重複します。

## 生成先と初期設定

- 名前は英字で始まる半角英数字で、50文字までです。`-Company` を省略すると `DefaultCompany` になります。保存先を分けるためゲームごとに異なる名前を使ってください。
- 別の場所に作る場合は既存の親フォルダーを `-Parent "D:\Games"` で指定します。同名のフォルダーは上書きしません。
- 生成時に製品 GUID を更新し、Standalone の識別子を `com.mystudio.moonquest` の形式に設定します。Unity Cloud の紐付けは引き継ぎません。
- このスクリプトは実行元の現在の Assets、Packages、ProjectSettings を複製します。次のゲームも元のテンプレートから作成してください。Git 履歴、Library、UserSettings は含みません。

## 動作確認と差し替え

Title で設定を開閉してから MainGame に進み、5秒を目安に終了ボタンを押すと Result に結果が出ます。再度決定すると Title に戻ります。サンプルの判定は [TimingRule](Assets/Game/Core/MainGame/TimingRule.cs)、表示と進行は [Presenter](Assets/Game/Presenter/) と [View](Assets/Game/View/)、音源は [Data/Sound](Assets/Data/Sound/) から差し替えられます。

Bootstrap と View は別々のルートに置きます。詳細は [開発規約](document/README.md) と [基盤仕様書](document/GAME_FOUNDATION.md) を参照してください。
