using UnityEngine;
using System.Linq;
namespace NNN
{
    public enum StageTargetType { Actor, Prop, Furniture, StageObject }
    public sealed class ObservationStageTarget : MonoBehaviour
    {
        public string Id;
        public StageTargetType TargetType;
        public ObservationTargetAnchor[] Anchors => GetComponentsInChildren<ObservationTargetAnchor>(true);
        public Transform ResolveAnchor(string id) => string.IsNullOrEmpty(id) ? transform : Anchors.FirstOrDefault(x => x.Id == id)?.transform;
    }
}
