using UnityEngine;
using UnityEngine.Timeline;
namespace NNN
{
    public enum HumanLineEndMode
    {
        InputWaitReleased = 0,
        Duration = 1,
        ExplicitClear = 2
    }

    /// <summary>現在のEventId / SceneIdに属する既存Presentation Lineを参照する。</summary>
    public sealed class HumanLineMarker : Marker
    {
        public bool Enabled = true;
        [TextArea(2, 5), Tooltip("編集用メモ。ログ・台詞の内容確認用で、ゲーム内表示やID解決には使用しません。") ]
        public string Comment;
        [Tooltip("台本のHuman Line ID。例: D01_SATO_FRIENDLY_CAT")]
        public string LineId;
        [HideInInspector]
        public int StepIndex;
        [HideInInspector]
        public int LineIndex;
        [Tooltip("標準は次の入力待ち解除まで保持。新しい台詞・明示Clear・Shot終了でも消去する")]
        public HumanLineEndMode EndMode = HumanLineEndMode.InputWaitReleased;
        [Min(0), Tooltip("End ModeがDurationの場合のみ使用。Timeline秒。0なら明示Clearまで保持")]
        public float DurationSeconds = 2.5f;
        public PresentationLine Resolve(ObservationPresentationDefinition definition, string eventId, string sceneId)
        {
            if (definition == null) return null;
            if (!string.IsNullOrWhiteSpace(LineId))
            {
                PresentationLine found = null;
                foreach (var b in definition.LogStages)
                {
                    if (b.EventId != eventId || (b.SceneId ?? "") != (sceneId ?? "")) continue;
                    foreach (var step in b.Steps)
                        if (step.Line != null && step.Line.LineId == LineId && !string.IsNullOrWhiteSpace(step.Line.Text))
                        { if (found != null) return null; found = step.Line; }
                }
                return found; // 不明・重複IDを旧番号へフォールバックしない。
            }
            // 未移行Assetの互換経路。新規マーカーにはLineIdを設定する。
            var binding = definition.FindStep(eventId, sceneId, StepIndex);
            int index = 0;
            if (binding != null) foreach (var step in binding.Steps)
                // Unity serializes unassigned inline classes as empty objects, not null.
                if (step.Line != null && !string.IsNullOrWhiteSpace(step.Line.Text) && index++ == LineIndex)
                    return step.Line;
            return null;
        }
    }
}
