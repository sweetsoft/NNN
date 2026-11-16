using UnityEngine;
using UnityEngine.Timeline;
namespace NNN
{
    /// <summary>現在のEventId / SceneIdに属する既存Presentation Lineを参照する。</summary>
    public sealed class HumanLineMarker : Marker
    {
        [Min(0), Tooltip("LogStageBindingのStepIndex（0始まり）")]
        public int StepIndex;
        [Min(0), Tooltip("そのBinding内の台詞番号。Lineを持つStepだけを数える（0始まり）")]
        public int LineIndex;
        [Min(0), Tooltip("Timeline秒。0ならClear Human Lineマーカーまで保持")]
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
