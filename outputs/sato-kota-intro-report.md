# 佐藤×コタ DAY1–3 導入フロー改修

対象ブランチ: `codex/event-presentation-v02`。2026-09-27 検証。未コミット。

## 1. 変更ファイル

- `Assets/Scripts/NNN/Observation/SatoKotaObservationFactory.cs`: 導入イベント・SceneId・通常観察の開始条件。
- `Assets/Scripts/NNN/Observation/ObservationDefinitions.cs`, `ObservationSimulation.cs`: 原子的な関係状態変更の事前検証。
- `Assets/Scripts/NNN/Playable/SatoKotaIntroPresentation.cs`（新規）: 導入のStage / Stepデータ。
- `Assets/Scripts/NNN/Editor/SatoKotaIntroSceneSetup.cs`（新規）: 既存Sceneへ導入背景・Marker・用品を追加する更新処理。
- `Assets/Scripts/NNN/Editor/SatoKotaPlayableSceneBuilder.cs`: 新規生成時にも導入設定を適用。
- `Assets/Scripts/NNN/Playable/ObservationPresentationDefinition.cs`, `ObservationScenePresenter.cs`, `ObservationPropView.cs`: DAY STARTの舞台プレビュー、準備状態の値コピー、用品表示、背景ラベル。
- `Assets/Scripts/NNN/Playable/SatoHachiPlayableController.cs`, `SatoHachiPlayableUI.cs`: 上記の接続と場所表示。
- `Assets/Scripts/NNN/Playable/SatoKotaInsightFactory.cs`: DAY2・3の観察事実を新しい流れへ更新。
- `Assets/Scripts/NNN/Editor/CohabitationStateVerification.cs`, `SatoKotaVerification.cs`, `SatoKotaPlayableVerification.cs`: 状態・導入・Scene単位の検証。
- `Assets/Playable/Kota/SatoKotaPresentation.asset`, `Assets/Scenes/SatoKotaVerticalSlice.unity`: 保存済み演出・Sceneを更新。
- `Assets/Playable/Kota/Intro{Blue,Cream,Night,Road,Wall,Wood}.mat`（新規、各meta含む）: 仮背景・用品素材。新規C#にもmetaを追加。
- `outputs/sato-kota-insight-displays.md`: 検証出力を更新。本報告書を追加。

既存のActor・Camera・UI配置を保持し、Scene全体の再生成はしていない。UserSettingsのLayoutファイルは成果物の対象外。

## 2. DAY1のScene構成

`KOTA_FIRST_CONTACT / STREET`の1場面。帰宅中の佐藤 → コタが見る → 足元へ近づく → 匂いを嗅ぐ → すり寄る → 佐藤がしゃがむ。入室・用品準備・同居開始は発生しない。CAT REPORTは「近く、平気。」を維持。

## 3. DAY1の場所表現

`RESIDENTIAL_EVENING`。道路・窓・家の扉を仮形状で配置し、「自宅近くの住宅街 / 夕方」を画面に表示。DAY STARTから屋外を表示する。完成背景素材は追加していない。

## 4. DAY2のScene構成

| SceneId | 内容 |
|---|---|
| REUNION | 昨日の猫と再会 → 佐藤が家へ歩く → コタが追う |
| ENTRANCE | 佐藤が扉を開けて入る → コタが自分から入る → 佐藤が驚く |
| EXPLORE | 家具の下・匂い・部屋の奥を探索 → 佐藤が見守る |

EventId + SceneId + StepIndexで、同じ番号のStepが別Sceneへ混ざらない。移動はScene Marker間の短い移動のみ。

## 5. DAY2から削除した準備

用品準備のLogと`AddHomePreparation.All`をDAY2から除去。フード皿・水皿・トイレ・寝床を非表示にする。既存室内画像には猫用品が描き込まれているため、初入室は用品のない仮背景を使う。既存室内画像はHOME配下へ移し、DAY4以降に維持する。

通常のLook / Groom / Eat観察は同居開始履歴を条件とし、初入室前や用品準備前に室内・食事の場面が先行しないようにした。このため通常イベントの抽選履歴・選択結果は旧版と変わり得る。DAY4以降の主要イベント・ACTION・Knowledge・WorldFlags・Insight・CAT REPORT・プロフィールは変更していない。

## 6. DAY2終了時のRelationshipState

`Cohabitation=Visiting / HumanAcceptance=Welcoming / HomePreparation=None / CatAdaptation=Exploring / CatWariness=Low / HumanToCat=Care`。EnteredHome履歴あり。CAT REPORTは「中、面白い。」。

## 7. DAY3の用品準備Scene

`PREPARE`: 食事と水皿 → トイレ・簡易寝床・隙間の安全確認。Humanの配置動作に続くPresentation Stepで用品を順に表示。

`USE`: コタが食べる → 水皿へ移動して飲む → 休む。

日の観察をSimulationで実行する前のHomePreparationを値コピーし、各SceneのPropSetupで再構成する。DAY3は準備途中を表示でき、翌日は準備済み状態から始まる。Prop演出はSimulationへ書き戻さない。

## 8. DAY3の同居開始Scene

`NIGHT`: 夜の背景へ変更 → 寝床で眠る → 佐藤が通る → 目を向けるが離れない → 再び眠る。DAY3はPREPARE / USE / NIGHTの3場面。CAT REPORTは「ここ、好き。」。

## 9. DAY3終了時のRelationshipState

`Cohabitation=LivingTogether / HumanAcceptance=Welcoming / HomePreparation=All / CatAdaptation=Exploring / CatWariness=Low / HumanToCat=Care`。同居開始履歴を記録。

## 10. 準備と同居開始を同日に変更する方法

`RelationshipStateChange.CanApply`が元StateをCloneし、同じ差分の受容・準備だけを先に反映して同居遷移を検証する。遷移元のCohabitationは元のまま。成功した場合だけApplyが全軸を反映する。イベント候補評価と実行が同じ検証を使う。

## 11. Relationship共通ロジック

上記の原子的変更を追加した。状態遷移グラフは緩めていない。OutsideからLivingTogetherへの飛び越し、不足準備、低い受容、準備の追加削除競合を拒否。失敗時に元Stateを変更しない検証もPASS。

## 12. DAY1–4の進行

| DAY | 主要イベント | 到達状態 |
|---|---|---|
| 1 | First Contact | 屋外で接触、未準備 |
| 2 | Enter Home | 訪問・探索、未準備 |
| 3 | Start Cohabitation | 準備完了・同居開始 |
| 4 | Desk Trouble | 従来どおり机の問題 |

Game ViewでDAY1の住宅街、DAY2の用品のない室内、DAY3の用品使用、DAY4の既存背景復帰を目視確認。夜のSceneは自動検証で再生・完走を確認。仮背景・仮用品は今後の素材差し替え対象。手動3回の計測は行っていない。

## 13. Kota Guided検証

DAY1–11 Playable完走、表示によるSimulation不変性: PASS。

## 14. Kota Seed検証

33 Seeds × Guided / SKIP / Alternative（1089日）: PASS。全経路でDAY1–4の主要イベント日、DAY2未準備、DAY3準備完了＋同居開始を確認。

## 15. Presentation v0.2検証

PASS。Scene独立性、Prop Reset、World Snapshot、Simulationとの分離、SceneId分離、Caption分離、DAY4・11のSetup、DAY9追従、CG Hook、旧定義Fallbackを維持。CohabitationStateVerificationと追加の原子的変更テストもPASS。

## 16. Hachi回帰

Hachi 32 Seeds × 3 Policies: PASS。Hachi Insight 33 Seeds × 3 Policies（1089日）、No Spoiler・Simulation不変性: PASS。

## 17. Suzu回帰

1000 Seeds: Passed 1000 / Failed 0。既存Incremental Legacy Equivalence 5 SeedsもPASS。

## 18. Unity Compile

Unity 6000.2.2f1: PASS。検証ログ: `Logs/KotaIntroVerification.log`。実行入口: `NNN.Editor.SatoKotaIntroSceneSetup.RunBatch`。

既存Sceneへ導入のみ再適用するEditorメニュー: `NNN > Playable > Apply Kota Introduction`。通常の確認は保存済み`SatoKotaVerticalSlice`をPlayする。
