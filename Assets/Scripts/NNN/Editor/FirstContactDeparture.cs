using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace NNN.Editor
{
    public static class FirstContactDeparture
    {
        const string PrefabPath = "Assets/Playable/Kota/Shots/PF_D01_Sato_Kota_FirstContact_Street.prefab";
        const string TimelinePath = "Assets/NNN/Timeline/PF_Kota_FirstContact_Street.playable";
        const string DefinitionPath = "Assets/Playable/Kota/SatoKotaPresentation.asset";
        const double EndTime = 31;
        [MenuItem("NNN/Playable/Apply First Contact Departure")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Apply outside Play mode.");
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var d=root.GetComponentInChildren<PlayableDirector>(true);
                var a=(TimelineAsset)d.playableAsset;
                if(a.markerTrack.GetMarkers().OfType<HumanLineMarker>().Any(m=>m.StepIndex==6))
                { Debug.Log("Departure already configured; authored changes preserved."); return; }
                var tracks=TimelineDisplaySequence.Tracks(a).Distinct().ToArray();
                var human=tracks.OfType<AnimationTrack>().Single(t=>(d.GetGenericBinding(t) as Animator)?.name=="HumanPlayableDummy");
                var cat=tracks.OfType<AnimationTrack>().Single(t=>(d.GetGenericBinding(t) as Animator)?.name=="CatPlayableDummy");
                var humanMove=tracks.OfType<TransformTweenTrack>().Single(t=>(d.GetGenericBinding(t) as Transform)?.name=="HumanTransform");
                var catMove=tracks.OfType<TransformTweenTrack>().Single(t=>(d.GetGenericBinding(t) as Transform)?.name=="CatTransform");
                var walk=human.GetClips().Last(c=>((AnimationPlayableAsset)c.asset).clip.name=="HUMAN_WALK");
                var exitMove=humanMove.GetClips().Last();
                // 既存6m弱の退場ルートを約1m/sで歩く。Root Motionは既存の無効設定を維持。
                walk.duration=28-walk.start;
                exitMove.duration=28-exitMove.start;
                var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/NNN/Human/Animation/HUMAN_IDLE_STAND.anim");
                var standing=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/NekoLegends/Nekos/NekoMew/Animations/Neko - standing idle.anim");
                var sitting=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/NekoLegends/Nekos/NekoMew/Animations/Neko - sitting idle.anim");
                AddAnimation(human,idle,27.7,EndTime);
                var rub=cat.GetClips().Single(c=>((AnimationPlayableAsset)c.asset).clip.name=="Neko - headButting");
                rub.duration=20.3-rub.start;
                AddAnimation(cat,standing,19.9,22.917);
                var sit=cat.GetClips().Single(c=>((AnimationPlayableAsset)c.asset).clip==sitting);
                sit.duration=EndTime-sit.start;
                HoldAtEnd(humanMove,exitMove,28,EndTime);
                var turn=catMove.GetClips().Last();
                HoldAtEnd(catMove,turn,turn.end,EndTime);
                var wait=a.markerTrack.GetMarkers().OfType<WaitForInputMarker>().OrderBy(m=>m.time).Last();
                wait.HumanLoop=idle; wait.CatLoop=standing; EditorUtility.SetDirty(wait);
                var line=a.markerTrack.CreateMarker<HumanLineMarker>(20.5);
                line.name="Human Line: そろそろ帰らないと"; line.LineId="D01_SATO_TIME_TO_GO_HOME"; line.StepIndex=6;
                var leave=a.markerTrack.CreateMarker<ObservationLogMarker>(exitMove.start);
                leave.name="Log 6: 帰路"; leave.LogIndex=6; leave.LogId="D01_SATO_RETURN_HOME";
                var farewell=a.markerTrack.CreateMarker<ObservationLogMarker>(25);
                farewell.name="Log 7: 見送り"; farewell.LogIndex=7; farewell.LogId="D01_KOTA_SEE_OFF";
                var finalWait=a.markerTrack.CreateMarker<WaitForInputMarker>(30);
                finalWait.name="Wait: コタの余韻"; finalWait.Human=wait.Human; finalWait.Cat=wait.Cat;
                finalWait.HumanLoop=idle; finalWait.CatLoop=sitting; finalWait.BlendSeconds=.3f;
                foreach(var marker in a.markerTrack.GetMarkers()) EditorUtility.SetDirty((UnityEngine.Object)marker);
                foreach(var track in tracks) EditorUtility.SetDirty(track);
                a.durationMode=TimelineAsset.DurationMode.BasedOnClips;
                EditorUtility.SetDirty(a); EditorUtility.SetDirty(a.markerTrack);
                var definition=AssetDatabase.LoadAssetAtPath<ObservationPresentationDefinition>(DefinitionPath);
                SatoKotaIntroPresentation.AddDepartureLine(definition);
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssetIfDirty(a); AssetDatabase.SaveAssetIfDirty(definition);
                UnityEditor.Timeline.TimelineEditor.Refresh(UnityEditor.Timeline.RefreshReason.ContentsAddedOrRemoved);
                Debug.Log("DAY1 departure applied: line20.5 / walk22.483-28 / farewell25 / final wait30 / end31.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        static void AddAnimation(AnimationTrack track,AnimationClip anim,double start,double end)
        {
            var c=track.CreateClip<AnimationPlayableAsset>(); c.start=start; c.duration=end-start; c.displayName=anim.name;
            var a=(AnimationPlayableAsset)c.asset; a.clip=anim; a.loop=AnimationPlayableAsset.LoopMode.On;
            EditorUtility.SetDirty(a);
        }
        static void HoldAtEnd(TransformTweenTrack track,TimelineClip source,double start,double end)
        {
            var a=(TransformTweenClip)source.asset;
            var c=track.CreateClip<TransformTweenClip>(); c.start=start; c.duration=end-start; c.displayName="Departure: hold position";
            var b=(TransformTweenClip)c.asset; b.startLocation=a.endLocation; b.endLocation=a.endLocation;
            EditorUtility.SetDirty(b);
        }

        [MenuItem("NNN/Playable/Verify First Contact Departure")]
        public static void Verify()
        {
            var report=new StringBuilder();
            void Check(bool ok,string message) { if(!ok) throw new InvalidOperationException(message); report.AppendLine("PASS: "+message); }
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var d=root.GetComponentInChildren<PlayableDirector>(true); var a=(TimelineAsset)d.playableAsset;
                var tracks=TimelineDisplaySequence.Tracks(a).Distinct().ToArray();
                var markers=a.markerTrack.GetMarkers().ToArray();
                Check(Math.Abs(a.duration-EndTime)<.02,"31-second Timeline");
                Check(markers.OfType<ObservationLogMarker>().Select(m=>m.LogIndex).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,10)),"Original logs plus departure, farewell and phone observations");
                var line=markers.OfType<HumanLineMarker>().Single(m=>m.StepIndex==6);
                var definition=AssetDatabase.LoadAssetAtPath<ObservationPresentationDefinition>(DefinitionPath);
                Check(line.Resolve(definition,SatoKotaObservationFactory.Contact,"STREET")?.Text=="……そろそろ帰らないと","Departure Human Line resolves");
                Check(markers.OfType<HumanLineMarker>().Any(m=>m.StepIndex==2),"Original Human Line retained");
                var human=root.GetComponentsInChildren<Animator>(true).Single(x=>x.name=="HumanPlayableDummy");
                Check(!human.applyRootMotion && human.GetComponents<Component>().Any(c=>c.GetType().Name=="AnimatorPoseSynchronizer"),"Root motion disabled; pose synchronizer preserved");
                var finalWait=markers.OfType<WaitForInputMarker>().OrderBy(m=>m.time).Last();
                Check(finalWait.time==30 && finalWait.CatLoop.isLooping && finalWait.HumanLoop.isLooping,"Final input wait uses looping standing/sitting clips");
                Check(finalWait.Human.Resolve(d)!=null && finalWait.Cat.Resolve(d)!=null,"Final wait actor bindings resolve");
                var route=SatoKotaObservationFactory.CreateRoute();
                var contact=route.Events.Single(e=>e.Id==SatoKotaObservationFactory.Contact);
                Check(contact.Logs.Count==10 && contact.Logs[7].Text=="コタはその場から佐藤を見送った。","Observation facts appended without following");
                var move=tracks.OfType<TransformTweenTrack>().Single(t=>(d.GetGenericBinding(t) as Transform)?.name=="CatTransform");
                Check(move.GetClips().Where(c=>c.start>=22).All(c=> {
                    var t=(TransformTweenClip)c.asset; return Vector3.Distance(t.startLocation.Resolve(d).position,t.endLocation.Resolve(d).position)<.001f;
                }),"Cat never translates during departure");
                var humanMove=tracks.OfType<TransformTweenTrack>().Single(t=>(d.GetGenericBinding(t) as Transform)?.name=="HumanTransform");
                var end=((TransformTweenClip)humanMove.GetClips().Last().asset).endLocation.Resolve(d);
                var camera=root.GetComponentInChildren<Camera>(true); camera.aspect=16f/9f;
                Check(camera.WorldToViewportPoint(end.position).x>1.1f,"Human exit beyond frame with margin");
                var state=new KotaScenarioRunner(route);state.BeginDay(1);state.CompleteObservation();state.CompleteReport();state.EndDay();state.BeginDay(2);
                Check(state.Scenes.Any(c=>c.EventId==SatoKotaObservationFactory.Entry),"DAY2 reunion remains independent");
                TimelineDisplayVerification.Verify();
                KotaScenarioVerification.Verify();
                NNNObservationBatchRunner.StressTest1000Seeds();
                report.AppendLine("PASS: Kota fixed scenario / Hachi / Insight / Suzu stress regressions");
            }
            catch(Exception e) {report.AppendLine("FAIL: "+e);Debug.LogException(e);}
            finally {PrefabUtility.UnloadPrefabContents(root);File.WriteAllText("outputs/day1-departure-tests.txt",report.ToString());Debug.Log(report.ToString());}
        }

        [MenuItem("NNN/Playable/Inspect First Contact Departure")]
        public static void Inspect()
        {
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var b=new StringBuilder();
                var d=root.GetComponentInChildren<PlayableDirector>(true);
                var a=(TimelineAsset)d.playableAsset;
                b.AppendLine($"Director {d.name}; duration {a.duration}; mode {a.durationMode}");
                foreach(var t in TimelineDisplaySequence.Tracks(a).Distinct())
                {
                    var binding=d.GetGenericBinding(t);
                    b.AppendLine($"TRACK {t.name} {t.GetType().Name} => {binding}");
                    foreach(var c in t.GetClips())
                    {
                        var ac=c.asset as AnimationPlayableAsset;
                        b.AppendLine($"  {c.start:F3}-{c.end:F3} {c.displayName} clipIn={c.clipIn:F3} speed={c.timeScale} blend={c.blendInDuration}/{c.blendOutDuration} anim={ac?.clip?.name} path={AssetDatabase.GetAssetPath(ac?.clip)}");
                        if(c.asset is TransformTweenClip tw)
                            b.AppendLine($"  tween: {tw.startLocation.Resolve(d)?.name} -> {tw.endLocation.Resolve(d)?.name}");
                    }
                }
                foreach(var an in root.GetComponentsInChildren<Animator>(true))
                    b.AppendLine($"ACTOR {an.name} rootMotion={an.applyRootMotion} controller={an.runtimeAnimatorController?.name}; components={string.Join(",",an.GetComponents<Component>().Select(x=>x.GetType().Name))}");
                foreach(var tr in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name.Contains("Human") || t.name.Contains("Cat") || t.GetComponent<Camera>()!=null))
                    b.AppendLine($"TRANSFORM {tr.name} position={tr.position} rotation={tr.eulerAngles}");
                foreach(var guid in AssetDatabase.FindAssets("t:AnimationClip",new[]{"Assets/NNN/Human/Animation","Assets/NekoLegends/Nekos/NekoMew/Animations"}))
                {
                    var path=AssetDatabase.GUIDToAssetPath(guid);
                    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    b.AppendLine($"CLIP {clip.name} len={clip.length:F3} loop={clip.isLooping} speed={clip.averageSpeed} path={path}");
                }
                File.WriteAllText("outputs/day1-departure-inventory.txt",b.ToString());
                Debug.Log("First Contact departure inventory written.");
            }
            finally {PrefabUtility.UnloadPrefabContents(root);}
        }
    }
}
