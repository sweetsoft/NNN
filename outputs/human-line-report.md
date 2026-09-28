# Human Line / Presentation追加

2026-09-27 / `codex/event-presentation-v02` / 未コミット。
DAY1–3導入改修のコミット`5362bf9`を維持して追加。

## 1. 変更ファイル

- `Assets/Scripts/NNN/Playable/ObservationPresentationDefinition.cs`: 台詞データとenum。
- `Assets/Scripts/NNN/Playable/ObservationScenePresenter.cs`: 再生、時間、通知、消去。
- `Assets/Scripts/NNN/Playable/PlayableUGUILayout.cs`: 独立したuGUI台詞欄の追加。
- `Assets/Scripts/NNN/Playable/SatoHachiPlayableUI.cs`: 話者・種類・本文の表示。
- `Assets/Scripts/NNN/Playable/SatoKotaIntroPresentation.cs`: DAY1–4の台詞配置。
- `Assets/Scripts/NNN/Editor/SatoKotaIntroSceneSetup.cs`: 既存Sceneへ台詞欄を保存。
- `Assets/Scripts/NNN/Editor/SatoKotaPlayableVerification.cs`: 発生順と観察外への残留検証。
- `Assets/Scripts/NNN/Editor/PresentationV02Verification.cs`: 時間、複数Line、Scene/Day Reset、旧Scene、状態分離検証。
- `Assets/Playable/Kota/SatoKotaPresentation.asset`: 台詞を保存。
- `Assets/Scenes/SatoKotaVerticalSlice.unity`: Human Line欄と参照を保存。
- 本報告書。

## 2–4. データとPresentationStep

新規: `PresentationLine`、`PresentationSpeaker { Human, Cat }`、`PresentationLineType { Spoken, Mutter, Thought }`。

`PresentationLine`はSpeaker / LineType / Text / DurationSecondsを持つ。`PresentationStep.Line`は任意。空の本文は未定義として扱う。1つのLogStageBindingに複数の動作StepとLine Stepを並べられ、Simulation Logを分割する必要はない。

今回の台詞は動作Stepの後へ独立したStepとして配置。既存の動作やペン落下Sequenceは保持した。今後の別イベントも同じデータ構造で追加できる。汎用PresenterにEventId・猫Id・DAYによる専用分岐はない。

## 5–7. Caption・種類・UI

Captionは従来どおりObservationLogEntry.Text。行動ログにも台詞を混ぜない。

台詞は観察RawImage内の下部へ小さな背景付き領域を追加。話者と本文の2行、25px基準。Captionは従来の観察画面外下部を維持。既存Canvas全体の再生成はせず、他の配置を保持する。

- Spoken: 話者名＋「本文」
- Mutter: 話者名・独り言＋「本文」
- Thought: 話者名・心の声＋（本文）

今回Thoughtは使用しない。Speaker名はPresentation DefinitionのHumanName / CatNameから取得。

## 8. Reset

Stop、SetupScene、ResetDay、Scene再生終了、Presenter無効化でCurrentLineとLineTimerを消去。SpeakerとLineTypeはCurrentLineに属するため同時に消える。UIもObserving中のみ表示するためReview / CAT REPORT / ACTIONには残らない。次Lineが来た場合は置換する。

## 9. Fastモード

通常は2.5秒表示し、Stepも少なくともその時間を待つ。fastでは表示タイマーを0.01秒へ短縮し、既存のScene合計約0.7秒の待機配分を維持。`LinePresented`イベントで発生回数・順序を検証できる。台詞なしSceneは従来どおり再生。

## 10–13. 実際の台詞

| DAY | Scene / 0始まりLog Step | 種類 | 台詞 |
|---|---|---|---|
| 1 | STREET / 2 | Mutter | ……人懐っこいな |
| 2 | REUNION / 0 | Mutter | あ、昨日の猫 |
| 2 | REUNION / 3 | Spoken | ……ついてくるの？ |
| 2 | ENTRANCE / 2 | Spoken | え、ちょっと |
| 2 | EXPLORE / 3 | Mutter | ……どうしよう |
| 3 | PREPARE / 1 | Mutter | とりあえず、これくらいあれば…… |
| 3 | NIGHT / 3 | Mutter | 帰る気、ないのかな |
| 4 | KOTA_DESK_INTERRUPTION / 2 | Spoken | そこは仕事するところ |
| 4 | KOTA_DESK_INTERRUPTION / 5 | Mutter | ……また来た |

DAY1は1件、DAY2は4件、DAY3・4は各2件。DAY5–11への台詞追加はなし。

## 14. Simulation変更

なし。Observation配下の差分なしを確認。Relationship、Knowledge、WorldFlags、History、Memory、CAT REPORT、Director、NNN ACTIONは変更していない。Presentationあり・なしの結果照合と、Simulationを停止してLineだけを再生した状態不変性の検証がPASS。

## 15–19. 検証結果

| 検証 | 結果 |
|---|---|
| Kota Guided DAY1–11 Playable | PASS |
| Kota 33 Seeds × Guided / SKIP / Alternative、1089日 | PASS |
| Kota Intro（DAY1–4の段階・準備・表示） | PASS |
| Human Line DAY1–4全9件の順序・fast発生・Review/Day分離 | PASS |
| Line表示時間、1ログ複数Line、Scene/Day Reset、Caption分離 | PASS |
| LineなしHachi旧Scene再生、Simulation分離 | PASS |
| Presentation v0.2 | PASS |
| CohabitationState / Atomic Change | PASS |
| Hachi 32 Seeds × 3 Policies | PASS |
| Hachi Insight 33 Seeds × 3 Policies | PASS |
| Suzu 1000 Seeds | PASS、Failed 0 |
| Unity 6000.2.2f1 Compile | PASS |

ログ: `Logs/HumanLineVerification.log`。保存Scene更新と回帰の入口は`NNN.Editor.SatoKotaIntroSceneSetup.RunBatch`。

## 20. 通常速度の確認と省略した台詞

Auto Advance OFF、通常速度のGame ViewでDAY1–4を順に操作し、DAY4の調査結果を経てDAY5開始まで確認。DAY1の接近後、DAY2の追従後と探索の最後、DAY3の夜の台詞を画面で確認。Scene終了とReview / CAT REPORT / ACTIONで台詞欄が消える。DAY4のペン落下動作と、その後の再接近まで再生した。

画面確認は時点ごとのスクリーンショットによる確認で、全9台詞の表示瞬間を連続録画したものではない。全件の発生順と表示時間は自動テストでも確認している。

最初から必須短文へ絞り、DAY1「昨日まで見なかった子だけど……」、DAY2「そこまで来る？」、DAY3「……使うんだ」、DAY4「あっ」は採用しなかった。確認後の文面変更はなし。DAY2に追加会話のクリックを要求せず、DAY3のUSEは行動だけを見せる。ペン落下そのものにはLine待ちを挟まない。

## 21. DAY1–4 通常速度の所要時間

| DAY | CSV記録秒数 | Scene数 | 入力数 |
|---|---:|---:|---:|
| 1 | 150.258 | 1 | 6 |
| 2 | 109.649 | 3 | 8 |
| 3 | 92.270 | 3 | 8 |
| 4 | 96.584 | 3 | 8 |
| 合計 | 448.761（7分28.761秒） | 10 | 30 |

これは通常速度・手動入力での確認セッション記録。スクリーンショット確認、ツール操作の間隔、DAY1の操作競合による中断を含む。純粋なプレイ時間や初見プレイヤーの読書速度を表す数値としては使わない。3回の手動計測は実施していない。
