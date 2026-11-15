using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace NNN
{
    /// <summary>
    /// Independent loop sampler. Blend the sampled local bone pose against a frozen Timeline pose.
    /// This avoids constructing a replacement Timeline graph or retargeting the frozen Humanoid pose.
    /// The owner must detach Timeline animation outputs before starting and restore them after disposal.
    /// </summary>
    public sealed class TimelineActorWaitLoop : IDisposable
    {
        private struct Pose
        {
            public Transform Bone;
            public Vector3 Position, Scale;
            public Quaternion Rotation;
        }
        private readonly Animator animator;
        private readonly Pose[] poses;
        private readonly Vector3 rootPosition, rootScale;
        private readonly Quaternion rootRotation;
        private readonly bool rootMotion;
        private readonly AnimatorCullingMode culling;
        private PlayableGraph graph;
        private AnimationClipPlayable playable;
        private readonly double length;
        private double elapsed;
        public double LoopTime => elapsed;
        public Animator Animator => animator;

        public TimelineActorWaitLoop(Animator actor, AnimationClip clip)
        {
            if (actor == null || clip == null || clip.length <= 0) throw new ArgumentException("Wait loop requires an Animator and non-empty clip.");
            animator = actor;
            rootPosition = actor.transform.localPosition;
            rootRotation = actor.transform.localRotation;
            rootScale = actor.transform.localScale;
            rootMotion = actor.applyRootMotion; culling = actor.cullingMode;
            var bones = new HashSet<Transform>();
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.GetComponentInParent<Animator>() != actor) continue;
                foreach (var bone in renderer.bones)
                    for (var t = bone; t != null && t != actor.transform && t.IsChildOf(actor.transform); t = t.parent) bones.Add(t);
            }
            // Body dummy meshes can be removed while its Humanoid skeleton is still used by Timeline.
            if (actor.isHuman)
            {
                var hips = actor.GetBoneTransform(HumanBodyBones.Hips);
                if (hips != null) foreach (var bone in hips.GetComponentsInChildren<Transform>(true))
                    if (bone.GetComponentInParent<Animator>() == actor) bones.Add(bone);
            }
            if (bones.Count == 0) throw new ArgumentException("No skeleton found on " + actor.name);
            var list = new List<Pose>();
            foreach (var bone in bones) list.Add(new Pose { Bone = bone, Position = bone.localPosition, Rotation = bone.localRotation, Scale = bone.localScale });
            poses = list.ToArray();
            length = clip.length;
            actor.applyRootMotion = false; actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Input wait: " + actor.name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false); playable.SetApplyPlayableIK(false);
            var output = AnimationPlayableOutput.Create(graph, "Wait loop", actor);
            output.SetSourcePlayable(playable);
            graph.Play();
        }

        public void Tick(float delta, float weight)
        {
            if (!graph.IsValid() || animator == null) return;
            elapsed += Math.Max(0, delta);
            playable.SetTime(elapsed % length); // explicit looping, regardless of clip import loop setting
            graph.Evaluate(0);
            weight = Mathf.Clamp01(weight);
            foreach (var pose in poses)
            {
                if (pose.Bone == null) continue;
                pose.Bone.localPosition = Vector3.Lerp(pose.Position, pose.Bone.localPosition, weight);
                pose.Bone.localRotation = Quaternion.Slerp(pose.Rotation, pose.Bone.localRotation, weight);
                pose.Bone.localScale = Vector3.Lerp(pose.Scale, pose.Bone.localScale, weight);
            }
            RestoreRoot();
        }
        private void RestoreRoot()
        {
            if (animator == null) return;
            animator.transform.SetLocalPositionAndRotation(rootPosition, rootRotation);
            animator.transform.localScale = rootScale;
        }
        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
            if (animator == null) return;
            foreach (var pose in poses) if (pose.Bone != null)
            { pose.Bone.SetLocalPositionAndRotation(pose.Position, pose.Rotation); pose.Bone.localScale = pose.Scale; }
            RestoreRoot(); animator.applyRootMotion = rootMotion; animator.cullingMode = culling;
        }
    }
}
