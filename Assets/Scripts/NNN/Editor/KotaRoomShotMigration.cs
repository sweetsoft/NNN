#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using K = NNN.SatoKotaObservationFactory;

namespace NNN.Editor
{
    /// <summary>部屋をまたぐイベントだけを二つのShotへ移行。既存の台詞・視線・Prop演出を維持する。</summary>
    public static class KotaRoomShotMigration
    {
        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.delayCall += () =>
        {
            Apply();
            const string request = "Temp/VerifyRoomShots.request";
            if (!System.IO.File.Exists(request)) return;
            System.IO.File.Delete(request);
            try
            {
                Verify();
                SatoKotaVerification.Verify();
                SatoHachiVerification.Verify();
                System.IO.File.WriteAllText("Temp/VerifyRoomShots.result", "PASS: room shots, Kota 32 seeds + 42 (Guided/SKIP/Alternative), Hachi 32 seeds");
            }
            catch (Exception e) { System.IO.File.WriteAllText("Temp/VerifyRoomShots.result", e.ToString()); Debug.LogException(e); }
        };

        [MenuItem("NNN/Playable/Verify Living and Desk Shots")]
        public static void Verify()
        {
            var d = AssetDatabase.LoadAssetAtPath<ObservationPresentationDefinition>("Assets/Playable/Kota/SatoKotaPresentation.asset");
            var route = K.CreateRoute();
            var c = UnityEngine.Object.FindFirstObjectByType<SatoHachiPlayableController>();
            if (c == null || c.Definition != d) throw new InvalidOperationException("Open the Kota scene before verification.");
            EventShotVerification.Validate(c);
            foreach (var id in new[] { K.PlayResponse, K.VerticalInterest, K.VerticalResponse })
            {
                var logs = route.Events.Single(x => x.Id == id).Logs;
                if (!logs.Select(x => x.SceneId).Distinct().SequenceEqual(new[] { "LIVING", "DESK" }))
                    throw new InvalidOperationException("Invalid shot order: " + id);
                var shots = d.Stages.Where(x => x.EventId == id).ToArray();
                if (shots.Length != 2 || shots[0].StagePrefab == shots[1].StagePrefab)
                    throw new InvalidOperationException("Expected two independent room prefabs: " + id);
                foreach (var step in d.LogStages.Where(x => x.EventId == id))
                    if (step.StepIndex < 0 || step.StepIndex >= logs.Count(x => x.SceneId == step.SceneId))
                        throw new InvalidOperationException("Invalid local step index: " + id);
            }
            string before = JsonUtility.ToJson(d);
            if (Configure(d) || JsonUtility.ToJson(d) != before) throw new InvalidOperationException("Migration is not idempotent");
            Debug.Log("KOTA ROOM SHOTS: PASS / 3 events / 6 shots / prefab references / local steps / idempotence");
        }

        [MenuItem("NNN/Playable/Split Living and Desk Shots")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var d = AssetDatabase.LoadAssetAtPath<ObservationPresentationDefinition>("Assets/Playable/Kota/SatoKotaPresentation.asset");
            if (d == null) return;
            if (!Configure(d)) return;
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssetIfDirty(d);
            StageCommentSetup.Apply();
            Debug.Log("KOTA ROOM SHOTS: migrated 3 events to LIVING / DESK");
        }

        public static bool Configure(ObservationPresentationDefinition d)
        {
            bool changed = Split(d, K.PlayResponse, 4, true);
            changed |= Split(d, K.VerticalInterest, 2, false);
            changed |= Split(d, K.VerticalResponse, 2, false);
            return changed;
        }

        private static bool Split(ObservationPresentationDefinition d, string eventId, int boundary, bool night)
        {
            var old = d.Stages.SingleOrDefault(x => x.EventId == eventId && string.IsNullOrEmpty(x.SceneId));
            if (old == null) return false; // 再実行でユーザー編集や添字を再変更しない。
            string suffix = night ? "Night" : "Evening";
            var livingPrefab = Load("PF_SHARED_Sato_Kota_HomeLiving" + suffix);
            var deskPrefab = Load("PF_SHARED_Sato_Kota_Desk" + suffix);
            var living = JsonUtility.FromJson<SceneStageBinding>(JsonUtility.ToJson(old));
            var desk = JsonUtility.FromJson<SceneStageBinding>(JsonUtility.ToJson(old));
            living.SceneId = "LIVING"; living.StagePrefab = livingPrefab;
            desk.SceneId = "DESK"; desk.StagePrefab = deskPrefab;
            living.Comment = desk.Comment = null; // 各Shotのログから説明・時刻を再生成する。
            living.BackgroundId = desk.BackgroundId = night ? "HOME_NIGHT" : "HOME_EVENING";
            living.HumanStartPoint = "Human_Default"; living.CatStartPoint = "Cat_Default";
            desk.HumanStartPoint = "Human_PCDesk"; desk.CatStartPoint = "Cat_Default";
            living.CatDestination = desk.CatDestination = null;
            // CGの発火先もイベント通算添字からShot内の添字へ移す。
            if (old.TriggerStep >= boundary) { living.EventCgId = null; living.TriggerStep = -1; desk.TriggerStep -= boundary; }
            else { desk.EventCgId = null; desk.TriggerStep = -1; }
            int index = d.Stages.IndexOf(old);
            d.Stages.RemoveAt(index); d.Stages.Insert(index, desk); d.Stages.Insert(index, living);
            foreach (var step in d.LogStages.Where(x => x.EventId == eventId && string.IsNullOrEmpty(x.SceneId)))
            {
                bool atDesk = step.StepIndex >= boundary;
                step.SceneId = atDesk ? "DESK" : "LIVING";
                if (atDesk) step.StepIndex -= boundary;
            }
            // リビングで玩具を追う移動に机用Markerを使わない。
            if (eventId == K.PlayResponse)
            {
                var run = d.FindStep(eventId, "LIVING", 2);
                if (run != null)
                {
                    if (run.CatDestination == "Cat_DeskFloor") run.CatDestination = "Cat_OtherSide";
                    foreach (var step in run.Steps)
                    {
                        if (step.TargetPointId == "Cat_DeskFloor") step.TargetPointId = "Cat_OtherSide";
                        if (step.DestinationPointId == "Cat_DeskFloor") step.DestinationPointId = "Cat_OtherSide";
                    }
                }
            }
            return true;
        }

        private static GameObject Load(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EventShotPrefabMigration.Folder + "/" + name + ".prefab");
            if (prefab == null) throw new InvalidOperationException("Missing room StagePrefab: " + name);
            return prefab;
        }
    }
}
#endif
