#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static NNN.Editor.SatoHachiPlayableSceneBuilder;

namespace NNN.Editor
{
    /// <summary>既存の室内背景・Actor・UIを保持し、導入用Stageだけを追加する。</summary>
    public static class SatoKotaIntroSceneSetup
    {
        [MenuItem("NNN/Playable/Apply Kota Introduction")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(SatoKotaPlayableSceneBuilder.KotaScenePath);
            var c = UnityEngine.Object.FindFirstObjectByType<SatoHachiPlayableController>();
            SatoKotaIntroPresentation.Configure(c.Definition);
            PlayableUGUILayout.EnsureHumanLine(UnityEngine.Object.FindFirstObjectByType<SatoHachiPlayableUI>());
            ConfigureScene(c);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(EventShotPrefabMigration.Folder + "/PF_D01_Sato_Kota_FirstContact_Street.prefab") != null) EventShotPrefabMigration.Configure(c);
            EditorUtility.SetDirty(c.Definition);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        public static void ConfigureScene(SatoHachiPlayableController c)
        {
            var p = c.Presentation;
            var root = GameObject.Find("Intro Stages") ?? new GameObject("Intro Stages");
            var wall = Material("IntroWall", new Color(.82f, .76f, .66f));
            var night = Material("IntroNight", new Color(.35f, .4f, .52f));
            var road = Material("IntroRoad", new Color(.43f, .42f, .44f));
            var wood = Material("IntroWood", new Color(.55f, .37f, .24f));
            var cream = Material("IntroCream", new Color(.94f, .9f, .76f));
            var blue = Material("IntroBlue", new Color(.35f, .65f, .76f));
            var outside = root.transform.Find("Residential")?.gameObject;
            if (outside == null)
            {
                outside = new GameObject("Residential"); outside.transform.SetParent(root.transform);
                Box(outside.transform, "近所の家", new Vector3(0, 2, 2), new Vector3(12, 5, .2f), wall);
                Box(outside.transform, "帰宅経路", new Vector3(0, -.15f, 0), new Vector3(12, .3f, 5), road);
                Box(outside.transform, "佐藤宅の玄関", new Vector3(2.2f, 1.2f, 1.8f), new Vector3(1.2f, 2.4f, .1f), wood);
                Box(outside.transform, "住宅の窓", new Vector3(-2, 2, 1.8f), new Vector3(1.5f, 1, .1f), blue);
            }
            var interior = root.transform.Find("First Interior")?.gameObject;
            if (interior == null)
            {
                interior = new GameObject("First Interior"); interior.transform.SetParent(root.transform);
                Box(interior.transform, "Wall", new Vector3(0, 2, 2), new Vector3(12, 5, .2f), wall);
                Box(interior.transform, "Floor", new Vector3(0, -.15f, 0), new Vector3(12, .3f, 5), wood);
                Box(interior.transform, "Door", new Vector3(-2.2f, 1.2f, 1.8f), new Vector3(1.2f, 2.4f, .1f), blue);
                Box(interior.transform, "Shelf", new Vector3(1.5f, .85f, 1.3f), new Vector3(2, .13f, .8f), cream);
            }
            var nighttime = root.transform.Find("Night Interior")?.gameObject;
            if (nighttime == null)
            {
                nighttime = UnityEngine.Object.Instantiate(interior, root.transform); nighttime.name = "Night Interior";
                nighttime.transform.Find("Wall").GetComponent<Renderer>().sharedMaterial = night;
            }
            Background(p, "RESIDENTIAL_EVENING", outside, "自宅近くの住宅街 / 夕方");
            Background(p, "HOME_ENTRANCE_EVENING", interior, "佐藤宅の玄関 / 夕方");
            Background(p, "INTRO_HOME_EVENING", interior, "佐藤宅の室内 / 夕方");
            Background(p, "INTRO_HOME_NIGHT", nighttime, "佐藤宅の室内 / 夜");
            outside.SetActive(false); interior.SetActive(false); nighttime.SetActive(false);
            // ユーザーが追加した室内背景CanvasもHOMEの表示切替に従わせる。内容・座標は保持。
            var backdrop = GameObject.Find("Canvas-UI");
            if (backdrop != null && backdrop != c.GetComponentInChildren<Canvas>()?.gameObject && backdrop.transform.parent == null)
                backdrop.transform.SetParent(p.Home.transform, true);
            Point(p, "Human_Return", -1.3f, 0); Point(p, "Human_Meet", 0, 0); Point(p, "Cat_Street", 1.7f, 0);
            Point(p, "Cat_Meet", .65f, 0); Point(p, "Human_Gate", 2.2f, 0); Point(p, "Cat_Gate", 1.4f, 0);
            Point(p, "Human_Threshold", -1.6f, 0); Point(p, "Cat_Threshold", -2.3f, 0);
            Point(p, "Human_Inside", .4f, 0); Point(p, "Cat_Inside", -.5f, 0);
            Point(p, "Cat_UnderFurniture", 1.4f, 0, 1); Point(p, "Cat_ExploreBack", 2, 0, 1);
            Point(p, "Human_Supplies", -.5f, 0); Point(p, "Human_PassBed", 2.3f, 0);
            Point(p, "Cat_Food", -.8f, 0); Point(p, "Cat_Water", 0, 0); Point(p, "Cat_IntroBed", 1.4f, .16f);
            var supplies = root.transform.Find("Cat Supplies") ?? new GameObject("Cat Supplies").transform;
            supplies.SetParent(root.transform, true);
            Supply(p, supplies, "FOOD_BOWL", new Vector3(-.8f, .07f, -.4f), new Vector3(.5f, .14f, .45f), cream, HomePreparation.FoodAndWaterReady);
            Supply(p, supplies, "WATER_BOWL", new Vector3(0, .07f, -.4f), new Vector3(.5f, .14f, .45f), blue, HomePreparation.FoodAndWaterReady);
            Supply(p, supplies, "CAT_TOILET", new Vector3(2.6f, .13f, 1), new Vector3(.85f, .26f, .7f), cream, HomePreparation.ToiletReady);
            Supply(p, supplies, "CAT_BED", new Vector3(1.4f, .08f, -.2f), new Vector3(1.05f, .16f, .75f), blue, HomePreparation.RestingPlaceReady);
        }
        private static void Background(ObservationScenePresenter p, string id, GameObject root, string label)
        {
            var b = p.Backgrounds.Find(x => x.Id == id);
            if (b == null) { b = new BackgroundVariantBinding { Id = id }; p.Backgrounds.Add(b); }
            b.Root = root; b.DisplayName = label;
        }
        private static void Point(ObservationScenePresenter p, string name, float x, float y, float z = 0)
        {
            if (p.Markers.Find(name) != null) return;
            var t = new GameObject(name).transform; t.SetParent(p.Markers, false); t.position = new Vector3(x, y, z);
        }
        private static void Supply(ObservationScenePresenter p, Transform root, string id, Vector3 pos, Vector3 size, Material mat, HomePreparation required)
        {
            var prop = p.Props.Find(x => x.Id == id);
            if (prop == null)
            {
                var t = Box(root, id, pos, size, mat); prop = t.gameObject.AddComponent<ObservationPropView>(); prop.Id = id;
                Point(p, id + "_Point", pos.x, pos.y, pos.z); prop.RestMarker = p.Markers.Find(id + "_Point"); p.Props.Add(prop);
            }
            if (!p.PreparationProps.Exists(x => x.Prop == prop))
                p.PreparationProps.Add(new ObservationScenePresenter.PreparationPropBinding { Prop = prop, Required = required });
            prop.gameObject.SetActive(false);
        }
        private static Transform Box(Transform p, string name, Vector3 pos, Vector3 size, Material mat) => Shape(p, name, PrimitiveType.Cube, pos, size, mat);
        private static Material Material(string name, Color color)
        {
            string path = "Assets/Playable/Kota/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Unlit/Color")); AssetDatabase.CreateAsset(m, path); }
            m.color = color; EditorUtility.SetDirty(m); return m;
        }
        public static void RunBatch() { Apply(); SatoKotaPlayableVerification.RunBatch(); }
    }
}
#endif
