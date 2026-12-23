# Game Foundation を使う実装の規約

この資料は Game Foundation に関わる変更に適用します。導入先の規約とユーザーの依頼を優先し、既存の別システムに基盤の設計を一律に適用しないでください。

## 作業前

1. 導入先の AGENTS.md と開発規約、[導入先ガイド](README.md) を確認します。
2. [Unity 規約](skills/unity-conventions/SKILL.md)、[Unity と C# の境界](skills/oop-architect/references/unity.md)、[OOP 設計規約](skills/oop-architect/SKILL.md) を読みます。
3. Packages/manifest.json と packages-lock.json で実際の導入版を確認します。Unity 上のパスは `Packages/com.jeffrey.game.foundation/Runtime/` です。Git または tarball で導入した場合、実ファイルは通常 `Library/PackageCache/com.jeffrey.game.foundation@*/Runtime/` にあります。サンプルは任意なので存在を確認します。
4. 既存の asmdef、起動元、Inspector 参照、所有者と破棄タイミングを確認します。導入先のゲームコードを変更し、PackageCache、生成された GameInput、配布元のサンプルを直接編集しません。サンプル自体の変更を依頼された場合は Assets に取り込んだコピーを編集します。

## 設計の判断基準

- 基盤の Game.Core は Unity に依存しません。ゲーム固有の計算とルールは導入先の純粋な C# クラスに置き、EditMode で検証します。
- View は表示と UI 操作通知を担当します。ISceneView とシーン固有の契約を分け、Presenter がルールの実行と表示を仲介します。Presenter に AppContext や具体的なサービス一式を渡しません。
- Game.Infrastructure はファイル、入力、音声、アセットの実装です。シーンの Bootstrap は初期化と依存関係の組み立てを担当します。サービスだけを使うプロジェクトに Boot の導入を強制しません。
- 標準の起動構成では Bootstrap と View を独立したルート GameObject に置きます。SceneLoader が有効な SceneBootstrap を1つだけ見つけて初期化します。画面の表示と View の入力購読は UIService で連動させます。
- AppBootstrap の更新ループを使う場合は Scope.RegisterTick、Scope.Own、Scope.Token で更新、購読、非同期処理の寿命をシーンに合わせます。
- シーン追加を依頼されたら、固定の SceneId と既存の遷移方式を先に確認します。ビルドリストへの追加だけでは列挙型に新しい遷移先は増えません。

## 完了時

変更した挙動に対応するテストを実行します。画面を変更した場合は入力の二重登録、再表示、シーン遷移後の解除も確認します。変更ファイル、Inspector 設定、実施したテスト、未確認事項を報告します。
