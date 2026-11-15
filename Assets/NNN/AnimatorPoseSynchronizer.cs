using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps modular clothing on the exact evaluated skeleton of this Animator.
/// Uses Humanoid Hips to find skeleton roots, then relative bone paths (not FBX wrapper paths).
/// Copies transforms directly instead of round-tripping through Humanoid muscle retargeting.
/// Intended for parts authored for the same skeleton and bone axes as the body.
/// </summary>
[DisallowMultipleComponent, RequireComponent(typeof(Animator))]
[DefaultExecutionOrder(1000)] // After Animator/IK, before FaceAnim (2000).
public sealed class AnimatorPoseSynchronizer : MonoBehaviour
{
    private struct BonePair { public Transform Source, Target; }
    private sealed class Part
    {
        public Animator Animator;
        public bool Enabled, KeepState;
        public readonly List<BonePair> Bones = new List<BonePair>();
    }
    private readonly List<Part> parts = new List<Part>();
    private Animator source;
    private AnimatorCullingMode originalCulling;
    private bool initialized;

    private void OnEnable()
    {
        source = GetComponent<Animator>();
        if (!IsHumanoid(source))
        {
            Debug.LogError("Animator Pose Synchronizer requires a valid Humanoid Avatar.", this);
            return;
        }
        var hips = source.GetBoneTransform(HumanBodyBones.Hips);
        if (hips == null) return;
        originalCulling = source.cullingMode;
        source.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        initialized = true;
        foreach (var animator in GetComponentsInChildren<Animator>(true))
        {
            if (animator == source) continue;
            if (!IsHumanoid(animator))
            {
                Debug.LogWarning("Animator Pose Synchronizer: child has no valid Humanoid Avatar; left unchanged.", animator);
                continue;
            }
            var targetHips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (targetHips == null) continue;
            var part = new Part { Animator = animator, Enabled = animator.enabled,
                KeepState = animator.keepAnimatorStateOnDisable };
            MapBones(hips, targetHips, part.Bones);
            parts.Add(part);
            animator.keepAnimatorStateOnDisable = true;
            animator.enabled = false;
        }
    }

    // Recursion keeps parents before children. The Hips lookup bypasses differing model wrappers.
    // Only skeleton transforms are included: part roots, props and FaceTransform stay untouched.
    private static void MapBones(Transform from, Transform to, List<BonePair> pairs)
    {
        pairs.Add(new BonePair { Source = from, Target = to });
        foreach (Transform child in from)
        {
            var target = to.Find(child.name);
            if (target != null) MapBones(child, target, pairs);
        }
    }

    private static bool IsHumanoid(Animator animator) =>
        animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman;

    private void LateUpdate() => SynchronizePose();

    /// <summary>Also callable after manually evaluating a Timeline.</summary>
    public void SynchronizePose()
    {
        if (!initialized) return;
        foreach (var part in parts)
        {
            if (part.Animator == null || !part.Animator.gameObject.activeInHierarchy) continue;
            foreach (var pair in part.Bones)
            {
                if (pair.Source == null || pair.Target == null) continue;
                // World-space alignment avoids differences in Avatar humanScale/bodyPosition
                // and in the transforms between the part root and the skeleton root.
                pair.Target.SetPositionAndRotation(pair.Source.position, pair.Source.rotation);
                pair.Target.localScale = pair.Source.localScale;
            }
        }
    }

    private void OnDisable()
    {
        foreach (var part in parts)
        {
            if (part.Animator == null) continue;
            part.Animator.keepAnimatorStateOnDisable = part.KeepState;
            part.Animator.enabled = part.Enabled;
        }
        parts.Clear();
        if (initialized && source != null) source.cullingMode = originalCulling;
        initialized = false;
    }
}
