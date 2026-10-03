var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/NNN/FaceAnim.prefab");
UnityEngine.GameObject cameraObject = null;
UnityEngine.Mesh mesh = null;
int count = 0;
try
{
    var face = root.GetComponent<FaceAnim>();
    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    var type = typeof(FaceAnim);
    cameraObject = new UnityEngine.GameObject("Face verification camera");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, root.scene);
    var camera = cameraObject.AddComponent<UnityEngine.Camera>();
    camera.enabled = false;
    camera.orthographic = true;
    camera.transform.rotation = UnityEngine.Quaternion.Euler(0f, 180f, 0f);
    type.GetField("viewCamera", flags).SetValue(face, camera);
    type.GetField("directionSource", flags).SetValue(face, root.transform);
    type.GetMethod("OnEnable", flags).Invoke(face, null);
    mesh = (UnityEngine.Mesh)type.GetField("displayMesh", flags).GetValue(face);
    if (mesh == null) throw new System.Exception("Missing display mesh");
    float[] pitches = { 0f, 35f, -35f, 90f };
    for (int person = 0; person < 5; person++)
    foreach (float pitch in pitches)
    for (int yaw = 0; yaw < 360; yaw += 30)
    {
        face.CharacterIndex = person;
        root.transform.rotation = UnityEngine.Quaternion.Euler(pitch, yaw, 0f);
        type.GetMethod("LateUpdate", flags).Invoke(face, null);
        var sprite = (UnityEngine.Sprite)type.GetField("currentSprite", flags).GetValue(face);
        string expected = "Face_" + (person + 1).ToString("00") + (pitch > 0f ? "_Down_" : "_Normal_") + System.Math.Min(yaw, 360 - yaw).ToString("000");
        if (sprite == null || sprite.name != expected) throw new System.Exception("Expected " + expected + ", got " + (sprite == null ? "null" : sprite.name));
        bool mirror = (bool)type.GetField("currentMirror", flags).GetValue(face);
        if (yaw != 0 && yaw != 180 && mirror != (yaw > 180)) throw new System.Exception("Wrong mirror at yaw " + yaw);
        foreach (var uv in mesh.uv) if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) throw new System.Exception("Invalid UV");
        count++;
    }
    root.transform.rotation = UnityEngine.Quaternion.Euler(21f, 0f, 0f);
    type.GetMethod("LateUpdate", flags).Invoke(face, null);
    root.transform.rotation = UnityEngine.Quaternion.Euler(18f, 0f, 0f);
    type.GetMethod("LateUpdate", flags).Invoke(face, null);
    if (!(bool)type.GetField("lookingDown", flags).GetValue(face)) throw new System.Exception("Hysteresis failed");
    root.transform.rotation = UnityEngine.Quaternion.Euler(16f, 0f, 0f);
    type.GetMethod("LateUpdate", flags).Invoke(face, null);
    if ((bool)type.GetField("lookingDown", flags).GetValue(face)) throw new System.Exception("Pitch return failed");
    var renderer = (UnityEngine.MeshRenderer)type.GetField("faceRenderer", flags).GetValue(face);
    var properties = new UnityEngine.MaterialPropertyBlock();
    renderer.GetPropertyBlock(properties);
    if (properties.GetTexture("_MainTex") == null) throw new System.Exception("No texture assigned");
    renderer.GetComponent<UnityEngine.MeshFilter>().sharedMesh = (UnityEngine.Mesh)type.GetField("originalMesh", flags).GetValue(face);
}
finally
{
    if (mesh != null) UnityEngine.Object.DestroyImmediate(mesh);
    if (cameraObject != null) UnityEngine.Object.DestroyImmediate(cameraObject);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
return "PASS: " + count + " direction/person/pitch combinations, mirroring, UV range, texture and pitch hysteresis.";
