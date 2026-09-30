using UnityEngine;
namespace NNN
{
    public enum StagePointType { Actor, Destination, PropAnchor, Camera, Other }
    public sealed class ObservationStagePoint : MonoBehaviour
    {
        public string Id;
        public StagePointType Type;
    }
}
