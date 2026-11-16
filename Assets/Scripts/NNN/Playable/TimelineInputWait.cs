using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace NNN
{
    /// <summary>Owns a single Shot's input gates. Never reads or writes Simulation state.</summary>
    [DefaultExecutionOrder(900)] // Pose first, child synchronization 1000, FaceAnim 2000.
    public sealed class TimelineInputWait : MonoBehaviour
    {
        private struct Output { public AnimationPlayableOutput Handle; public Animator Target; }
        private readonly List<Output> outputs = new List<Output>();
        private readonly List<TimelineActorWaitLoop> loops = new List<TimelineActorWaitLoop>();
        private readonly HashSet<WaitForInputMarker> consumed = new HashSet<WaitForInputMarker>();
        private List<WaitForInputMarker> markers = new List<WaitForInputMarker>();
        private PlayableDirector director;
        private WaitForInputMarker current;
        private float blendTime;
        private bool returning;
        private int enteredFrame;
        private double pausedTime;
        // Clamp before LateUpdate enters the gate: display events after it must not leak through a slow frame.
        public double PresentationTime
        {
            get
            {
                if (director == null) return 0;
                if (Active) return pausedTime;
                var next = markers.FirstOrDefault(m => !consumed.Contains(m) && m.time <= director.time && m.time < director.duration);
                return next == null ? director.time : next.time;
            }
        }
        public bool Active => current != null;
        public bool WaitingForInput => Active && !returning && blendTime >= current.BlendSeconds;
        public string ButtonLabel => current == null ? "NEXT" : current.ButtonLabel;
        public IReadOnlyList<TimelineActorWaitLoop> Loops => loops;
        public int GatesEntered { get; private set; }
        public bool ManualTick { get; set; }

        public void Begin(PlayableDirector value)
        {
            Cancel(); director = value; consumed.Clear(); GatesEntered = 0;
            var asset = value.playableAsset as TimelineAsset;
            markers = asset == null ? new List<WaitForInputMarker>() :
                AllTracks(asset).SelectMany(t => t.GetMarkers()).OfType<WaitForInputMarker>().OrderBy(m => m.time).ToList();
        }
        private static IEnumerable<TrackAsset> AllTracks(TimelineAsset asset)
        {
            if (asset.markerTrack != null) yield return asset.markerTrack;
            foreach (var track in asset.GetRootTracks()) foreach (var t in Descendants(track)) yield return t;
        }
        private static IEnumerable<TrackAsset> Descendants(TrackAsset track)
        { yield return track; foreach (var child in track.GetChildTracks()) foreach (var t in Descendants(child)) yield return t; }
        private void LateUpdate() { if (!ManualTick) Tick(Time.unscaledDeltaTime); }
        public void Tick(float delta)
        {
            if (director == null) return;
            if (!Active)
            {
                if (director.state != PlayState.Playing) return;
                var marker = markers.FirstOrDefault(m => !consumed.Contains(m) && m.time <= director.time && m.time < director.duration);
                if (marker == null) return;
                consumed.Add(marker); // Consume before pausing, so resume cannot immediately retrigger.
                Enter(marker);
            }
            if (!Active) return;
            director.time = pausedTime;
            blendTime += Mathf.Max(0, delta);
            float t = Mathf.Clamp01(blendTime / Mathf.Max(.01f, current.BlendSeconds));
            float weight = Mathf.SmoothStep(0, 1, returning ? 1 - t : t);
            foreach (var loop in loops) loop.Tick(delta, weight);
            if (returning && t >= 1) Finish(true);
        }
        private void Enter(WaitForInputMarker marker)
        {
            var human = marker.Human.Resolve(director); var cat = marker.Cat.Resolve(director);
            if (human == null || cat == null || human == cat || marker.HumanLoop == null || marker.CatLoop == null)
            { Debug.LogError("Input wait requires distinct bound Human/Cat Animators and both loop clips.", director); return; }
            pausedTime = marker.time;
            director.time = pausedTime; director.Evaluate(); director.Pause();
            current = marker; returning = false; blendTime = 0; enteredFrame = Time.frameCount;
            try
            {
                var graph = director.playableGraph;
                for (int i = 0; i < graph.GetOutputCount(); i++)
                {
                    var output = graph.GetOutput(i);
                    if (output.GetPlayableOutputType() != typeof(AnimationPlayableOutput)) continue;
                    var animation = (AnimationPlayableOutput)output;
                    var target = animation.GetTarget();
                    if (target != human && target != cat) continue;
                    outputs.Add(new Output { Handle = animation, Target = target });
                    animation.SetTarget(null);
                }
                loops.Add(new TimelineActorWaitLoop(human, marker.HumanLoop));
                loops.Add(new TimelineActorWaitLoop(cat, marker.CatLoop));
                GatesEntered++;
            }
            catch (Exception e) { Debug.LogException(e, this); Finish(true); }
        }
        public bool Resume()
        {
            if (!WaitingForInput || (!ManualTick && Time.frameCount == enteredFrame)) return false;
            returning = true; blendTime = 0; return true;
        }
        private void Finish(bool resume)
        {
            foreach (var loop in loops) loop.Dispose(); loops.Clear();
            foreach (var output in outputs) if (output.Handle.IsOutputValid()) output.Handle.SetTarget(output.Target);
            outputs.Clear(); current = null; returning = false;
            if (resume && director != null && director.playableGraph.IsValid())
            { director.time = pausedTime; director.Evaluate(); director.Resume(); }
        }
        public void Cancel() { Finish(false); director = null; markers.Clear(); consumed.Clear(); }
        private void OnDisable() => Cancel();
    }
}
