# Event Shot Prefab v0.3

## 編集方法

`Assets/Playable/Kota/Shots` 内のPrefabをPrefab Modeで開きます。

| 場面 | Prefab |
|---|---|
| DAY1 初対面 | PF_Kota_FirstContact_Street |
| DAY2 再会 | PF_Kota_Reunion |
| DAY2 入室 | PF_Kota_Entrance |
| DAY2 室内探索 | PF_Kota_HomeExplore |
| DAY4 机のいたずら | PF_SatoHome_DeskTrouble |
| DAY9 人間への追従 | PF_SatoHome_FollowHuman |
| DAY11 机の共有 | PF_SatoHome_SharedDesk |

- **開始位置・向き**：Pointsの対応Transformを移動・回転します。PC作業もHumanの開始Pointの向きを使います。
- **移動先**：PresentationStepのDestinationPointIdにPrefab内のPoint Idを指定します。TargetPointIdは旧データ互換です。
- **動作対象**：TargetType / TargetId / TargetAnchorIdで指定します。対象は移動先とは別で、HUMAN.FEETを対象にしても足元へ瞬間移動しません。
- **対象を見る**：FaceTargetを有効にします。Action開始時の対象方向を使用します。
- **小物**：Props内のObservationPropViewとRestMarker、SceneのPropSetupsで指定します。初期状態→World由来Setup→Scene Setup→World表示制約の順に適用します。
- **カメラ**：CameraPointの位置・回転と、ルートObservationStageViewのCameraSizeを編集します。旧方式の場面に戻る際は元のFixedCamera設定を復元します。
- **Actor Anchor**：Actor本体はScene側で共有します。HumanActor/CatActorのHEAD、HAND、FEET等を編集します。現時点では骨に追従するAnchorではなく調整可能な仮Transformです。

StagePrefabの割り当てとSequenceは `Assets/Playable/Kota/SatoKotaPresentation.asset` にあります。Sceneの識別はEventId＋SceneId、Stepの識別はさらにStepIndexです。

## 構造・互換性

追加コンポーネントはObservationStageView、ObservationStagePoint、ObservationStageTarget、ObservationTargetAnchor。追加enumはStagePointTypeとStageTargetTypeです。既存ObservationPropView、PresentationStep、Human Line、CG Hookを再利用しています。

Scene開始時に前の動作とHuman Lineを止め、前Stageを非表示・破棄して新Stageを生成します。共有Actorを配置し、小物と背景を再構築してSequenceを再生します。前Sceneの座標・Fallen状態は継承しません。WorldFlagsはコピーして表示に読むだけで、Simulationへ書き戻しません。

DAY4とDAY11は既存のPEN落下Stepを維持します。DAY9も人間移動→猫が降りる→追従の順序を維持します。DAY3等の未移行SceneはStagePrefab未指定のまま旧背景・Markerで再生します。

7個の独立Prefabとして保存しました。Base/Variant化はまだ行っていません。現在の背景と家具を複製したため、完成した3D Stage素材ではありません。

## 移行・検証

Unityメニュー：`NNN > Playable > Migrate Event Shot Prefabs v0.3`。

初回だけ保存済みSceneの配置をPrefabへ複製し、既存Prefabは上書きしません。Intro SetupとScene Builderにも再接続処理があります。移行メニューはPresentation定義の対応Stepを設定するため、独自Sequenceを編集した後の再実行には差分確認が必要です。

Editor検証はPoint/Target/Anchor/Propの重複、参照先欠落、StageView欠落、Actor本体の混入を検出します。Runtimeの参照欠落は警告を出して可能なAction再生を続けます。

自動検証内容：

- 7 Prefabの再生・再生成・前インスタンス非表示、Prop初期化、共有Actor/Anchor解決。
- Prefab Pointの位置と回転を変更したテスト、PC Animationによる向きの上書き防止。
- TargetとDestinationの独立、FaceTarget、Human Line消去、Simulation状態不変。
- v0.2 Scene独立性、SceneId分離、World永続性、DAY9追従順序、CG Hook。
- Kota DAY1–11 Guided、33 Seed×3 Policy、Hachi 32 Seed×3 PolicyとInsight、Suzu 1000 Seed。

ログ：`Logs/EventShotVerification.log`。今回はバッチPlay Modeで検証しており、Game Viewの目視確認は未実施です。

最終実行結果：上記のPrefab／Runtime／v0.2／Human Line／Kota／Hachi／Insight／Suzu検証は全てPASS。Unity 6000.2.2f1のコンパイル成功。終了時の破棄済みVisualへのアクセスも修正し、再実行ログにコンパイルエラー・実行例外はありません。

## 変更ファイル

- `Assets/Playable/Kota/Shots/`：7 Prefabとmeta。
- `Assets/Playable/Kota/SatoKotaPresentation.asset`、`Assets/Scenes/SatoKotaVerticalSlice.unity`：Prefab参照、Step、共有Actor Anchor、Camera参照。
- `Assets/Scripts/NNN/Playable/ObservationStageView.cs`、`ObservationStagePoint.cs`、`ObservationStageTarget.cs`、`ObservationTargetAnchor.cs`：新規Stageコンポーネント。
- 同ディレクトリの`ObservationPresentationDefinition.cs`、`ObservationScenePresenter.cs`、`ObservationPropView.cs`：データ拡張とStage寿命・配置管理。
- 同ディレクトリの`CharacterActorView.cs`、`ObservationActionPresenter.cs`、`SatoHachiPlayableController.cs`：向き制御、終了時ガード、再開時集計リセット。
- `Assets/Scripts/NNN/Editor/EventShotPrefabMigration.cs`、`EventShotVerification.cs`：新規移行・検証。
- 同ディレクトリの`SatoKotaIntroSceneSetup.cs`、`SatoKotaPlayableSceneBuilder.cs`、`SatoKotaPlayableVerification.cs`、`PresentationV02Verification.cs`：再接続と回帰検証拡張。

Simulationコードの変更はありません。UserSettingsの既存レイアウト変更は作業対象外です。指示書は33節の途中まででしたが、Human Lineの既存データと動作は維持しています。
