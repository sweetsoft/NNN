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
            { var m=asset.markerTrack.CreateMarker<ObservationLogMarker>(times[i]); m.LogIndex=i; m.name="Log " + i; EditorUtility.SetDirty(m); }
            var line=asset.markerTrack.CreateMarker<HumanLineMarker>(12.2);
            line.StepIndex=2; line.LineIndex=0; line.DurationSeconds=2.5f; line.name="Human Line: 人懐っこいな";
            var clear=asset.markerTrack.CreateMarker<ClearHumanLineMarker>(14.7); clear.name="Clear Human Line";
            EditorUtility.SetDirty(line); EditorUtility.SetDirty(clear); EditorUtility.SetDirty(asset.markerTrack); EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log("First Contact: six log markers, Human Line 12.2 sec, Clear 14.7 sec.");
        }
        [MenuItem("NNN/Playable/Verify Timeline Display Markers")]
        public static void Verify()
        {
            var report=new List<string>();
            TimelineAsset temporary=null;
            try
            {
                var asset=AssetDatabase.LoadAssetAtPath<TimelineAsset>(Path);
                var humanMarker=TimelineDisplaySequence.Tracks(asset).SelectMany(t=>t.GetMarkers()).Distinct().OfType<HumanLineMarker>().Single();
                var definitions=AssetDatabase.FindAssets("t:ObservationPresentationDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<ObservationPresentationDefinition>(AssetDatabase.GUIDToAssetPath(g)));
                Check(definitions.Any(d=>humanMarker.Resolve(d,"KOTA_FIRST_CONTACT","STREET")?.Text == "……人懐っこいな"),"Existing serialized Human Line resolves past empty inline Lines",report);
                var player=new TimelineDisplaySequence(asset);
                var logs=new List<int>(); int lines=0; bool visible=false;
                player.Log+=logs.Add; player.Line+=m=>{lines++;visible=true;}; player.Clear+=()=>visible=false; player.Reset+=logs.Clear;
                Check(player.HasLogs && player.HasLines,"Authored display channels",report);
                player.Tick(0); Check(logs.SequenceEqual(new[]{0}),"First log at zero",report);
                player.Tick(12.2); Check(logs.SequenceEqual(new[]{0,1,2}) && lines==1 && visible,"Logs and Human Line before input gate",report);
                for(int i=0;i<100;i++) player.Tick(12.2);
                Check(lines==1 && visible && logs.Count==3,"Paused time retains line without duplicate events",report);
                player.Tick(12.5); Check(logs.Count==4 && visible,"Resume advances next log",report);
                player.Tick(16); Check(logs.SequenceEqual(new[]{0,1,2,3,4,5}) && !visible,"Skipped frame catches all logs and clears line",report);
                player.Tick(0); Check(logs.SequenceEqual(new[]{0}) && !visible,"Rewind rebuilds display",report);
                temporary=ScriptableObject.CreateInstance<TimelineAsset>();
                player=new TimelineDisplaySequence(temporary);
                Check(!player.HasLogs && !player.HasLines,"Unmarked Shot retains fallback",report);
                temporary.CreateMarkerTrack();
                temporary.markerTrack.CreateMarker<ObservationLogMarker>(1);
                var m=temporary.markerTrack.CreateMarker<HumanLineMarker>(1); m.DurationSeconds=2;
                var order=new List<string>(); player=new TimelineDisplaySequence(temporary);
                player.Log+=i=>order.Add("log"); player.Line+=x=>order.Add("line"); player.Clear+=()=>order.Add("clear");
                player.Tick(1); Check(string.Join(",",order)=="log,line","Same-time log precedes line",report);
                player.Tick(3); Check(order.Last()=="clear","Timeline duration expires line",report);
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
