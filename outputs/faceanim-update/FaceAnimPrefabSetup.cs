using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class FaceAnimPrefabSetup
{
    private const string Report = "Temp/FaceAnimSetup-result.txt";
    static FaceAnimPrefabSetup() { EditorApplication.delayCall += RunOnce; }

    private static void RunOnce()
    {
        if (File.Exists(Report) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        const string path = "Assets/NNN/FaceAnim.prefab";
        GameObject root = null;
        try
        {
            root = PrefabUtility.LoadPrefabContents(path);
            var component = root.GetComponent<FaceAnim>();
            var serialized = new SerializedObject(component);
            var sprites = serialized.FindProperty("SpriteList");
            sprites.arraySize = 7;
            for (int i = 0; i < 7; i++)
            {
                string assetPath = "Assets/NNN/Texture/Human/face/face_女性茶髪_" + (i + 1).ToString("00") + ".png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite == null) throw new Exception("Missing sprite: " + assetPath);
                sprites.GetArrayElementAtIndex(i).objectReferenceValue = sprite;
            }
            var renderer = root.GetComponent<MeshRenderer>();
            var filter = root.GetComponent<MeshFilter>();
            if (renderer != null && filter != null)
            {
                var visual = new GameObject("FaceVisual");
                visual.transform.SetParent(root.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var childRenderer = visual.AddComponent<MeshRenderer>();
                EditorUtility.CopySerialized(renderer, childRenderer);
                serialized.FindProperty("faceRenderer").objectReferenceValue = childRenderer;
                UnityEngine.Object.DestroyImmediate(renderer);
                UnityEngine.Object.DestroyImmediate(filter);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            File.WriteAllText(Report, "SUCCESS: seven sprites assigned; FaceVisual MeshRenderer configured.");
        }
        catch (Exception e) { File.WriteAllText(Report, e.ToString()); Debug.LogException(e); }
        finally { if (root != null) PrefabUtility.UnloadPrefabContents(root); }
    }
}
