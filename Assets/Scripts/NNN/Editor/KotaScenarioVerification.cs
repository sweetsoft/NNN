#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace NNN.Editor
{
    [InitializeOnLoad]
    public static class KotaScenarioVerification
    {
        static readonly string[] A = { "S_INV_HUMAN","S_INV_HOME","S_INV_CAT","S_OP02","S_OP04","S_WATCH","S_WATCH" };
        static readonly string[] B = { "S_INV_HOME","S_INV_HOME","S_OP01","S_INV_CAT","S_OP05","S_INV_HUMAN","S_INV_HOME" };
        static readonly string[] C = Enumerable.Repeat("S_INV_HUMAN",7).ToArray();
        static readonly string[] Repair = { "S_INV_HUMAN","S_INV_CAT","S_INV_HOME","S_INV_HOME","S_INV_HUMAN","S_WATCH","S_WATCH" };
        static readonly string[] NaturalRepair = { "S_INV_HUMAN","S_INV_HOME","S_INV_CAT","S_INV_HOME","S_OP05","S_OP04","S_INV_HOME" };
        static readonly string[] Watch = Enumerable.Repeat("S_WATCH",7).ToArray();
        const string PlayKey = "NNN.FlagScenario.PlayVerification";
        static double deadline;
        static bool timelineSeen, normalSeen;
        static bool actionUiUsed;
        static int cgCount;
        static readonly List<string> lines = new List<string>();
        static SatoHachiPlayableController subscribed;
        static KotaScenarioVerification() { EditorApplication.update += Tick; }
        static void Check(bool condition,string message) { if (!condition) throw new Exception(message); }
        static void Reject(Action action,string message)
        { bool threw=false; try { action(); } catch (InvalidOperationException) { threw=true; } Check(threw,message); }
        static string Snapshot(KotaScenarioRunner r) => string.Join(",",r.Story.OrderBy(x=>x))+"|"+string.Join(",",r.State.WorldFlags.OrderBy(x=>x))+"|"+
            string.Join(",",r.State.PlayerKnowledgeFlags.OrderBy(x=>x))+"|"+r.Conflict+"|"+r.Ending+"|"+r.Incident;
        static KotaScenarioRunner Run(ObservationRouteDefinition route,string[] plan,out string trace)
        {
            var r=new KotaScenarioRunner(route); var events=new List<string>();
            for(int day=1;day<=11;day++)
            {
                r.BeginDay(day);
                Reject(()=>r.BeginDay(day),"duplicate day");
                if(day==4) Check(r.State.Relationship.HomeReadiness==HomePreparation.All && r.State.Relationship.Cohabitation==CohabitationState.LivingTogether,"DAY4 readiness");
                if(r.RequiresAction)
                {
                    Check(r.Scenes.Count==0 && r.TodayShots.Count==0,"pre-action spoilers");
                    Reject(()=>r.EvaluateDay(),"evaluation before choice");
                    string action=plan[day-4]; r.Choose(action);
                    Check(r.Scenes.Count==0,"result before scenes");
                    if(action.StartsWith("S_OP")) Check(r.Actions.Single(x=>x.Id==action).Effect.AddWorldFlags.All(r.State.WorldFlags.Contains),"same day effect");
                    Check(r.State.PendingOperations.Count==0,"no pending operation");
                    Reject(()=>r.Choose(action),"duplicate action");
                    r.EvaluateDay();
                }
                else Reject(()=>r.Choose(KotaScenarioRunner.Watch),"intro/ending action forbidden");
                Reject(()=>r.EvaluateDay(),"duplicate scenario");
                events.Add(day+":"+string.Join(",",r.TodayShots));
                Check(!(r.TodayShots.Contains("M02") && r.TodayShots.Contains("M03")),"incident exclusion");
                Check(r.Scenes.Count>0 && r.Scenes.All(x=>x.Logs.Count>0),"scene coverage");
                r.CompleteObservation(); r.CompleteReport(); r.EndDay();
            }
            Check(r.State.PlayerActionHistory.Count(x=>x.Day>0)==7,"seven actions");
            trace=string.Join("\n",events)+"\n"+Snapshot(r); return r;
        }
        [MenuItem("NNN/Scenario/Verify Kota Flags and Legacy")]
        public static void Verify()
        {
            var route=SatoKotaObservationFactory.CreateRoute();
            var report=new System.Text.StringBuilder("Kota flag scenario verification\n");
            var plans=new[]{A,B,C,Repair,NaturalRepair,Watch};
            var endings=new[]{SatoEndingType.PersonalTime,SatoEndingType.SharedWorkspace,SatoEndingType.StillLearning,SatoEndingType.StillLearning,SatoEndingType.SharedWorkspace,SatoEndingType.PersonalTime};
            for(int i=0;i<plans.Length;i++)
            {
                var r=Run(route,plans[i],out string first); Run(route,plans[i],out string second);
                Check(first==second,"deterministic plan "+i); Check(r.Ending==endings[i],"ending plan "+i+": "+r.Ending);
                if(i==3 || i==4) Check(r.Conflict==SatoConflictState.Reconciled,"repair path");
                report.AppendLine("PASS plan "+i+" / "+r.Ending+" / "+string.Join(",",plans[i])+"\n"+first);
            }
            // 全Flag組合せを使って、Ending枠の完全性と一意性を検証する。
            for(int bits=0;bits<8;bits++)
            {
                var r=new KotaScenarioRunner(route);
                if((bits&1)!=0) r.State.WorldFlags.Add(SatoKotaObservationFactory.PlayRoutine);
                if((bits&2)!=0) r.State.WorldFlags.Add(KotaScenarioRunner.Break);
                if((bits&4)!=0) r.State.WorldFlags.Add(SatoKotaObservationFactory.DeskSpot);
                Check(r.Days[11].Single(x=>x.Id=="11/ENDING").Branches.Count(b=>b.Required.All(r.Has)&&!b.Excluded.Any(r.Has))==1,"ending partition");
            }
            // 状態依存ACTIONの混合列を複数Seedで探索。ゲーム本体の選択は乱数を使用しない。
            for(int seed=0;seed<128;seed++)
            {
                var r=new KotaScenarioRunner(route); var random=new System.Random(seed);
                for(int day=1;day<=11;day++)
                {
                    r.BeginDay(day);
                    if(r.RequiresAction) { var options=r.Options().Where(x=>x.IsAvailable).ToArray(); r.Choose(options[random.Next(options.Length)].Definition.Id); r.EvaluateDay(); }
                    r.CompleteObservation();r.CompleteReport();r.EndDay();
                }
                Check(r.Ending!=SatoEndingType.None,"random route completion");
            }
            var probe=new KotaScenarioRunner(route);
            for(int day=1;day<=3;day++) { probe.BeginDay(day);probe.CompleteObservation();probe.CompleteReport();probe.EndDay(); }
            probe.BeginDay(4); probe.Choose(KotaScenarioRunner.HumanResearch); Check(probe.State.PlayerKnowledgeFlags.Contains(KotaScenarioRunner.Work),"early work knowledge");
            probe.EvaluateDay();probe.CompleteObservation();probe.CompleteReport();probe.EndDay();
            probe.BeginDay(5); probe.Choose(KotaScenarioRunner.CatResearch); Check(probe.State.PlayerKnowledgeFlags.Contains(SatoKotaObservationFactory.ProximityKnowledge),"early proximity knowledge");
            probe.EvaluateDay();probe.CompleteObservation();probe.CompleteReport();probe.EndDay();
            for(int day=6;day<=10;day++)
            {
                probe.BeginDay(day);
                if(day==8) Check(probe.Options().Single(x=>x.Definition.Id=="S_OP01").Visibility==NNNActionVisibility.Hidden,"expired operation");
                probe.Choose(day==8?KotaScenarioRunner.HumanResearch:KotaScenarioRunner.CatResearch);
                if(day==7) Check(probe.Investigation.AddedKnowledgeTags.Count==0,"repeat research has no duplicates");
                if(day==8) Check(probe.Investigation.AddedKnowledgeTags.Contains(KotaScenarioRunner.Deadline),"deadline additional information");
                probe.EvaluateDay();probe.CompleteObservation();probe.CompleteReport();probe.EndDay();
            }
            var input=new KotaScenarioInput(); input.Knowledge.Add("K_KOTA_HUMAN_PROXIMITY"); input.History.Add(new ObservationPlayerActionRecord {Day=0,ActionId="PRE_DISPATCH"});
            var carried=new KotaScenarioRunner(route,input); input.Knowledge.Clear(); input.History[0].ActionId="CHANGED";
            Check(carried.State.PlayerKnowledgeFlags.SetEquals(new[]{SatoKotaObservationFactory.ProximityKnowledge}) && carried.State.PlayerActionHistory[0].ActionId=="PRE_DISPATCH","input copy/alias");
            var highPlan=new[]{"S_INV_HOME","S_INV_CAT","S_OP03","S_INV_HUMAN","S_OP04","S_WATCH","S_WATCH"};
            var high=Run(route,highPlan,out _); Check(high.State.WorldFlags.Contains(SatoKotaObservationFactory.Tower),"vertical route operation");
            var invalid=new KotaScenarioRunner(route); invalid.Days[1][0].Branches.Add(invalid.Days[1][0].Branches[0]); Reject(()=>invalid.BeginDay(1),"overlapping branch");
            invalid=new KotaScenarioRunner(route); invalid.Days[1][0].Branches.Clear(); Reject(()=>invalid.BeginDay(1),"missing branch");
            invalid=new KotaScenarioRunner(route); invalid.Shots.Remove("D01"); Reject(()=>invalid.Validate(),"missing shot");
            bool unsupported=false;try { new KotaScenarioRunner(route,new KotaScenarioInput { DispatchSituation="PARK" }); } catch(NotSupportedException) {unsupported=true;}
            Check(unsupported,"unsupported dispatch");
            report.AppendLine("PASS: 128 mixed policies / partition / duplicate guards / readiness / immediate knowledge / unsupported dispatch / expiry / repeated research / deadline update / input copy / vertical operation");
            Directory.CreateDirectory("outputs"); File.WriteAllText("outputs/kota-scenario-tests.txt",report.ToString());
            SatoHachiVerification.Verify(); SatoHachiInsightVerification.Verify();
            Debug.Log("FLAG SCENARIO: PASS / A B C / repair / 128 policies / Hachi regression");
        }
        public static void RunBatch()
        { try { Verify(); NNNObservationBatchRunner.RunStressTest(); } catch(Exception e) { Debug.LogException(e);EditorApplication.Exit(1); } }
        public static void RunPlayBatch()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SatoKotaVerticalSlice.unity");
            SessionState.SetBool(PlayKey,true); EditorApplication.isPlaying=true;
        }
        static void Tick()
        {
            if(!SessionState.GetBool(PlayKey,false)||!EditorApplication.isPlaying) return;
            try
            {
                if(deadline==0) deadline=EditorApplication.timeSinceStartup+300;
                Check(EditorApplication.timeSinceStartup<deadline,"play timeout");
                var c=UnityEngine.Object.FindFirstObjectByType<SatoHachiPlayableController>();
                if(c==null||c.Scenario==null) return;
                if(subscribed==null) { subscribed=c;c.Presentation.LinePresented+=line=>lines.Add(line.Text);c.Presentation.EventCgRequested+=id=>cgCount++; }
                c.AutoAdvance=true;c.GuidedMode=true;
                if(c.Day==4 && c.Phase==ObservationDayPhase.ActionSelection && !c.IsTransitioning && !actionUiUsed)
                {
                    // 実際のuGUIイベント経由で「調査→佐藤の生活」を選ぶ。
                    var ui=UnityEngine.Object.FindFirstObjectByType<SatoHachiPlayableUI>();
                    ui.ActionButtons[0].onClick.Invoke();ui.ActionButtons[1].onClick.Invoke();
                    Check(c.Scenario.SelectedAction==KotaScenarioRunner.HumanResearch,"uGUI research selection");actionUiUsed=true;
                }
                if(c.Presentation.UsesTimeline && c.Presentation.IsPlaying)
                {
                    timelineSeen=true;
                    Check(!c.Presentation.Actions.Human.gameObject.activeSelf && !c.Presentation.Actions.Cat.gameObject.activeSelf,"shared actors during timeline");
                }
                if(c.Day>=2 && c.Presentation.IsPlaying && !c.Presentation.UsesTimeline) normalSeen=true;
                if(!c.SliceComplete) return;
                Check(c.Measurements.Count==11 && c.Scenario.State.PlayerActionHistory.Count(x=>x.Day>0)==7,"play complete");
                Check(c.Scenario.Ending==SatoEndingType.PersonalTime,"guided ending");
                Check(timelineSeen&&normalSeen,"timeline and normal playback");
                var expected=Run(SatoKotaObservationFactory.CreateRoute(),A,out _);
                Check(Snapshot(expected)==Snapshot(c.Scenario),"presentation isolation");
                Check(lines.Contains("……人懐っこいな")&&lines.Contains("え、ちょっと"),"intro human lines");
                Check(cgCount>0,"CG notification");
                Check(actionUiUsed,"action UI used");
                VerifyFallback(c);
                File.WriteAllText("outputs/kota-scenario-playmode.txt","PASS: DAY1-11 / seven actions / Ending A / Timeline / shared Actor isolation / normal Shot restoration / Human Line / CG / uGUI selection / missing Timeline fallback / Reset / presentation invariance\nCSV: "+c.CsvPath);
                SessionState.SetBool(PlayKey,false);EditorApplication.Exit(0);
            }
            catch(Exception e) { Debug.LogException(e);SessionState.SetBool(PlayKey,false);EditorApplication.Exit(1); }
        }
        static void VerifyFallback(SatoHachiPlayableController c)
        {
            string before=Snapshot(c.Scenario);
            var original=c.Presentation.Actions.Definition;
            var copy=UnityEngine.Object.Instantiate(original);
            var binding=copy.Stages.Single(x=>x.EventId==SatoKotaObservationFactory.Contact && x.SceneId=="STREET");
            var holder=new GameObject("Fallback verification");holder.SetActive(false);
            var prefab=UnityEngine.Object.Instantiate(binding.StagePrefab,holder.transform);
            foreach(var d in prefab.GetComponentsInChildren<UnityEngine.Playables.PlayableDirector>(true)) d.playableAsset=null;
            binding.StagePrefab=prefab;c.Presentation.Actions.Definition=copy;
            c.Presentation.SetupScene(new ObservationScene {EventId=binding.EventId,SceneId=binding.SceneId,Logs=new List<ObservationLogEntry>()});
            Check(!c.Presentation.UsesTimeline,"missing asset fallback");
            Check(c.Presentation.Actions.Human.gameObject.activeSelf&&c.Presentation.Actions.Cat.gameObject.activeSelf,"fallback actors");
            c.Presentation.ResetShotTelemetry();c.Presentation.Actions.Definition=original;
            UnityEngine.Object.Destroy(holder);UnityEngine.Object.Destroy(copy);
            Check(before==Snapshot(c.Scenario),"reset/fallback isolation");
        }
    }
}
#endif
