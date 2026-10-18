#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NNN.Editor
{
    public static class HumanStateClipExporter
    {
        private const string Source = "Assets/FemaleMovementAnimsetPro/Animations/Body_010.controller";
        private const string Destination = "Assets/NNN/Human/Animation";
        [InitializeOnLoadMethod]
        private static void Pending() => EditorApplication.delayCall += () =>
        {
            const string request = "Temp/ExportHumanStateClips.request";
            if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(request);
            try { Export(); File.WriteAllText("Temp/ExportHumanStateClips.result", "PASS"); }
            catch (Exception e) { File.WriteAllText("Temp/ExportHumanStateClips.result", e.ToString()); Debug.LogException(e); }
        };
        [MenuItem("NNN/Animation/Export Body 010 Clips by State Name")]
        public static void Export()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Source);
            if (controller == null) throw new InvalidOperationException("Controller not found: " + Source);
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var layer in controller.layers) Collect(layer.stateMachine, clips);
            // すべての出力先を先に確認。既存の独立したアニメーションを黙って上書きしない。
            foreach (var entry in clips)
                if (File.Exists(Destination + "/" + entry.Key + ".anim"))
                    throw new InvalidOperationException("Output already exists: " + entry.Key + ".anim");
            foreach (var entry in clips)
            {
                var clip = UnityEngine.Object.Instantiate(entry.Value);
                clip.name = entry.Key;
                clip.hideFlags = HideFlags.None;
                string path = Destination + "/" + entry.Key + ".anim";
                AssetDatabase.CreateAsset(clip, path);
                var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (saved == null || saved.name != entry.Key || !Mathf.Approximately(saved.length, entry.Value.length)
                    || AnimationUtility.GetCurveBindings(saved).Length != AnimationUtility.GetCurveBindings(entry.Value).Length
                    || AnimationUtility.GetObjectReferenceCurveBindings(saved).Length != AnimationUtility.GetObjectReferenceCurveBindings(entry.Value).Length)
                    throw new InvalidOperationException("Export verification failed: " + path);
                AssetDatabase.SaveAssetIfDirty(saved);
            }
            Debug.Log("HUMAN STATE CLIPS: PASS / " + clips.Count + " clips / " + Destination);
        }
        private static void Collect(AnimatorStateMachine machine, Dictionary<string, AnimationClip> clips)
        {
            foreach (var child in machine.states)
            {
                var state = child.state;
                if (state.motion == null) continue;
                if (!(state.motion is AnimationClip clip)) throw new InvalidOperationException("State is not a single clip: " + state.name);
                if (state.name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || clips.ContainsKey(state.name))
                    throw new InvalidOperationException("Invalid or duplicate state name: " + state.name);
                clips.Add(state.name, clip);
            }
            foreach (var child in machine.stateMachines) Collect(child.stateMachine, clips);
        }
    }
}
#endif
