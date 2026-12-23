# Game Foundation 1.0.0 のインストール

既存の Unity 6000.3 プロジェクト向けです。導入前に作業を保存し、ソース管理で変更を戻せる状態にしてください。新規用テンプレートには同じ基盤が含まれているので追加は不要です。

## パッケージの内容

| 導入対象 | 追加されるもの |
| --- | --- |
| `com.jeffrey.game.foundation-1.0.0.tgz` | Game.Core、Game.View、Game.Presenter、Game.Infrastructure、Game.Bootstrap、Editor メニュー、ミキサー、フェード用シェーダー、テスト |
| `com.jeffrey.game.foundation.r3-1.3.1.tgz` | R3 とその依存 DLL、ライセンス文書。すでに R3 を管理している場合は省略 |
| Game Flow サンプル | 任意で取り込む4シーン、入力アセット、5秒チャレンジのコード、設定画面の配線とテスト |

本体は Input System 1.18.0、Addressables 5.0.0、uGUI 2.0.0、Unity の Audio・JSON モジュールを依存として宣言しています。既存プロジェクトのバージョンとの互換性を確認してください。基盤の各アセンブリと同じ名前の asmdef がある場合は、重複を解消してから導入します。

## 1. 導入方法を選ぶ

**Git URL で導入する場合** はファイルのダウンロードを省略し、手順2に進みます。GitHub のリポジトリにアクセスできる環境で、各 URL の `?path=` 以降も含めて貼り付けます。`#main` は main ブランチを指定します。特定の版に固定する場合は `main` を対象のコミット SHA に置き換えます。

**tarball で導入する場合** は以下の準備をします。同じパッケージに両方の方式を使う必要はありません。

GitHub のファイル一覧から本体と、必要なら R3 補助パッケージをダウンロードします。チーム開発では、たとえばプロジェクト直下に `LocalPackages` を作り、そこに `.tgz` のまま保存します。インストール後もその場所に保管します。

```text
MyGame/
├── Assets/
├── LocalPackages/
│   ├── com.jeffrey.game.foundation-1.0.0.tgz
│   └── com.jeffrey.game.foundation.r3-1.3.1.tgz
├── Packages/
└── ProjectSettings/
```

## 2. 依存ライブラリを追加する

Git が使える環境で **Window → Package Manager → ＋ → Install package from git URL** を開き、未導入の URL を1つずつ貼り付けます。

**UniTask 2.5.10**

```text
https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.10
```

**LitMotion 2.0.2**

```text
https://github.com/AnnulusGames/LitMotion.git?path=src/LitMotion/Assets/LitMotion#v2.0.2
```

**R3 1.3.1**

- R3 と依存 DLL が未導入の場合は **＋ → Install package from git URL** で次の URL を追加します。tarball 方式なら **Install package from tarball** で `com.jeffrey.game.foundation.r3-1.3.1.tgz` を選択します。
- NuGet などで R3 や依存 DLL を管理している場合は、その方法で R3 1.3.1 と必要な依存関係をそろえ、補助パッケージは省略します。

```text
https://github.com/0jeffrey017/TempProject.git?path=/UPM/com.jeffrey.game.foundation.r3#main
```

## 3. 本体を追加する

1. **＋ → Install package from git URL** で次の URL を追加します。tarball 方式なら **Install package from tarball** で `com.jeffrey.game.foundation-1.0.0.tgz` を選択します。

   ```text
   https://github.com/0jeffrey017/TempProject.git?path=/UPM/com.jeffrey.game.foundation#main
   ```

2. コンパイルが終わったら、Package Manager に **Game Foundation**、メニューに **Tools → Game Foundation** が表示されることを確認します。
3. チームで共有する場合は `Packages/manifest.json` と `Packages/packages-lock.json` を管理します。tarball 方式では `.tgz` も共有し、参照が個人のダウンロードフォルダーを指していないか確認します。

**サービスだけ使う場合はここで完了です。** 利用側の asmdef で必要なアセンブリを参照します。たとえば TickManager は Game.Core、UIService は Game.View にあります。インストールだけでシーンの起動や入力の初期化は行いません。

## 4. 開発者と AI に使い方を共有する

**Tools → Game Foundation → Getting Started** を開きます。サンプルは不要です。インストールだけで導入先の文書や AI 設定が書き換わることはありません。

| 操作 | 結果 |
| --- | --- |
| 開発ガイドを開く | パッケージ内の利用例、各サービスの使い方、実装規約を参照できます |
| AI への依頼文をコピー | チャットに貼り付け、作りたい機能と完了条件を追記します |
| 資料だけを書き出す | プロジェクトの `document/GameFoundation/` にガイド、AI 向け規約、Unity・OOP の規約をコピーします |
| 資料を書き出して AGENTS.md に案内を追加 | 上記に加え、ルートの AGENTS.md にガイドを先に読む案内を追加します。既存の指示を保持し、同じ案内の重複を防ぎます |

チームで使う場合は書き出した資料と、追加した場合は AGENTS.md をコミットします。AGENTS.md に対応しない AI には `document/GameFoundation/README.md` を直接指定してください。パッケージ更新時に既存の資料と差があれば上書きせず停止します。最新のガイドを開いて差分を確認してください。

## 5. サンプルを動かす場合

URP 17 のプロジェクトで Input System を有効にします。TMP の標準フォントがない場合は **Window → TextMeshPro → Import TMP Essential Resources** を実行します。

**Tools → Game Foundation** から次の順で操作します。

| メニュー | 処理 |
| --- | --- |
| Import Samples | Game Flow を `Assets/Samples/Game Foundation/1.0.0/Game Flow/` に取り込みます。既存のサンプルは上書きしません |
| Setup Project | ビルドリストの末尾に未登録の Boot、Title、MainGame、Result を追加します。既存の並び順は保持します |
| Validate Project | サンプルのシーン、TMP 標準フォント、シーン登録を確認し、Console に結果を表示します |

Package Manager の **Samples → Game Flow → Import** でも取り込めます。同名の別シーンや無効な登録があれば Setup Project は中止します。独自のビルドプロファイルを使う場合はそのシーンリストも確認してください。

サンプル内の `Scenes/Boot.unity` を開いて再生します。Title で設定を開閉し、MainGame で開始から5秒を目安に終了します。Result に判定が出て、決定で Title に戻れば動作確認は完了です。

- UPM 版は既存の再生開始シーンを変更しません。標準の SceneId は Title、MainGame、Result の3種類です。
- サンプルの保存先は `Application.persistentDataPath` 内の `game-foundation-demo.json` です。
- 既存の Addressables グループは変更しません。音を使う場合は登録済みのキーを Boot の AppBootstrap の **Startup Music** と Title の TitleBootstrap の **Start Effect** に指定します。

## トラブルシューティング

| 症状 | 確認すること |
| --- | --- |
| Git URL を追加できない | Git とリポジトリへのアクセス権を確認します。指定ブランチに対象の UPM フォルダーと package.json があるか確認してください |
| DLL やアセンブリが重複する | テンプレートとの二重導入、または NuGet と R3 補助パッケージの重複を確認します |
| Tools メニューが出ない | Console の最初のコンパイルエラーを開き、UniTask、LitMotion、R3 の導入状況を確認します |
| Title が読み込めない | Validate Project を実行し、ビルドリストの同名シーンと有効状態、再生元が Boot かを確認します |

## 更新と削除

- **更新**　サンプルを編集している場合は変更を退避します。Git 方式では更新先のコミット SHA を指定した URL を追加します。tarball 方式では新しい版を別ファイルとして保管し、Install package from tarball で追加します。取り込み済みのサンプルは別途更新します。同じ GUID の新旧サンプルを併存させないでください。
- **削除**　追加したサンプルのシーン登録、サンプルフォルダー、自作コードの基盤参照を先に外します。次に Package Manager で Game Foundation を Remove します。補助パッケージや依存ライブラリは、他のコードが使っていない場合に限り削除します。
