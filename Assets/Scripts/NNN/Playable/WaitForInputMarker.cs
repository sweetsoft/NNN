using UnityEngine;
using UnityEngine.Timeline;

namespace NNN
{
    /// <summary>Presentation-only pause point. Actor references are bound per Director, not stored in the Timeline asset.</summary>
    public sealed class WaitForInputMarker : Marker
    {
        public ExposedReference<Animator> Human;
        public ExposedReference<Animator> Cat;
        public AnimationClip HumanLoop;
        public AnimationClip CatLoop;
        [Min(.01f)] public float BlendSeconds = .25f;
        public string ButtonLabel = "NEXT ▶";
    }
}
