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
        [Min(0), Tooltip("LogStageBindingのStepIndex（0始まり）")]
        public int StepIndex;
        [Min(0), Tooltip("そのBinding内の台詞番号。Lineを持つStepだけを数える（0始まり）")]
        public int LineIndex;
        [Tooltip("標準は次の入力待ち解除まで保持。新しい台詞・明示Clear・Shot終了でも消去する")]
        public HumanLineEndMode EndMode = HumanLineEndMode.InputWaitReleased;
        [Min(0), Tooltip("End ModeがDurationの場合のみ使用。Timeline秒。0なら明示Clearまで保持")]
        public float DurationSeconds = 2.5f;
        public PresentationLine Resolve(ObservationPresentationDefinition definition, string eventId, string sceneId)
        {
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
