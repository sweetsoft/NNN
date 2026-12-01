#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using K = NNN.SatoKotaObservationFactory;
namespace NNN.Editor
{
    /// <summary>保存済み配置を初回だけPrefabへ複製。再実行しても編集済みPrefabは上書きしない。</summary>
    public static class EventShotPrefabMigration
    {
        public const string Folder = "Assets/Playable/Kota/Shots";
        [MenuItem("NNN/Playable/Migrate Event Shot Prefabs v0.3")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first");
            var scene = EditorSceneManager.OpenScene(SatoKotaPlayableSceneBuilder.KotaScenePath);
            var c = UnityEngine.Object.FindFirstObjectByType<SatoHachiPlayableController>();
            Configure(c);
            EditorUtility.SetDirty(c.Definition); EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        public static void Configure(SatoHachiPlayableController c)
        {
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            c.Presentation.StageCamera = UnityEngine.Object.FindFirstObjectByType<SatoHachiPlayableUI>().WorldCamera;
            ActorTarget(c.Presentation.Actions.Human, "HUMAN", new[] { "HEAD", "HAND", "LEG", "FEET" });
            ActorTarget(c.Presentation.Actions.Cat, "CAT", new[] { "HEAD", "BODY", "PAW" });
            Shot(c, K.Contact, "STREET", "PF_D01_Sato_Kota_FirstContact_Street");
            Shot(c, K.Entry, "REUNION", "PF_D02_D03_Sato_Kota_Reunion");
            Shot(c, K.Entry, "ENTRANCE", "PF_D11_Sato_Kota_Entrance");
            Shot(c, K.Entry, "EXPLORE", "PF_D12_Sato_Kota_HomeExplore");
            Shot(c, K.Living, "PREPARE", "PF_D13_Sato_Kota_HomePrepare");
            Shot(c, K.Living, "USE", "PF_D14_Sato_Kota_HomeUse");
            Shot(c, K.Living, "NIGHT", "PF_D15_Sato_Kota_HomeSleep");
            Shot(c, K.DeskTrouble, "", "PF_L01_L02_L03_Sato_Kota_DeskTrouble");
            Shot(c, K.Proximity, "", "PF_M06_Sato_Kota_FollowHuman");
            Shot(c, K.SharedSpace, "", "PF_SHARED_Sato_Kota_SharedDesk");
            ConfigureSteps(c.Definition);
            EventShotVerification.Validate(c);
        }
        public static void RunBatch() { Apply(); SatoKotaPlayableVerification.RunBatch(); }
        [InitializeOnLoadMethod]
        private static void PendingIntroMigration() => EditorApplication.delayCall += () =>
        {
            const string request = "Temp/MigrateIntroShots.request";
            if (!File.Exists(request)) return;
            File.Delete(request);
            try { ApplyIntroShots(); File.WriteAllText("Temp/MigrateIntroShots.result", "PASS"); }
            catch (Exception e) { File.WriteAllText("Temp/MigrateIntroShots.result", e.ToString()); Debug.LogException(e); }
        };
        [MenuItem("NNN/Playable/Migrate Remaining Intro Shots")]
        public static void ApplyIntroShots()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(SatoKotaPlayableSceneBuilder.KotaScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(SatoKotaPlayableSceneBuilder.KotaScenePath, OpenSceneMode.Additive);
            try
            {
                var c = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<SatoHachiPlayableController>(true)).Single();
                Undo.RecordObject(c.Definition, "Migrate Intro Shots");
                // 既存Step・CG・編集済みPrefabは変更しない。未移行のDAY3だけを追加する。
                Shot(c, K.Living, "PREPARE", "PF_D13_Sato_Kota_HomePrepare");
                Shot(c, K.Living, "USE", "PF_D14_Sato_Kota_HomeUse");
                Shot(c, K.Living, "NIGHT", "PF_D15_Sato_Kota_HomeSleep");
                var remaining = c.Definition.Stages.Where(x => x.StagePrefab == null &&
                    c.Presentation.Backgrounds.Any(b => b.Id == x.BackgroundId && b.Root != null &&
                        b.Root.transform.parent != null && b.Root.transform.parent.name == "Intro Stages")).ToArray();
                if (remaining.Length != 0) throw new InvalidOperationException("Unmigrated Intro Shots: " + string.Join(",", remaining.Select(x => x.EventId + "/" + x.SceneId)));
                EventShotVerification.Validate(c);
                EditorUtility.SetDirty(c.Definition); AssetDatabase.SaveAssets();
                Debug.Log("INTRO SHOTS: PASS / PREPARE, USE, NIGHT / no legacy Intro Stages references in shot bindings");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        private static void ActorTarget(CharacterActorView actor, string id, string[] anchors)
        {
            var target = actor.GetComponent<ObservationStageTarget>() ?? actor.gameObject.AddComponent<ObservationStageTarget>();
            target.Id = id; target.TargetType = StageTargetType.Actor;
            for (int i = 0; i < anchors.Length; i++)
            {
                if (target.ResolveAnchor(anchors[i]) != null) continue;
                var t = new GameObject(anchors[i]).transform; t.SetParent(actor.transform, false);
                // Editable placeholders. No rig-specific bones are required.
                t.localPosition = Vector3.up * (id == "HUMAN" ? new[] { 1.65f, 1f, .45f, 0f }[i] : new[] { .45f, .25f, .05f }[i]);
                t.gameObject.AddComponent<ObservationTargetAnchor>().Id = anchors[i];
            }
        }
        private static Transform Child(Transform parent, string name)
        { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }
        private static void Shot(SatoHachiPlayableController c, string e, string scene, string name)
        {
            var p = c.Presentation; var binding = c.Definition.Stages.Single(x => x.EventId == e && (x.SceneId ?? "") == scene);
            string path = Folder + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) { binding.StagePrefab = existing; return; }
            var root = new GameObject(name); var stage = root.AddComponent<ObservationStageView>(); stage.StageId = name;
            try
            {
                var points = Child(root.transform, "Points");
                foreach (Transform marker in p.Markers)
                {
                    var t = Child(points, marker.name); t.SetPositionAndRotation(marker.position, marker.rotation);
                    if (marker.name.StartsWith("Human") && (e == K.Contact || e == K.Entry || e == K.Living) && marker.rotation == Quaternion.identity)
                        t.rotation = Quaternion.Euler(c.Presentation.Actions.Human.ModelAnimation.DefaultEuler);
                    var point = t.gameObject.AddComponent<ObservationStagePoint>(); point.Id = marker.name;
                    point.Type = marker.name.StartsWith("Human") || marker.name.StartsWith("Cat") ? StagePointType.Actor : StagePointType.PropAnchor;
                }
                var visual = Child(root.transform, "Visual");
                var source = p.Backgrounds.Find(x => x.Id == binding.BackgroundId)?.Root ?? p.Home;
                var background = UnityEngine.Object.Instantiate(source, visual); background.name = "Background"; background.SetActive(true);
                // Props are copied separately to make their IDs and rest anchors unambiguous.
                foreach (var prop in background.GetComponentsInChildren<ObservationPropView>(true)) UnityEngine.Object.DestroyImmediate(prop.gameObject);
                var props = Child(root.transform, "Props");
                foreach (var sourceProp in p.Props)
                {
                    var prop = UnityEngine.Object.Instantiate(sourceProp, props); prop.name = sourceProp.name;
                    prop.transform.SetPositionAndRotation(sourceProp.transform.position, sourceProp.transform.rotation);
                    if (source != p.Home && !p.PreparationProps.Any(x => x.Prop == sourceProp)) prop.InitialState = ScenePropState.Hidden;
                    prop.RestMarker = sourceProp.RestMarker == null ? null : stage.ResolvePoint(sourceProp.RestMarker.name);
                    var prep = p.PreparationProps.Find(x => x.Prop == sourceProp);
                    if (prep != null) stage.Preparation.Add(new ObservationScenePresenter.PreparationPropBinding { Prop = prop, Required = prep.Required });
                    foreach (var world in p.WorldProps.Where(x => x.Target == sourceProp.gameObject))
                        stage.WorldVisibility.Add(new WorldVisibilityBinding { Flag = world.Flag, HideWhenSet = world.HideWhenSet, Target = prop.gameObject });
                    prop.gameObject.SetActive(false);
                }
                // World-gated non-Prop equipment is linked to the visual clone by relative hierarchy path.
                foreach (var world in p.WorldProps.Where(x => x.Target != null && x.Target.GetComponent<ObservationPropView>() == null))
                {
                    var relative = AnimationUtility.CalculateTransformPath(world.Target.transform, source.transform);
                    var clone = background.transform.Find(relative);
                    if (clone != null) stage.WorldVisibility.Add(new WorldVisibilityBinding { Flag = world.Flag, HideWhenSet = world.HideWhenSet, Target = clone.gameObject });
                }
                var targets = Child(root.transform, "Targets");
                foreach (string id in new[] { "DESK", "PC", "DOOR", "HOME_INTERIOR", "FURNITURE", "SHELF", "ROOM_INTERIOR" })
                {
                    var t = Child(targets, id); t.position = stage.ResolvePoint(id == "DOOR" ? "Human_Threshold" : id == "DESK" || id == "PC" ? "Cat_Desk" : "Cat_UnderFurniture").position;
                    var target = t.gameObject.AddComponent<ObservationStageTarget>(); target.Id = id; target.TargetType = StageTargetType.Furniture;
                    foreach (string anchor in new[] { "TOP", "EDGE", "CENTER" }) Child(t, anchor).gameObject.AddComponent<ObservationTargetAnchor>().Id = anchor;
                }
                foreach (var prop in stage.StageProps)
                {
                    var target = prop.gameObject.AddComponent<ObservationStageTarget>(); target.Id = prop.Id; target.TargetType = StageTargetType.Prop;
                    Child(prop.transform, "CENTER").gameObject.AddComponent<ObservationTargetAnchor>().Id = "CENTER";
                }
                stage.CameraPoint = Child(root.transform, "CameraPoint");
                stage.CameraPoint.SetPositionAndRotation(p.StageCamera.transform.position, p.StageCamera.transform.rotation);
                stage.CameraSize = p.StageCamera.orthographicSize;
                binding.StagePrefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        private static void ConfigureSteps(ObservationPresentationDefinition d)
        {
            var route = K.CreateRoute();
            foreach (var shot in d.Stages.Where(x => x.StagePrefab != null))
            {
                var logs = route.Events.Single(x => x.Id == shot.EventId).Logs.Where(x => (x.SceneId ?? "") == (shot.SceneId ?? "")).ToList();
                for (int i = 0; i < logs.Count; i++)
                {
                    var b = d.FindStep(shot.EventId, shot.SceneId, i);
                    if (b == null) { b = new LogStageBinding { EventId = shot.EventId, SceneId = shot.SceneId, StepIndex = i }; d.LogStages.Add(b); }
                    if (b.Steps.Count == 0) b.Steps.Add(new PresentationStep { Actor = logs[i].Actor, ActionId = logs[i].ActionId, TargetPointId = b.CatDestination ?? shot.CatDestination, DurationSeconds = 1.5f });
                    foreach (var step in b.Steps.Where(x => !string.IsNullOrEmpty(x.ActionId) || !string.IsNullOrEmpty(x.TargetPropId)))
                    {
                        if (string.IsNullOrEmpty(step.DestinationPointId)) step.DestinationPointId = step.TargetPointId;
                        if (step.Actor == ObservationActor.Cat)
                        {
                            step.TargetType = StageTargetType.Actor; step.TargetId = "HUMAN";
                            if (step.ActionId == "CAT_SNIFF") step.TargetAnchorId = "FEET";
                            if (step.ActionId == "CAT_RUB") step.TargetAnchorId = "LEG";
                            step.FaceTarget = step.ActionId == "CAT_LOOK" || step.ActionId == "CAT_APPROACH" || step.ActionId == "CAT_FOLLOW";
                        }
                        if (step.ActionId == "HUMAN_CROUCH") { step.TargetId = "CAT"; step.TargetType = StageTargetType.Actor; step.FaceTarget = true; }
                        if (step.ActionId == "HUMAN_DOOR") Target(step, "DOOR", StageTargetType.Furniture);
                        if (step.ActionId == "CAT_ENTER_HOME") Target(step, "HOME_INTERIOR", StageTargetType.Furniture);
                        if (shot.SceneId == "EXPLORE" && step.Actor == ObservationActor.Cat) Target(step, step.ActionId == "CAT_SNIFF" ? "SHELF" : "ROOM_INTERIOR", StageTargetType.Furniture);
                        if (step.ActionId == "CAT_JUMP") { Target(step, "DESK", StageTargetType.Furniture); step.TargetAnchorId = "TOP"; }
                        if (step.ActionId == "CAT_PAW" || step.ActionId == "HUMAN_REACT_SMALL") Target(step, "PEN", StageTargetType.Prop);
                        if (step.ActionId == "HUMAN_PC") Target(step, "PC", StageTargetType.Furniture);
                    }
                }
            }
        }
        private static void Target(PresentationStep step, string id, StageTargetType type)
        { step.TargetId = id; step.TargetType = type; step.TargetAnchorId = null; }
    }
}
#endif
