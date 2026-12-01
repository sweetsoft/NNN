using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace NNN.Editor
{
    /// <summary>One-Shot setup and isolated regression harness; never modifies the open Scene.</summary>
    public static class TimelineInputWaitVerification
    {
        private const string PrefabPath = "Assets/Playable/Kota/Shots/PF_D01_Sato_Kota_FirstContact_Street.prefab";
        [MenuItem("NNN/Playable/Configure First Contact Input Wait")]
        public static void Configure()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Configure outside Play mode.");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var director = root.GetComponentInChildren<PlayableDirector>(true);
                var timeline = (TimelineAsset)director.playableAsset;
                // Use the existing animation-track bindings, retaining every authored clip and track.
                var actors = timeline.outputs.Select(o => director.GetGenericBinding(o.sourceObject))
                    .OfType<Animator>().Distinct().ToArray();
                var human = actors.Single(a => a.avatar != null && a.avatar.isHuman);
                var cat = actors.Single(a => a != human);
                timeline.CreateMarkerTrack();
                var marker = timeline.markerTrack.GetMarkers().OfType<WaitForInputMarker>().SingleOrDefault();
                if (marker == null) marker = timeline.markerTrack.CreateMarker<WaitForInputMarker>(11.5);
                marker.time = 11.5;
                marker.name = "Wait for NEXT (Human + Cat)";
                marker.Human = new ExposedReference<Animator> { exposedName = "NNN_WAIT_HUMAN" };
                marker.Cat = new ExposedReference<Animator> { exposedName = "NNN_WAIT_CAT" };
                marker.HumanLoop = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/NNN/Human/Animation/HUMAN_IDLE_STAND.anim");
                marker.CatLoop = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/NekoLegends/Nekos/NekoMew/Animations/Neko - standing idle.anim");
                if (marker.HumanLoop == null || marker.CatLoop == null) throw new InvalidOperationException("Missing wait loop clip.");
                marker.BlendSeconds = .3f;
                director.SetReferenceValue(marker.Human.exposedName, human);
                director.SetReferenceValue(marker.Cat.exposedName, cat);
                EditorUtility.SetDirty(marker); EditorUtility.SetDirty(timeline.markerTrack); EditorUtility.SetDirty(timeline);
                AssetDatabase.SaveAssetIfDirty(timeline);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Input wait configured: FirstContact at 11.5 sec, blend 0.3 sec.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("NNN/Playable/Verify Timeline Input Wait")]
        public static void Verify()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject root = null;
            var report = new List<string>();
            try
            {
                root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
                var director = root.GetComponentInChildren<PlayableDirector>(true);
                director.playOnAwake = false;
                var marker = ((TimelineAsset)director.playableAsset).markerTrack.GetMarkers().OfType<WaitForInputMarker>().Single();
                var human = marker.Human.Resolve(director); var cat = marker.Cat.Resolve(director);
                Check(human != null && cat != null, "Actor bindings", report);
                human.Rebind(); cat.Rebind();
                director.timeUpdateMode = DirectorUpdateMode.Manual;
                var wait = director.gameObject.AddComponent<TimelineInputWait>();
                wait.ManualTick = true; wait.Begin(director);
                director.Play(); director.time = marker.time; director.Evaluate();
                var hRoot = human.transform.localPosition; var cRoot = cat.transform.localPosition;
                var hBones = human.GetComponentsInChildren<Transform>(); var cBones = cat.GetComponentsInChildren<Transform>();
                var entryPose = hBones.Concat(cBones).Select(b=>b.localRotation).ToArray();
                wait.Tick(0);
                Check(MaxAngle(hBones.Concat(cBones).ToArray(), entryPose)<.1f, "Blend-in starts at the frozen pose", report);
                Check(wait.Active && !wait.WaitingForInput && !wait.Resume(), "Enter / ignore early input", report);
                for (int i=0;i<30;i++) wait.Tick(1f/60);
                Check(wait.WaitingForInput && director.state == PlayState.Paused, "Input gate ready", report);
                var hPose = hBones.Select(b=>b.localRotation).ToArray(); var cPose = cBones.Select(b=>b.localRotation).ToArray();
                float hMotion=0, cMotion=0;
                for(int i=0;i<300;i++)
                {
                    wait.Tick(1f/60);
                    for(int j=0;j<hBones.Length;j++) hMotion=Mathf.Max(hMotion,Quaternion.Angle(hPose[j],hBones[j].localRotation));
                    for(int j=0;j<cBones.Length;j++) cMotion=Mathf.Max(cMotion,Quaternion.Angle(cPose[j],cBones[j].localRotation));
                }
                Check(Math.Abs(director.time-marker.time)<.00001, "Timeline clock held for 5 sec", report);
                Check(wait.Loops.Count==2 && hMotion>.01f && cMotion>.01f, $"Both skeletons animate (human {hMotion:F3} deg, cat {cMotion:F3} deg)", report);
                Check(Vector3.Distance(hRoot,human.transform.localPosition)<.0001 && Vector3.Distance(cRoot,cat.transform.localPosition)<.0001, "Roots remain fixed", report);
                var beforeResume = hBones.Concat(cBones).Select(b=>b.localRotation).ToArray();
                Check(wait.Resume() && !wait.Resume(), "Resume once / ignore duplicate input", report);
                wait.Tick(0);
                Check(MaxAngle(hBones.Concat(cBones).ToArray(), beforeResume)<.1f, "Blend-out starts without a pose jump", report);
                for(int i=0;i<30;i++) wait.Tick(1f/60);
                Check(MaxAngle(hBones.Concat(cBones).ToArray(), entryPose)<.1f, "Blend-out returns to the exact Timeline pose", report);
                Check(!wait.Active && director.state==PlayState.Playing, "Blend out resumes Timeline", report);
                wait.Tick(1f/60);
                Check(wait.GatesEntered==1 && !wait.Active, "Consumed marker does not retrigger", report);
                // Restarting the Shot resets consumption and cancellation restores the output targets.
                wait.Begin(director); director.time=marker.time; director.Evaluate(); wait.Tick(.5f);
                Check(wait.WaitingForInput, "Restart can wait again", report);
                wait.Cancel(); director.time=marker.time+.1; director.Evaluate();
                Check(!wait.Active && wait.Loops.Count==0, "Cancel releases loop graphs", report);
                director.Stop();
                report.Add("PASS: isolated input-wait regression");
            }
            catch(Exception e) { report.Add("FAIL: "+e); Debug.LogException(e); }
            finally
            {
                if(root!=null) UnityEngine.Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(scene);
                Directory.CreateDirectory("outputs");
                File.WriteAllLines("outputs/timeline-input-wait-tests.txt",report);
                Debug.Log(string.Join("\n",report));
            }
        }
        private static float MaxAngle(Transform[] bones, Quaternion[] pose)
        { float result=0; for(int i=0;i<bones.Length;i++) result=Mathf.Max(result,Quaternion.Angle(bones[i].localRotation,pose[i])); return result; }
        private static void Check(bool condition,string label,List<string> report)
        { if(!condition) throw new InvalidOperationException(label); report.Add("PASS: "+label); }
    }
}
