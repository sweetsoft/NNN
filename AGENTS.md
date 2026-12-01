
# NNN / ニャンニャンネットワーク
# Codex Project Instructions

## 1. プロジェクト概要

NNNは、秘密の猫派遣組織の仲介員となり、
猫の願いに合う人間を選び、派遣後の暮らしを見守るゲーム。

### コンセプト

- 正解の猫や人間を当てるゲームではない。
- 同じ猫でも、派遣先やプレイヤーの選択によって異なる関係が成立する。
- 猫は人間の問題を解決する道具ではない。
- 猫と人間が出会い、お互いの暮らしが変化する物語を描く。
- プレイヤーは直接猫や人間を操作せず、調査・工作・見守りによって間接的に関わる。

ゲームの面白さ、選択の意味、ストーリーの自然さを重視する。

## 2. 開発環境

- Engine: Unity 6000.2.2f1
- Language: C#
- Repository: https://github.com/sweetsoft/NNN
- Primary development branch: 作業開始時に確認
- Target platform: Windows / Steam

既存コード・Prefab・Scene・Assetを確認してから変更すること。

## 3. 仕様の優先順位

仕様の判断には以下を使用する。

1. ユーザーが今回明示した要求
2. 最新の承認済み仕様
3. リポジトリ内の現行実装
4. 既存Notion仕様書
5. 過去の企画案

実装済み仕様と未実装の企画案を混同しない。

仕様に矛盾がある場合は、独断で変更せず、
差分と推奨案を提示する。

Notion資料のバージョン番号だけで
採用済み仕様と判断しない。

## 4. 基本アーキテクチャ

### Simulation

ゲームの事実と状態を管理する。

- RelationshipState
- Knowledge
- World State / World Flags
- Story Flags
- Action History
- Observation Event
- CAT REPORT
- NNN ACTION

### Presentation

Simulationで確定した結果を演出する。

- Event Shot
- Stage Prefab
- Timeline
- PlayableDirector
- Character Animation
- Human Line
- Observation Caption
- Event CG
- Camera

### 最重要原則

PresentationからSimulationの状態を変更しない。

Timeline、Animation、UIは
ゲームの事実を決定する責任を持たない。

同一Seed・同一ACTION履歴なら、
Presentationの有無によって
Simulation結果が変わってはならない。

## 5. Event Shot

Event Shotは短い独立した生活場面。

各Shotで扱う識別情報・演出情報は以下。単一のデータ型がすべてを所有するわけではない。

- EventId
- SceneId
- Stage Prefab
- 開始位置・向き
- 対象Actor
- 対象Prop
- Animation / Timeline
- Observation Log
- Human Line
- Event CG（任意）

### 現行実装のデータ責務

- 発生条件はSimulation側の`ObservationEventDefinition.Conditions`に属する。
- `ObservationScene`は`EventId`・`SceneId`・確定済みの観察ログを持つ。
- `SceneStageBinding`はStage Prefab、開始配置、Prop Setup、Event CGなどの演出設定を持つ。
- `LogStageBinding` / `PresentationStep`はShot内部の動作やHuman Lineを持つ。

ShotはSimulationで確定した結果を演出する。StageやTimelineへイベント発生条件を移さない。

### Stage Prefab

StageはMonoBehaviourを持つPrefabとして管理する。

Unity EditorのPrefab Modeで
位置・カメラ・小物・演出対象を編集可能にする。

### Timeline

重要なEvent ShotはTimelineで制作する。

PlayableDirectorがあるShotと
従来のPresentation Step方式が混在できるようにする。

Timelineへの移行で既存Shotを壊さない。

### Sceneの独立性

各Event Shotは独立して再生する。

- 前SceneのActor座標を引き継がない。
- 前Sceneの一時的なProp状態を引き継がない。
- 永続状態はWorld Stateから再構築する。
- Scene間でAnimationを連続させる必要はない。

これは設計原則。Timeline経路のWorld State反映には、次節に記載する未実装事項がある。

## 6. Timeline実装方針

### 現行実装

`ObservationScenePresenter`はStageインスタンス内（子を含む）の
`PlayableDirector`の有無で再生方式を判定する。

- Directorあり：Timeline方式。従来Stepは実行しない。
- Directorなし：従来Step方式。
- Directorが複数ある場合は`ObservationStageView.TimelineDirector`で再生対象を指定する。
- DirectorのPlayable Asset未設定時は、Timeline専用Actorを無効化して従来Step・共有Actorへフォールバックする。その他の再生不能状態は警告してNEXTを許可する。
- ワイプ終了後にTimelineを先頭から再生し、再生終了までNEXTを待機させる。
- 終端では最後の状態を保持する。Shot切替時はDirectorを停止し、Stageインスタンスを破棄する。
- Prefab内のBindingを利用する。Bindingの個別解除処理はなく、Stageインスタンスの破棄で後始末する。

### 現行実装のActor構成

- 通常のHumanActor・CatActorはシーンに常設されている。
- Timeline方式では共有Actorをルートごと無効化し、新規生成もしない。Stage Prefab内のActorをTimelineで制御する。
- 次の通常Shotでは共有Actorを復帰させ、Scene Setupから配置する。

この使い分けを維持し、無断で一方へ全面移行しない。

### 未実装事項・現在の制約

- Timeline方式のCaptionは、Timeline全長に観察ログを均等配分して表示している。個々の演出時刻への明示的な同期は未実装。
- Timeline方式のHuman Line・CG通知は既存Stepの表示情報から再利用する。現在はCaptionと同じ均等配分による仮同期で、Shot固有の厳密な時刻指定は未実装。
- World Prop Setup・Scene Prop Setup・StageのWorldVisibilityはTimeline方式でも適用する。TimelineのActivation Track等との表示競合は各Shotの制作時に確認する。

これらは今後の対応課題として扱う。記載をもって実装済みと判断せず、対応には明示的な実装指示を必要とする。

## 7. 日次ゲームループ

### Legacy現行実装：Hachi・Suzuの観察後ACTION

DAY START
→ OBSERVATION
→ REVIEW / CAT REPORT
→ NNN ACTION
→ 結果
→ NEXT DAY

- ACTIONは1日1回。種別は調査（Investigation）・工作（Operation）・SKIP。
- 調査結果とKnowledgeは選択時に即時取得する。Knowledgeは工作の発見・解禁判定に使用する。
- 調査後も同日に追加ACTIONはできない。
- 工作の効果は翌朝に反映する。`ApplyNNNAction`で翌日分の`PendingOperationEffect`を登録し、翌日の開始時に適用する。
- SKIPは追加の調査・工作を行わず、その日のACTIONを終了する。

根拠：`ObservationSimulation.cs`の`CompleteCatReport`・`ApplyNNNAction`と、Playable Controllerの日次進行。

### 現行実装：佐藤×コタの固定シナリオ・観察前ACTION

`KotaScenarioRunner`と`KotaScenarioData`でDAY別の固定列・フラグ分岐を実行する。
Kotaでは旧ObservationSimulatorを二重実行しない。他ルートの観察後ACTIONは維持する。
帰宅途中（RETURN_HOME）の派遣のみ対応。公園・マンションは明示的に未対応として拒否する。
DAY1〜3は導入、DAY11は結末で通常ACTIONなし。DAY4〜10の7回だけ選択する。

DAY START
→ NNN ACTION
→ ACTION結果確認・当日の分岐確定
→ OBSERVATION
→ REVIEW / CAT REPORT
→ NEXT DAY

#### ACTION（Kota現行）

原則1日1回。

- 調査
- 工作
- 見守り

#### 調査（Kota現行）

- 調査対象は選択制。
- 結果とKnowledgeは即時取得。同じ対象でもStoryの進行に応じて情報が変わる。
- Knowledgeにより工作を解禁する。
- 同日に追加ACTIONはできない。

#### 工作（Kota現行）

- Knowledgeと状況条件で解禁する。
- S_OP01〜05はデータで実行期間を定義する。
- 当日にWorld Flagsへ反映する。KotaではPendingOperationEffectを使わない。

#### 見守り（Kota現行）

- 人間の自発的な行動を観察する機会。
- 選択するだけで必ず良い結果にはならない。
- 結果は「自発的な行動・気づき・変化なし」。Story・World・過去の出来事で決定し、ランダム抽選しない。
- 見守りを選ばなくても、通常シナリオの自然な行動や条件付きの関係修復は起きる。

Hachi・SuzuのSKIPへKotaの見守り効果を適用しない。
未制作Shotは明示Placeholderで表示し、本制作済みと扱わない。
現行分岐・工作期間・未制作Shot一覧は`outputs/kota-scenario-implementation.txt`を参照。

## 8. ストーリー設計

人間は猫が来る前から悩みを抱えている。

猫との生活を通じて、
人間自身が少しずつ変化する。

### 佐藤

仕事中心の生活から
自分の時間を取り戻す。

### 山本（企画段階）

夫との思い出を大切にしながら
新しい日常を受け入れる。

この物語に対応する実装は未確認。現行のベンチマークデータには「山本 和夫」が存在するが、企画上の人物との対応は未確定。

### 石川（企画段階）

自分のために絵を描く楽しさを
取り戻す。

この物語に対応する実装は未確認。現行の外部検証データには「石川 迅」が存在するが、企画上の人物との対応は未確定。

山本・石川の企画を、既存テストデータの確定設定として扱わない。人物の対応や設定変更には別途確認が必要。

### ストーリーの原則

- 猫が来れば自動的に悩みが解決する一本道にしない。
- 調査・工作・見守りに異なる意味を持たせる。
- どの選択肢も常に最善とはしない。
- 結末は単純な成功・失敗ランキングにしない。
- 人間の変化を行動と演出で見せる。

## 9. コード変更ルール

変更前に必ず関連コードを確認する。

特に以下を守る。

1. 既存システムを不必要に作り直さない。
2. 新しいPresentationシステムを重複作成しない。
3. SimulationとPresentationを分離する。
4. 既存のシリアライズデータとの互換性を考慮する。
5. Prefab・Scene・Assetの参照を壊さない。
6. Unityのmetaファイルを適切に管理する。
7. 無関係なファイルを変更しない。
8. 既存のテストを維持する。

## 10. 仕様検討の進め方

ユーザーから仕様検討を依頼された場合、
すぐにコードを変更しない。

次の順番で進める。

1. 関連コードとデータを確認
2. 現行実装を説明
3. 問題点・制約を整理
4. 改善案を提示
5. ゲーム性・制作コスト・互換性を比較
6. 推奨案を提示
7. 実装指示があった場合に変更

ユーザーが明示的に実装を依頼した場合は、
承認済み範囲内で実装を進めてよい。

## 11. 検証

変更内容に応じて以下を確認する。

- Unity Compile
- PlayMode / EditMode Tests
- DAY1〜11 Guided
- 複数Seed
- 複数ACTION Policy
- Simulation不変性
- Scene独立性
- World Stateの永続性
- Human Line / Caption
- Timeline終了・停止・Reset
- 既存Hachi / Suzu回帰

実行していないテストをPASSと報告しない。

## 12. 作業報告

作業完了時には以下を報告する。

### 変更概要
何を変更したか。

### 変更ファイル
ファイルパスと役割。

### 仕様判断
採用した仕様と理由。

### 互換性
既存システムへの影響。

### 検証結果
PASS / FAIL / 未実施を区別。

### 未解決事項
残る問題・判断が必要な内容。

## 13. Notionとの関係

Notionは企画仕様の整理先。

リポジトリ内の実装仕様と
Notionの企画仕様が異なる場合は、
差分を明示する。

Notionへアクセスできない場合は、
内容を推測して実装しない。

必要な仕様をユーザーへ確認するか、
リポジトリ内の資料を参照する。

## 14. 禁止事項

- 承認されていない大規模な仕様変更
- Simulationの結果を演出側から変更
- 既存Prefabの無断全面再生成
- 既存イベントの無断削除
- 既存ログやHuman Lineの無断書き換え
- テスト結果の捏造
- 未実装仕様を実装済みと報告
- 企画案を確定仕様として扱う
