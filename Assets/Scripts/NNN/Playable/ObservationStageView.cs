using UnityEngine;
using System.Linq;
using System.Collections.Generic;
namespace NNN
{
    /// <summary>Shot内の配置と参照だけを所有する。Actor本体とSimulationは所有しない。</summary>
    public sealed class ObservationStageView : MonoBehaviour
    {
        public string StageId;
        [Tooltip("複数Directorがある場合に再生対象を指定。未指定なら唯一のDirectorを使用する。")]
        public UnityEngine.Playables.PlayableDirector TimelineDirector;
        public Transform CameraPoint;
        public float CameraSize = 4;
        public ObservationStagePoint[] StagePoints => GetComponentsInChildren<ObservationStagePoint>(true);
        public ObservationStageTarget[] StageTargets => GetComponentsInChildren<ObservationStageTarget>(true);
        public ObservationPropView[] StageProps => GetComponentsInChildren<ObservationPropView>(true);
        public List<WorldVisibilityBinding> WorldVisibility = new List<WorldVisibilityBinding>();
        public List<ObservationScenePresenter.PreparationPropBinding> Preparation = new List<ObservationScenePresenter.PreparationPropBinding>();
        private readonly Dictionary<string, ObservationStageTarget> actors = new Dictionary<string, ObservationStageTarget>();
        public void BindActor(ObservationStageTarget target) { if (target != null) actors[target.Id] = target; }
        public Transform ResolvePoint(string id) => StagePoints.FirstOrDefault(x => x.Id == id)?.transform;
        public ObservationStageTarget ResolveTarget(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return actors.TryGetValue(id, out var actor) ? actor : StageTargets.FirstOrDefault(x => x.Id == id);
        }
        public Transform ResolveTargetAnchor(string target, string anchor) => ResolveTarget(target)?.ResolveAnchor(anchor);
    }
}
