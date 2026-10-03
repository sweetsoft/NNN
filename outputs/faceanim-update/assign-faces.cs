var assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/NNN/Texture/Human/face/all_face_transparent.png");
var sprites = new System.Collections.Generic.Dictionary<string, UnityEngine.Sprite>();
foreach (var asset in assets) if (asset is UnityEngine.Sprite) sprites.Add(asset.name, (UnityEngine.Sprite)asset);
if (sprites.Count != 70) throw new System.Exception("Expected 70 sprites; found " + sprites.Count);
string path = "Assets/NNN/FaceAnim.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
try
{
    var serialized = new UnityEditor.SerializedObject(root.GetComponent<FaceAnim>());
    var characters = serialized.FindProperty("characters");
    characters.arraySize = 5;
    string[] names = { "黒髪男性", "茶髪女性", "眼鏡男性", "黒髪女性", "茶髪男性" };
    for (int person = 0; person < 5; person++)
    {
        var character = characters.GetArrayElementAtIndex(person);
        character.FindPropertyRelative("Name").stringValue = names[person];
        for (int state = 0; state < 2; state++)
        {
            var list = character.FindPropertyRelative(state == 0 ? "Normal" : "LookDown");
            list.arraySize = 7;
            for (int col = 0; col < 7; col++)
                list.GetArrayElementAtIndex(col).objectReferenceValue = sprites["Face_" + (person + 1).ToString("00") + (state == 0 ? "_Normal_" : "_Down_") + (col * 30).ToString("000")];
        }
    }
    serialized.FindProperty("characterIndex").intValue = 1;
    serialized.FindProperty("lookDownThreshold").floatValue = 20f;
    serialized.FindProperty("lookDownHysteresis").floatValue = 3f;
    var legacy = serialized.FindProperty("SpriteList");
    legacy.arraySize = 7;
    for (int col = 0; col < 7; col++) legacy.GetArrayElementAtIndex(col).objectReferenceValue = sprites["Face_02_Normal_" + (col * 30).ToString("000")];
    serialized.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
}
finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
return "Assigned 5 people x 2 states x 7 directions. Default: brown-haired woman.";
