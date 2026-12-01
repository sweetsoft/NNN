#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NNN.Editor
{
    /// <summary>Stage未定義によるHOMEへの暗黙フォールバックを、明示的なPrefab参照へ移す。</summary>
    public static class KotaHomeShotMigration
    {
        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.delayCall += () =>
        {
            const string request = "Temp/MigrateHomeShots.request";
            if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(request);
            try { Apply(); File.WriteAllText("Temp/MigrateHomeShots.result", "PASS"); }
            catch (Exception e) { File.WriteAllText("Temp/MigrateHomeShots.result", e.ToString()); Debug.LogException(e); }
        };

        [MenuItem("NNN/Playable/Migrate Remaining Kota HOME Shots")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            var d = AssetDatabase.LoadAssetAtPath<ObservationPresentationDefinition>("Assets/Playable/Kota/SatoKotaPresentation.asset");
            Undo.RecordObject(d, "Migrate HOME Shots");
            int count = Configure(d);
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssetIfDirty(d);
            StageCommentSetup.Apply();
            var c = UnityEngine.Object.FindFirstObjectByType<SatoHachiPlayableController>();
            if (c == null || c.Definition != d) throw new InvalidOperationException("Open Kota scene for reference verification.");
            EventShotVerification.Validate(c);
            foreach (var e in SatoKotaObservationFactory.CreateRoute().Events)
                foreach (var scene in e.Logs.GroupBy(x => x.SceneId ?? ""))
                    if (!d.Stages.Any(x => x.EventId == e.Id && (x.SceneId ?? "") == scene.Key && x.StagePrefab != null))
                        throw new InvalidOperationException("Missing prefab: " + e.Id + "/" + scene.Key);
            if (Configure(d) != 0) throw new InvalidOperationException("Migration must be idempotent.");
            Debug.Log("KOTA HOME SHOTS: PASS / added " + count + " / all route shots have prefabs / reference validation / idempotence");
        }

        public static int Configure(ObservationPresentationDefinition d)
        {
            int count = 0;
            foreach (var e in SatoKotaObservationFactory.CreateRoute().Events)
            foreach (var scene in e.Logs.GroupBy(x => x.SceneId ?? ""))
            {
                var binding = d.Stages.SingleOrDefault(x => x.EventId == e.Id && (x.SceneId ?? "") == scene.Key);
                if (binding?.StagePrefab != null) continue;
                // 既存の明示的な演出設定は勝手に別背景へ置き換えない。
                if (binding != null && binding.BackgroundId != "HOME") continue;
                float hour = scene.Min(x => x.Time);
                string suffix = hour < 11 ? "Morning" : hour < 16 ? "Day" : hour < 19 ? "Evening" : "Night";
                string path = EventShotPrefabMigration.Folder + "/PF_SHARED_Sato_Kota_HomeLiving" + suffix + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) throw new InvalidOperationException("Missing HOME prefab: " + path);
                if (binding == null)
                {
                    binding = new SceneStageBinding { EventId = e.Id, SceneId = scene.Key };
                    d.Stages.Add(binding);
                }
                binding.StagePrefab = prefab;
                count++;
            }
            return count;
        }
    }
}
#endif
