# 起動中のUnity EditorからWindowsビルド

Unity CLI 1.0.1 / com.unity.pipeline 1.0.0。対象プロジェクトを通常のUnity Editorで開き、Play Modeを終了して使う。
ビルド対象は既存EditorBuildSettingsの有効なScene。現在はSatoKotaVerticalSliceとtest。保存済みの内容をビルドするため、必要な編集は先に保存する。

## 接続確認
```powershell
unity status --project-path E:/Work/Sweet/GitHub/NNN --format json
```
NNNがreadyであることを確認する。複数Editorを開いていても、必ずproject-pathを指定する。

## 設定検証（ビルドなし）
```powershell
unity command build run --dry-run --target StandaloneWindows64 --output-path Builds/Windows/NNN.exe --project-path E:/Work/Sweet/GitHub/NNN --caller plugin --skill unity-cli --format json
```

## ビルド開始
```powershell
unity command build run --confirm --target StandaloneWindows64 --output-path Builds/Windows/NNN.exe --project-path E:/Work/Sweet/GitHub/NNN --caller plugin --skill unity-cli --format json
```
queuedは受付完了であり、ビルド成功ではない。次のコマンドで同じbuildIdの完了を確認する。

## 結果確認
```powershell
unity command build status --project-path E:/Work/Sweet/GitHub/NNN --caller plugin --skill unity-cli --format json
```
completedとBuildReportの成功結果を確認する。失敗時はerrorsを確認する。
出力先：E:/Work/Sweet/GitHub/NNN/Builds/Windows/NNN.exe

これはPipeline標準の非同期ビルドコマンド。新たなEditorプロセスを起動せず、現在のEditor内でBuildPipelineを実行する。ビルド中はEditorの操作がブロックされるが、完了後もEditorは開いたまま。通常のunity build（別プロセスのバッチビルド）と取り違えないこと。
専用C#、EditorApplication.Exit、ビルドターゲットの自動切替、Sceneリストの書き換えは追加していない。

## 導入時の変更（2026-11-18）
- Packages/manifest.json、packages-lock.json：Pipeline 1.0.0と依存パッケージ。
- Assets/ithappy/Creative_Characters_FREE/Scripts/Editor/ithappy.Creative_Characters_FREE.Editor.asmdef（およびmeta）：EditorフォルダーをEditor限定アセンブリとして分離。親asmdefがPlayerへEditorコードを含めていた問題を修正。
- Assets/AnimX Animals/_Common/Scripts/QuickAnimSetting.cs：EditorWindow全体をUNITY_EDITORガードで囲む。PlayerでUnityEditor型が解決できない問題を修正。
- 本手順書とoutputs/pipeline-build-status.json（最後に取得した構造化BuildReport）。

Editorの再起動や終了は行わず導入した。追加asmdefとガード後のEditor再コンパイルはエラーなし。
- Assets/_GameLib/Scripts/Util/HapticManager.cs：Handheld.Vibrateをモバイル実機限定にし、WindowsでモバイルAPIが見つからないコンパイルエラーを修正。

## 実ビルド検証結果
- Build ID: build_5142c74138f3
- Windows Standalone64: Succeeded / errors 0 / warnings 83。
- Builds/Windows/NNN.exeの生成を確認。
- 完了後のNNN Editorは同じPID 47436でready。Editorを終了・再起動せずビルド成功。
- 警告には非推奨FindObjectOfTypeとResources/NNNTestDataのBenchmark AssetのMissing Script等が含まれる。警告の全明細はpipeline-build-status.jsonに記録。今回の導入範囲では修正していない。
- Playerの起動・ゲームの完走は未検証。Simulation回帰は今回未実施。
