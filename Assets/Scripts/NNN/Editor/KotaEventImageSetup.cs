#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NNN.Editor
{
    public static class KotaEventImageSetup
    {
        [InitializeOnLoadMethod]
        private static void Pending() => EditorApplication.delayCall += () =>
        {
            const string request = "Temp/AssignKotaEventImages.request";
            if (!File.Exists(request)) return;
            File.Delete(request);
            try { Apply(); File.WriteAllText("Temp/AssignKotaEventImages.result", "PASS: six image references and scene-local trigger indices verified."); }
            catch (Exception e) { File.WriteAllText("Temp/AssignKotaEventImages.result", e.ToString()); Debug.LogException(e); }
        };

        [MenuItem("NNN/Playable/Assign Kota Event Images")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before assigning images.");
            string path = SatoKotaPlayableSceneBuilder.KotaScenePath;
            var scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isDirty) throw new InvalidOperationException("Save the modified Kota scene first.");
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var ui = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<SatoHachiPlayableUI>(true)).Single();
                var definition = ui.Controller.Definition;
                var route = SatoKotaObservationFactory.CreateRoute();
                int[] days = { 1, 3, 4, 5, 9, 11 };
                string[] events = { SatoKotaObservationFactory.Contact, SatoKotaObservationFactory.Living,
                    SatoKotaObservationFactory.DeskTrouble, SatoKotaObservationFactory.Night,
                    SatoKotaObservationFactory.Proximity, SatoKotaObservationFactory.SharedSpace };
                string[] scenes = { "STREET", "NIGHT", "", "", "", "" };
                string[] actions = { "CAT_RUB", "CAT_SLEEP", "CAT_PAW", "CAT_RUN", "CAT_APPROACH", "CAT_PAW" };
                var images = (ui.EventCgImages ?? new SatoHachiPlayableUI.EventCgImage[0]).ToList();
                // Resolve everything before mutation so incomplete assets cannot leave a partial mapping.
                var stages = events.Select((e, i) => definition.Stages.Single(s => s.EventId == e && (s.SceneId ?? "") == scenes[i])).ToArray();
                var textures = days.Select(day => AssetDatabase.LoadAssetAtPath<Texture2D>(Directory.GetFiles("Assets/NNN/Texture/EventImage", "DAY" + day + "「*.png").Single())).ToArray();
                var indices = events.Select((e, i) => route.Events.Single(x => x.Id == e).Logs.Where(x => (x.SceneId ?? "") == scenes[i]).ToList().FindLastIndex(x => x.ActionId == actions[i])).ToArray();
                if (textures.Any(x => x == null) || indices.Any(x => x < 0)) throw new InvalidOperationException("Missing image or trigger action.");
                Undo.RecordObjects(new UnityEngine.Object[] { definition, ui }, "Assign Kota event images");
                for (int i = 0; i < days.Length; i++)
                {
                    string id = string.IsNullOrEmpty(stages[i].EventCgId) ? events[i] : stages[i].EventCgId;
                    stages[i].EventCgId = id; stages[i].TriggerStep = indices[i];
                    images.RemoveAll(x => x != null && x.Id == id);
                    images.Add(new SatoHachiPlayableUI.EventCgImage { Id = id, Image = textures[i] });
                    Debug.Log("EVENT IMAGE DAY" + days[i] + ": " + events[i] + "/" + scenes[i] + " Step " + indices[i] + " -> " + textures[i].name);
                }
                ui.EventCgImages = images.ToArray();
                EditorUtility.SetDirty(definition); EditorUtility.SetDirty(ui);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
#endif
