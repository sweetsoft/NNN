#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using K = NNN.SatoKotaObservationFactory;

namespace NNN.Editor
{
    /// <summary>
    /// 保存されたSceneをPlayModeで動かし、共有Controllerから最終日まで到達することを確認する。
    /// 自動送りは進行・接続の回帰確認用であり、読書速度や手動プレイのテンポ評価には使わない。
    /// </summary>
    [InitializeOnLoad]
    public static class SatoKotaPlayableVerification
    {
        // PlayModeへの移行でドメインがリロードされても、検証中であることをSessionStateに保持する。
        // staticコンストラクタがEditorの更新へ再接続し、Tick内でControllerの初期化を待つ。
        private const string Key = "NNN.KotaPlayableVerification";
        private static double deadline;
        private static bool humanAnimationAdvanced;
        private static readonly System.Collections.Generic.List<string> lines = new System.Collections.Generic.List<string>();
        private static bool listening;
        private static bool catAnimationAdvanced;
        static SatoKotaPlayableVerification() { EditorApplication.update += Tick; }
        /// <summary>Scene生成は別の検証入口が担当する。ここでは保存済みSceneの参照切れも検出する。</summary>
        public static void RunBatch()
        {
            EditorSceneManager.OpenScene(SatoKotaPlayableSceneBuilder.KotaScenePath);
            SessionState.SetBool(Key, true); EditorApplication.isPlaying = true;
        }
        private static void Tick()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 180;
            try
            {
                Check(EditorApplication.timeSinceStartup < deadline, "Kota playable timeout");
                var c = UnityEngine.Object.FindFirstObjectByType<SatoHachiPlayableController>();
                if (c == null || c.Simulator == null) return;
                if (!listening)
                {
                    listening = true;
                    c.Presentation.LinePresented += line => lines.Add(c.Day + ":" + line.Text);
                }
                if (c.Phase != ObservationDayPhase.Observing || c.SceneIndex < 0)
                    Check(c.Presentation.CurrentLine == null && c.Presentation.LineTimer == 0, "Human Line leaked outside observation");
                var catModel = c.Presentation.Actions.Cat.ModelAnimation;
                Check(catModel != null && catModel.Animator != null, "Cat 3D references");
                catAnimationAdvanced |= catModel.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime > .02f;
                c.AutoAdvance = true;
                var humanModel = c.Presentation.Actions.Human.ModelAnimation;
                Check(humanModel != null, "Human prefab reference");
                humanAnimationAdvanced |= humanModel.MasterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime > .02f;
                Check(c.Route.Cat.Id == "CAT_KOTA" && c.Definition.CatName == "コタ", "Wrong demo content");
                Check(c.Presentation.BackgroundId.StartsWith("HOME") || c.Presentation.BackgroundId.StartsWith("INTRO_HOME")
                    || (c.Day <= 2 && c.Presentation.BackgroundId == "RESIDENTIAL_EVENING"), "Unexpected background");
                if (c.Day <= 2) Check((c.Presentation.CurrentStage != null ? c.Presentation.CurrentStage.Preparation : c.Presentation.PreparationProps).All(x => !x.Prop.gameObject.activeInHierarchy), "Early cat supplies");
                if (c.Presentation.EventId == K.Living && (c.Presentation.SceneId == "USE" || c.Presentation.SceneId == "NIGHT"))
                    Check(c.Presentation.PreparationProps.All(x => x.Prop.gameObject.activeInHierarchy), "DAY3 supplies visible");
                Check(string.IsNullOrEmpty(c.Error), c.Error);
                foreach (var prop in c.Presentation.CurrentStage != null ? c.Presentation.CurrentStage.WorldVisibility : c.Presentation.WorldProps)
                {
                    bool allowed = c.Simulator.State.WorldFlags.Contains(prop.Flag) != prop.HideWhenSet;
                    // Worldは表示可能性を決める。Scene内のStored/Hiddenで一時非表示になるPropもある。
                    bool temporaryHidden = c.Presentation.ActiveProps.Any(x => x.gameObject == prop.Target &&
                        (x.State == ScenePropState.Stored || x.State == ScenePropState.Hidden));
                    Check(prop.Target.activeSelf == (allowed && !temporaryHidden), "World prop visibility");
                }
                if (!c.SliceComplete) return;
                Check(lines.SequenceEqual(new[] { "1:……人懐っこいな", "2:あ、昨日の猫", "2:……ついてくるの？", "2:え、ちょっと", "2:……どうしよう",
                    "3:とりあえず、これくらいあれば……", "3:帰る気、ないのかな", "4:そこは仕事するところ", "4:……また来た" }), "Human Line occurrence/order");
                Debug.Log("HUMAN LINE: PASS / DAY1-4 order / fast occurrence / review and day isolation");
                Check(humanAnimationAdvanced, "Stepped human animation must advance during Play Mode");
                HumanPrefabSceneSetup.Verify(c.Presentation.Actions.Human);
                Check(catAnimationAdvanced, "Cat model animation advances");
                CatModelSceneSetup.Verify(c.Presentation.Actions.Cat);
                Check(c.Measurements.Count == 11 && c.Reviews.Count == 11 && c.Measurements.All(x => x.Scenes > 0 && x.Seconds > 0), "Playable completion/telemetry");
                Check(c.Measurements.All(x => x.Clicks == x.Scenes + 5), "Shared input flow");
                // Viewを通さない日次実行と照合し、アニメーションやUIが物語の結果を変えていないか調べる。
                var baseline = new ObservationSimulator(K.CreateRoute(), c.Seed);
                for (int day = 1; day <= 11; day++)
                {
                    baseline.BeginDay(day); baseline.CompleteObservation(); baseline.CompleteCatReport(); baseline.ApplyNNNAction(K.GuidedActions[day - 1]);
                    var expected = baseline.EndDay(); var actual = c.DayResults[day - 1];
                    Check(expected.MajorEventId == actual.MajorEventId && expected.NormalActionIds.SequenceEqual(actual.NormalActionIds)
                        && expected.CatReport.Text == actual.CatReport.Text && expected.StateAfter.ToString() == actual.StateAfter.ToString(), "Presentation invariance DAY" + day);
                }
                foreach (var stage in c.Definition.LogStages)
                {
                    Check(c.Route.Events.Any(x => x.Id == stage.EventId && x.Logs.Count(log => (log.SceneId ?? "") == (stage.SceneId ?? "")) > stage.StepIndex), "Invalid log binding");
                    foreach (var marker in new[] { stage.CatMarker, stage.CatDestination, stage.HumanMarker, stage.PropDestination }.Where(x => !string.IsNullOrEmpty(x)))
                        Check(c.Presentation.Markers.Find(marker) != null, "Missing marker " + marker);
                    foreach (var step in stage.Steps)
                    {
                        if (!string.IsNullOrEmpty(step.TargetPointId)) Check(c.Presentation.Markers.Find(step.TargetPointId) != null, "Missing step point");
                        if (!string.IsNullOrEmpty(step.TargetPropId)) Check(c.Presentation.Props.Any(x => x.Id == step.TargetPropId), "Missing step prop");
                    }
                }
                // 終了位置は最後のSceneのSetup次第。永続位置ではなく演出回数とWorld由来状態を確認する。
                var pen = c.Presentation.ActiveProps.Single(x => x.Id == "PEN");
                Check(pen.Moves + (c.Presentation.ShotPropMoves.TryGetValue("PEN", out var penMoves) ? penMoves : 0) == 2, "Two pen drop sequences");
                Check(c.Presentation.Props.Single(x => x.Id == "FRAGILE").Moves == 1, "Human clearing presentation");
                var fragile = c.Presentation.Props.Single(x => x.Id == "FRAGILE");
                Check(fragile.State == ScenePropState.Stored && !fragile.gameObject.activeSelf && Vector3.Distance(fragile.transform.position, c.Presentation.Markers.Find("Object_Storage").position) < .05f, "World setup reconstructs storage");
                Check(c.Route.Events.SelectMany(x => x.Logs).All(x => c.Definition.Actions.Any(a => a.ActionId == x.ActionId)), "Animation mapping coverage");
                Debug.Log("KOTA PLAYABLE: PASS / DAY1-11 / pen drops x2 / human clearing / world props / action mapping / presentation invariance. CSV: " + c.CsvPath);
                SessionState.SetBool(Key, false);
                PresentationV02Verification.Run(c, () =>
                {
                    c.AutoAdvance = false; c.Restart();
                    Check(c.Presentation.Props.Single(x => x.Id == "PEN").Moves == 0 && fragile.Moves == 0 && fragile.State == ScenePropState.Normal && Vector3.Distance(fragile.transform.position, fragile.RestMarker.position) < .05f, "Replay prop reset");
                    SatoKotaVerification.Verify();
                    SatoHachiVerification.Verify(); SatoHachiInsightVerification.Verify();
                    NNNObservationBatchRunner.RunStressTest();
                });
            }
            catch (Exception e) { Debug.LogException(e); SessionState.SetBool(Key, false); EditorApplication.Exit(1); }
        }
        private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    }
}
#endif
