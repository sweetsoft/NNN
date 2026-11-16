# Timelineのログ・Human Line表示

対象: PF_Kota_FirstContact_Street.playable。Shot PrefabのDirectorを選んでTimelineを開く。
Markers上のマーカーを選び、InspectorのTimeまたはドラッグで時刻を変更する。
右クリックのAdd Markerから同種のマーカーを追加できる。

- ObservationLogMarker: Log IndexはShot内のログ番号（0始まり）。既存ObservationLogEntry.Textを表示する。
- HumanLineMarker: Step Indexは現在のEventId/SceneIdのLogStageBinding.StepIndex。
  Line IndexはそのBinding内のLineを持つStepだけを数えた番号（0始まり）。
  End Modeは標準でInput Wait Released。次の入力待ちでNEXTが受理された瞬間に消す。
  DurationはDuration Seconds（Timeline秒）で消去。0なら明示Clearまで保持。
  Explicit ClearはClearマーカーまで保持。全モードで新しい台詞は上書きし、Shot終了時に消去する。
- ClearHumanLineMarker: 指定時刻で台詞を消す。

初接触の初期設定:
Log 0=0秒 / 1=5.7666667秒 / 2=9.45秒 / 3=12.5秒 / 4=15秒 / 5=16秒。
Human Line=12.2秒、Step Index=2、Line Index=0、Duration Seconds=2.5。
既存台詞「……人懐っこいな」を参照。End Mode=Input Wait Released。固定時刻のClearは不要。
既存の入力待ちマーカーとActorアニメーション設定は保持する。

入力待ちではTimeline時間が止まるため台詞は消えない。
同時刻の表示順はLog → Clear → Human Line。入力待ちより先の表示は抑制する。
ログ・台詞それぞれ、対応マーカーがないShotは従来の均等配分を使用する。
表示のみを変更し、Simulationログ・Knowledge・WorldFlags・台詞本文は変更しない。

検証メニュー: NNN > Playable > Verify Timeline Display Markers
初期設定メニュー: NNN > Playable > Configure First Contact Display Markers
初期設定は既存表示マーカーがある場合は何も上書きしない。
EditorのスクラブによるGame UIプレビューは対象外。Game ViewのPlay時に表示する。


## 一枚絵マーカー
TimelineのAdd Marker > Event Image Markerで追加し、ImageへTextureを指定する。
Image未指定時はEvent Cg Idから既存UIのEventCgImagesを参照する。
紫の額入り画像アイコンで表示。観察枠中央80%の既存UIを使用する。
次のInputWaitでNEXTが受理されるまで保持し、解除時・Shot終了・中断・巻き戻しで消去する。
新しい画像マーカーは前の画像を置き換える。HumanLineとは独立して同時表示できる。
画像マーカーがあるShotは従来のTriggerStepによるCG表示を抑制し、再表示の競合を防ぐ。
画像マーカーのないShotの従来CGトリガーは維持する。
