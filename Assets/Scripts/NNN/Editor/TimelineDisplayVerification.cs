using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;
namespace NNN.Editor
{
    public static class TimelineDisplayVerification
    {
        private const string Path = "Assets/NNN/Timeline/PF_Kota_FirstContact_Street.playable";
        [MenuItem("NNN/Playable/Configure First Contact Display Markers")]
        public static void Configure()
        {
            var asset=AssetDatabase.LoadAssetAtPath<TimelineAsset>(Path);
            asset.CreateMarkerTrack();
            // Only the first setup creates defaults; subsequent calls preserve hand-authored timing.
            if(TimelineDisplaySequence.Tracks(asset).SelectMany(t=>t.GetMarkers()).Any(m=>m is ObservationLogMarker || m is HumanLineMarker))
            { Debug.Log("Display markers already configured; existing timings preserved."); return; }
            double[] times={0,5.7666667,9.45,12.5,15,16};
            for(int i=0;i<times.Length;i++)
            { var m=asset.markerTrack.CreateMarker<ObservationLogMarker>(times[i]); m.LogIndex=i; m.LogId=SatoKotaObservationFactory.CreateRoute().Events.Single(e=>e.Id==SatoKotaObservationFactory.Contact).Logs[i].LogId; m.name=m.LogId; EditorUtility.SetDirty(m); }
            var line=asset.markerTrack.CreateMarker<HumanLineMarker>(12.2);
            line.LineId="D01_SATO_FRIENDLY_CAT"; line.StepIndex=2; line.LineIndex=0; line.DurationSeconds=2.5f; line.name="Human Line: 人懐っこいな";
            line.EndMode=HumanLineEndMode.InputWaitReleased;
            EditorUtility.SetDirty(line); EditorUtility.SetDirty(asset.markerTrack); EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log("First Contact: six log markers, Human Line 12.2 sec, clear on next input wait release.");
        }
        [MenuItem("NNN/Playable/Configure First Contact Event Image Marker")]
        public static void ConfigureEventImage()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Configure outside Play mode.");
            var asset = AssetDatabase.LoadAssetAtPath<TimelineAsset>(Path);
            var markers = TimelineDisplaySequence.Tracks(asset).SelectMany(t => t.GetMarkers()).Distinct().ToArray();
            if (markers.OfType<EventImageMarker>().Any())
            { Debug.Log("First Contact image marker already exists; authored settings preserved."); return; }
            var source = markers.OfType<ObservationLogMarker>().Single(m => m.LogIndex == 4);
            var image = AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath("f615657784650dd44ae8fe1c3d2433d1"));
            if (image == null) throw new InvalidOperationException("First Contact event image is missing.");
            Undo.RegisterCompleteObjectUndo(asset.markerTrack, "Add First Contact Event Image");
            var marker = asset.markerTrack.CreateMarker<EventImageMarker>(source.time);
            Undo.RegisterCreatedObjectUndo(marker, "Add First Contact Event Image");
            marker.name = "Event Image: 初接触・頬寄せ";
            marker.Image = image;
            marker.EventCgId = "KOTA_FIRST_CONTACT";
            EditorUtility.SetDirty(marker); EditorUtility.SetDirty(asset.markerTrack); EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            UnityEditor.Timeline.TimelineEditor.Refresh(UnityEditor.Timeline.RefreshReason.ContentsAddedOrRemoved);
            var nextWait = markers.OfType<WaitForInputMarker>().Where(m => m.time >= source.time).OrderBy(m => m.time).FirstOrDefault();
            Debug.Log($"First Contact Event Image configured: {source.time:0.###} sec; clear on input release at {nextWait?.time:0.###} sec.");
        }

        [MenuItem("NNN/Playable/Verify Timeline Display Markers")]
        public static void Verify()
        {
            var report=new List<string>();
            TimelineAsset temporary=null;
            try
            {
                var asset=AssetDatabase.LoadAssetAtPath<TimelineAsset>(Path);
                var humanMarker=TimelineDisplaySequence.Tracks(asset).SelectMany(t=>t.GetMarkers()).Distinct().OfType<HumanLineMarker>().Single(m=>m.StepIndex==2);
                var definitions=AssetDatabase.FindAssets("t:ObservationPresentationDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<ObservationPresentationDefinition>(AssetDatabase.GUIDToAssetPath(g)));
                Check(definitions.Any(d=>humanMarker.Resolve(d,"KOTA_FIRST_CONTACT","STREET")?.Text == "……人懐っこいな"),"Existing serialized Human Line resolves past empty inline Lines",report);
                var player=new TimelineDisplaySequence(asset);
                var logs=new List<int>(); int lines=0; bool visible=false;
                player.Log+=logs.Add; player.Line+=m=>{lines++;visible=true;}; player.Clear+=()=>visible=false; player.Reset+=logs.Clear;
                Check(player.HasLogs && player.HasLines,"Authored display channels",report);
                player.Tick(0); Check(logs.SequenceEqual(new[]{0}),"First log at zero",report);
                player.Tick(12.2); Check(logs.SequenceEqual(new[]{0,8,1,2}) && lines==3 && visible,"Logs and Human Line before input gate",report);
                for(int i=0;i<100;i++) player.Tick(12.2);
                Check(lines==3 && visible && logs.Count==4,"Paused time retains line without duplicate events",report);
                player.ReleaseInputWait(12.2); Check(!visible,"Accepted input clears default line",report);
                player.Tick(12.2); Check(!visible,"Return blend does not redisplay line",report);
                player.Tick(12.5); Check(logs.Count==5 && !visible,"Resume advances next log",report);
                player.Tick(16); Check(logs.SequenceEqual(new[]{0,8,1,2,3,4,5}) && visible,"Skipped frame catches all logs and clears line",report);
                player.Tick(0); Check(logs.SequenceEqual(new[]{0}) && !visible,"Rewind rebuilds display",report);
                temporary=ScriptableObject.CreateInstance<TimelineAsset>();
                player=new TimelineDisplaySequence(temporary);
                Check(!player.HasLogs && !player.HasLines,"Unmarked Shot retains fallback",report);
                temporary.CreateMarkerTrack();
                temporary.markerTrack.CreateMarker<ObservationLogMarker>(1);
                var m=temporary.markerTrack.CreateMarker<HumanLineMarker>(1); m.DurationSeconds=2; m.EndMode=HumanLineEndMode.Duration;
                var order=new List<string>(); player=new TimelineDisplaySequence(temporary);
                player.Log+=i=>order.Add("log"); player.Line+=x=>order.Add("line"); player.Clear+=()=>order.Add("clear");
                player.Tick(1); Check(string.Join(",",order)=="log,line","Same-time log precedes line",report);
                player.ReleaseInputWait(1); Check(order.Last()=="line","Duration line survives input release",report);
                player.Tick(3); Check(order.Last()=="clear","Timeline duration expires line",report);
                m.EndMode=HumanLineEndMode.InputWaitReleased;
                player=new TimelineDisplaySequence(temporary); visible=false; int clears=0;
                player.Line+=x=>visible=true; player.Clear+=()=>{visible=false;clears++;};
                player.Tick(10); Check(visible,"Default line ignores duration until input release",report);
                player.ReleaseInputWait(10); player.ReleaseInputWait(10);
                Check(!visible && clears==1,"Repeated release clears only once",report);
                player.Tick(0); player.ReleaseInputWait(1);
                Check(!visible,"Same-time line is processed before input release",report);
                m.EndMode=HumanLineEndMode.ExplicitClear;
                player=new TimelineDisplaySequence(temporary); player.Line+=x=>visible=true; player.Clear+=()=>visible=false;
                player.Tick(1); player.ReleaseInputWait(10); Check(visible,"Explicit line survives duration and input release",report);
                temporary.markerTrack.CreateMarker<ClearHumanLineMarker>(11);
                player=new TimelineDisplaySequence(temporary); player.Line+=x=>visible=true; player.Clear+=()=>visible=false;
                player.Tick(11); Check(!visible,"Explicit Clear remains supported",report);
                var imageMarker=temporary.markerTrack.CreateMarker<EventImageMarker>(2);
                imageMarker.EventCgId="TEST_IMAGE";
                player=new TimelineDisplaySequence(temporary);
                bool imageVisible=false; int imageCount=0, imageClears=0;
                player.Image+=x=>{imageVisible=true; imageCount++;};
                player.ClearImage+=()=>{imageVisible=false; imageClears++;};
                Check(player.HasImages,"Image channel detected",report);
                player.Tick(2); player.Tick(2); player.Tick(10);
                Check(imageVisible && imageCount==1,"Image holds during wait without repeating",report);
                player.ReleaseInputWait(10); player.ReleaseInputWait(10);
                Check(!imageVisible && imageClears==1,"Input release clears image once",report);
                player.Tick(0); player.ReleaseInputWait(2);
                Check(!imageVisible && imageCount==2,"Same-time image clears on release",report);
                player.Tick(0); player.Tick(2); player.Tick(0);
                Check(!imageVisible,"Rewind clears image",report);
                var secondImage=temporary.markerTrack.CreateMarker<EventImageMarker>(3);
                secondImage.EventCgId="SECOND_IMAGE";
                string shown=null;
                player=new TimelineDisplaySequence(temporary);
                player.Image+=x=>shown=x.EventCgId;
                player.Tick(3);
                Check(shown=="SECOND_IMAGE","New image replaces previous image",report);
            }
            catch(Exception e) { report.Add("FAIL: "+e); Debug.LogException(e); }
            finally
            {
                if(temporary!=null) UnityEngine.Object.DestroyImmediate(temporary);
                Directory.CreateDirectory("outputs"); File.WriteAllLines("outputs/timeline-display-tests.txt",report); Debug.Log(string.Join("\n",report));
            }
        }
        private static void Check(bool ok,string label,List<string> report)
        { if(!ok) throw new InvalidOperationException(label); report.Add("PASS: "+label); }
    }
}
