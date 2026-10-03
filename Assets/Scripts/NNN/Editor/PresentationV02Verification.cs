#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using K = NNN.SatoKotaObservationFactory;

namespace NNN.Editor
{
    /// <summary>Simulationを停止したままPresentationだけを動かし、Scene独立性と逆流の不在を検証する。</summary>
    public static class PresentationV02Verification
    {
        public static void RunBatch()
        {
            try { SatoKotaPlayableSceneBuilder.CreateKotaScene(); SatoKotaPlayableVerification.RunBatch(); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        public static void Run(SatoHachiPlayableController controller, Action completed)
        {
            controller.AutoAdvance = false; controller.enabled = false;
            controller.StartCoroutine(Guard(Verify(controller), () => { controller.enabled = true; completed(); }));
        }
        private static IEnumerator Guard(IEnumerator test, Action completed)
        {
            double deadline = EditorApplication.timeSinceStartup + 35;
            while (true)
            {
                object next;
                try
                {
                    Check(EditorApplication.timeSinceStartup < deadline, "Presentation test timeout");
                    if (!test.MoveNext()) { completed(); yield break; }
                    next = test.Current;
                }
                catch (Exception e) { (test as IDisposable)?.Dispose(); Debug.LogException(e); EditorApplication.Exit(1); yield break; }
                yield return next;
            }
        }
        private static IEnumerator Verify(SatoHachiPlayableController c)
        {
            var p = c.Presentation; var cat = p.Actions.Cat; var human = p.Actions.Human;
            var original = p.Actions.Definition;
            var definition = UnityEngine.Object.Instantiate(original); p.Actions.Definition = definition;
            string before = Signature(c);
            var pen = p.Props.Single(x => x.Id == "PEN"); var fragile = p.Props.Single(x => x.Id == "FRAGILE");
            Action<string> onCg = null;
            try
            {
                // 視線は動く対象へ追従し、対象破棄・Sceneリセット時にはPrefab初期位置へ戻る。
                var humanModel = human.ModelAnimation;
                var look = humanModel.HumanView.LookTarget;
                var lookParent = look.parent;
                humanModel.ResetLook();
                var lookRest = look.localPosition;
                var gazeFixture = new GameObject("Gaze verification");
                try
                {
                    gazeFixture.transform.position = new Vector3(2, 1, 3);
                    humanModel.LookAt(gazeFixture.transform);
                    Check(Vector3.Distance(look.position, gazeFixture.transform.position) < .001f, "Look target initial position");
                    gazeFixture.transform.position += Vector3.right;
                    yield return null; yield return null;
                    Check(Vector3.Distance(look.position, gazeFixture.transform.position) < .001f && look.parent == lookParent, "Moving gaze target tracking/ownership");
                    UnityEngine.Object.Destroy(gazeFixture);
                    yield return null; yield return null;
                    Check(look != null && Vector3.Distance(look.localPosition, lookRest) < .001f, "Destroyed gaze target fallback");
                    humanModel.LookAt(cat.transform); p.ResetDay();
                    Check(Vector3.Distance(look.localPosition, lookRest) < .001f, "Scene gaze reset");
                }
                finally { if (gazeFixture != null) UnityEngine.Object.Destroy(gazeFixture); humanModel.ResetLook(); }
                Debug.Log("HUMAN GAZE: PASS / moving target / independent ownership / destroyed target / scene reset");
                foreach (var shot in definition.Stages.Where(x => x.StagePrefab != null).ToArray())
                {
                    var fixture = Scene(shot.EventId, shot.SceneId);
                    fixture.Logs.AddRange(c.Route.Events.Single(x => x.Id == shot.EventId).Logs.Where(x => (x.SceneId ?? "") == (shot.SceneId ?? ""))
                        .Select(x => new ObservationLogEntry { Actor = x.Actor, ActionId = x.ActionId, Text = x.Text }));
                    p.PlayScene(fixture, true);
                    var instance = p.CurrentStage;
                    Check(instance != null && instance.ResolveTarget("HUMAN").transform == human.transform, "Stage actor binding");
                    Check(instance.ResolveTargetAnchor("HUMAN", "FEET") != null, "Actor anchor resolution");
                    while (p.IsPlaying) yield return null;
                    p.SetupScene(fixture);
                    Check(p.CurrentStage != instance && !instance.gameObject.activeSelf && p.CurrentLine == null, "Stage lifecycle reset");
                    Check(p.ActiveProps.Single(x => x.Id == "PEN").State == p.ActiveProps.Single(x => x.Id == "PEN").InitialState, "Prefab prop independence");
                }
                var contact = definition.Stages.First(x => x.StagePrefab != null);
                var editable = UnityEngine.Object.Instantiate(contact.StagePrefab);
                editable.SetActive(false);
                try
                {
                    var stage = editable.GetComponent<ObservationStageView>();
                    stage.ResolvePoint(contact.HumanStartPoint).position = new Vector3(1, 0, 0);
                    stage.ResolvePoint(contact.HumanStartPoint).rotation = Quaternion.Euler(0, 90, 0);
                    stage.ResolvePoint(contact.CatStartPoint).position = new Vector3(-1, 0, 0);
                    definition.Stages.Add(new SceneStageBinding { EventId = "PREFAB_EDIT", StagePrefab = editable,
                        HumanStartPoint = contact.HumanStartPoint, CatStartPoint = contact.CatStartPoint });
                    definition.LogStages.Add(new LogStageBinding { EventId = "PREFAB_EDIT", Steps = new List<PresentationStep> {
                        new PresentationStep { Actor = ObservationActor.Human, ActionId = "HUMAN_PC", DurationSeconds = .1f,
                            TargetId = "PC", TargetType = StageTargetType.Furniture, TargetAnchorId = "CENTER" },
                        new PresentationStep { Actor = ObservationActor.Cat, ActionId = "CAT_APPROACH", TargetId = "HUMAN", TargetType = StageTargetType.Actor,
                            TargetAnchorId = "FEET", DestinationPointId = "Cat_Meet", FaceTarget = true, DurationSeconds = 2 } } });
                    var edit = Scene("PREFAB_EDIT"); edit.Logs.Add(new ObservationLogEntry { Actor = ObservationActor.Cat, ActionId = "CAT_LOOK", Text = "事実" });
                    p.PlayScene(edit, false);
                    Check(Vector3.Distance(human.transform.position, new Vector3(1, 0, 0)) < .01f, "Prefab edited position");
                    Check(Vector3.Dot(human.ModelAnimation.transform.forward, Vector3.right) > .99f, "Point facing survives PC animation");
                    Check(Vector3.Distance(look.position, p.CurrentStage.ResolveTargetAnchor("PC", "CENTER").position) < .001f,
                        "Presentation step target drives human gaze");
                    while (p.IsPlaying) yield return null;
                    Check(Vector3.Distance(cat.transform.position, p.ResolvePoint("Cat_Meet").position) < .05f
                        && Vector3.Distance(cat.transform.position, human.transform.position) > .2f, "Destination independent of actor target");
                    Check(cat.SpriteAnimation.Renderer.flipX, "FaceTarget resolves actor anchor");
                }
                finally { p.Stop(); UnityEngine.Object.Destroy(editable); }
                Check(Signature(c) == before, "Stage prefab changed Simulation");
                // Re-run existing v0.2 fixtures without Prefabs to verify mixed migration fallback.
                foreach (var shot in definition.Stages) shot.StagePrefab = null;
                p.ResetDay();
                Debug.Log("EVENT SHOT RUNTIME: PASS / seven prefabs / actor targets / instance disposal / props / lines / Simulation isolation / v0.2 fallback");
                var flags = new HashSet<string>(c.Simulator.State.WorldFlags);
                Check(flags.Contains(K.Tower) && flags.Contains(K.DeskSpot) && flags.Contains(K.DeskCleared), "World fixture");
                p.SyncWorld(flags); flags.Clear(); // 受け取り元の変更が表示スナップショットへ逆流しない。
                p.SetupScene(Scene(K.DeskTrouble));
                Check(p.BackgroundId == "HOME_EVENING" && At(cat.transform, p, "Cat_DeskFloor"), "DAY4 setup");
                Check(pen.State == ScenePropState.Normal && At(pen.transform, p, "Pen_Desk"), "DAY4 pen setup");
                p.SetupScene(Scene(K.SharedSpace));
                Check(fragile.State == ScenePropState.Stored && !fragile.gameObject.activeSelf && At(fragile.transform, p, "Object_Storage"), "DAY11 stored from world");
                Check(p.Props.Single(x => x.Id == "CAT_CUSHION").gameObject.activeSelf, "DAY11 cushion from world");
                Check(pen.State == ScenePropState.Normal && At(pen.transform, p, "Pen_Desk"), "DAY11 pen reconstructed");

                definition.Stages.Add(new SceneStageBinding { EventId = "ISOLATION", SceneId = "A", CatStartPoint = "Cat_Bed" });
                definition.Stages.Add(new SceneStageBinding { EventId = "ISOLATION", SceneId = "B", CatStartPoint = "Cat_DeskFloor", CatFacing = ActorFacing.Right,
                    EventCgId = "TEST_CG", TriggerStep = 0, PropSetups = new List<ScenePropSetup> {
                        new ScenePropSetup { PropId = "PEN", PointId = "Pen_Desk" } } });
                definition.LogStages.Add(new LogStageBinding { EventId = "ISOLATION", SceneId = "A", StepIndex = 0, Steps = new List<PresentationStep> {
                    new PresentationStep { Actor = ObservationActor.Cat, ActionId = "CAT_WALK", TargetPointId = "Cat_Desk", DurationSeconds = .1f },
                    new PresentationStep { TargetPropId = "PEN", TargetPointId = "Pen_Floor", PropState = ScenePropState.Fallen, DurationSeconds = 2 } } });
                definition.LogStages.Add(new LogStageBinding { EventId = "ISOLATION", SceneId = "B", StepIndex = 0, Steps = new List<PresentationStep> {
                    new PresentationStep { Actor = ObservationActor.Cat, ActionId = "CAT_SIT", DurationSeconds = .2f } } });
                var a = Scene("ISOLATION", "A"); var b = Scene("ISOLATION", "B");
                // ログのActionと演出Actionを意図的に変え、Caption・元Actionが不変なことも確認。
                a.Logs.Add(new ObservationLogEntry { Actor = ObservationActor.Cat, ActionId = "CAT_LOOK", Text = "観察事実A" });
                b.Logs.Add(new ObservationLogEntry { Actor = ObservationActor.Cat, ActionId = "CAT_LOOK", Text = "観察事実B" });
                p.PlayScene(a, false); yield return new WaitForSecondsRealtime(.6f);
                Check(pen.State == ScenePropState.Fallen && At(pen.transform, p, "Pen_Floor"), "Prop fell in A");
                p.SetupScene(b); // Aの移動途中でも、Bが自分のSetupから開始する。
                Check(At(cat.transform, p, "Cat_DeskFloor") && cat.SpriteAnimation.Renderer.flipX, "Independent actor placement/facing");
                Check(pen.State == ScenePropState.Normal && At(pen.transform, p, "Pen_Desk"), "Prop reset across scenes");
                yield return new WaitForSecondsRealtime(.3f);
                Check(At(cat.transform, p, "Cat_DeskFloor") && At(pen.transform, p, "Pen_Desk"), "Old motion cancelled");
                int cgCount = 0; onCg = id => { Check(id == "TEST_CG", "CG id"); cgCount++; }; p.EventCgRequested += onCg;
                p.PlayScene(b, false);
                Check(cat.SpriteAnimation.CurrentClip.name == "ANIM_SIT" && p.Caption == "観察事実B", "SceneId isolation and caption separation");
                while (p.IsPlaying) yield return null;
                Check(cgCount == 1 && p.CurrentEventCgId == "TEST_CG", "CG trigger exactly once");
                p.SetupScene(Scene("UNDEFINED", "C"));
                Check(At(cat.transform, p, "Cat_Default") && At(human.transform, p, "Human_Default"), "Legacy/default stage fallback");
                Check(p.CurrentEventCgId == null && p.WorldProps.Single(x => x.Flag == K.Tower).Target.activeSelf, "CG reset and world persistence");
                Check(fragile.State == ScenePropState.Stored, "World prop reset survives unrelated scene");
                Check(a.Logs[0].ActionId == "CAT_LOOK" && b.Logs[0].ActionId == "CAT_LOOK", "Logs not mutated");

                // 実データのDAY9を通常速度で検証。人間が先に移動し、猫が机から降りてから追う。
                var follow = Scene(K.Proximity);
                follow.Logs.AddRange(c.Route.Events.Single(x => x.Id == K.Proximity).Logs.Select(x =>
                    new ObservationLogEntry { Actor = x.Actor, ActionId = x.ActionId, Text = x.Text }));
                p.PlayScene(follow, false);
                while (p.LogIndex < 3) yield return null;
                yield return new WaitForSecondsRealtime(.8f);
                Check(!At(human.transform, p, "Human_Default") && At(cat.transform, p, "Cat_Desk"), "Human moves before cat");
                while (p.LogIndex < 4) yield return null;
                Check(At(human.transform, p, "Human_OtherSide"), "Human destination reached");
                yield return new WaitForSecondsRealtime(.85f);
                Check(cat.transform.position.y < .05f, "Cat descends before following");
                while (p.IsPlaying) yield return null;
                Check(At(cat.transform, p, "Cat_OtherSide"), "Cat follows human");
                p.SetupScene(Scene(K.DeskTrouble));
                Check(At(cat.transform, p, "Cat_DeskFloor"), "Following endpoint not inherited");
                Check(Signature(c) == before, "Presentation changed Simulation state");
                // Lineのない旧Sceneと、同じ事実に複数Lineを重ねたSceneを比較する。
                var reaction = Scene("LINE_TEST");
                reaction.Logs.Add(new ObservationLogEntry { Actor = ObservationActor.Human, ActionId = "HUMAN_LOOK", Text = "事実のみ" });
                definition.LogStages.Add(new LogStageBinding { EventId = "LINE_TEST", StepIndex = 0, Steps = new List<PresentationStep> {
                    new PresentationStep { Line = new PresentationLine { Text = "反応1", DurationSeconds = 5 } },
                    new PresentationStep { Line = new PresentationLine { Speaker = PresentationSpeaker.Cat, LineType = PresentationLineType.Thought, Text = "反応2" } } } });
                var heard = new List<string>();
                Action<PresentationLine> listener = line => heard.Add(line.Text);
                p.LinePresented += listener;
                p.PlayScene(reaction, false);
                Check(p.CurrentLine.Text == "反応1" && p.LineTimer > 4 && p.Caption == "事実のみ", "Normal line duration/caption");
                p.SetupScene(Scene(K.Entry, "ENTRANCE"));
                Check(p.CurrentLine == null && p.LineTimer == 0, "Scene line reset");
                p.PlayScene(reaction, false); p.ResetDay();
                Check(p.CurrentLine == null && p.LineTimer == 0, "Day line reset");
                heard.Clear(); p.PlayScene(reaction, true);
                while (p.IsPlaying) yield return null;
                Check(heard.SequenceEqual(new[] { "反応1", "反応2" }) && p.CurrentLine == null, "Multiple lines per log / end clear");
                p.LinePresented -= listener;
                definition.LogStages.RemoveAll(x => x.EventId == "LINE_TEST");
                p.PlayScene(reaction, true);
                while (p.IsPlaying) yield return null;
                Check(p.CurrentLine == null && p.Caption == "事実のみ" && Signature(c) == before, "Missing line / Simulation isolation");
                var hachi = SatoHachiObservationFactory.CreateRoute().Events.First(x => x.Logs.Count > 0);
                var legacy = Scene(hachi.Id); legacy.Logs.AddRange(hachi.Logs.Select(x =>
                    new ObservationLogEntry { Actor = x.Actor, ActionId = x.ActionId, Text = x.Text }));
                p.PlayScene(legacy, true);
                while (p.IsPlaying) yield return null;
                Check(p.CurrentLine == null && Signature(c) == before, "Hachi no-line scene compatibility");
                Debug.Log("HUMAN LINE ISOLATION: PASS / scene / day / duration / multiple lines / no-line Hachi / Simulation state");
                Debug.Log("PRESENTATION V0.2: PASS / Scene independence / prop reset / world snapshot / isolation / SceneId / caption / DAY4 DAY11 setup / DAY9 follow / CG hook / legacy fallback.");
            }
            finally
            {
                if (onCg != null) p.EventCgRequested -= onCg;
                p.Stop(); p.Actions.Definition = original; UnityEngine.Object.Destroy(definition);
            }
        }
        private static ObservationScene Scene(string eventId, string sceneId = "") => new ObservationScene { EventId = eventId, SceneId = sceneId, Logs = new List<ObservationLogEntry>() };
        private static bool At(Transform value, ObservationScenePresenter p, string point) => Vector3.Distance(value.position, p.Markers.Find(point).position) < .05f;
        private static string Signature(SatoHachiPlayableController c) => c.Simulator.State.Relationship.ToString() + "|" +
            string.Join(",", c.Simulator.State.WorldFlags.OrderBy(x => x)) + "|" + string.Join(",", c.Simulator.State.PlayerKnowledgeFlags.OrderBy(x => x)) + "|" +
            string.Join(",", c.Simulator.State.HistoryFlags.OrderBy(x => x)) + "|" + string.Join(",", c.Simulator.State.MemoryFlags.OrderBy(x => x));
        private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    }
}
#endif
