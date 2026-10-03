using System.Collections.Generic;
using UnityEngine;

// FollowTargetの親回転とSteppedAnimator(1000)のIK評価後に、顔だけをカメラへ戻す。
[DefaultExecutionOrder(2000)]
public class FaceAnim : MonoBehaviour
{
    // 0: front, 3: left, 6: back. Right-facing views mirror these sprites.
    [SerializeField] private List<Sprite> SpriteList = new List<Sprite>();
    [System.Serializable]
    public class CharacterSprites
    {
        public string Name;
        public List<Sprite> Normal = new List<Sprite>();
        public List<Sprite> LookDown = new List<Sprite>();
    }

    [SerializeField] private List<CharacterSprites> characters = new List<CharacterSprites>();
    [SerializeField, Range(0, 4)] private int characterIndex = 1;
    [SerializeField, Range(0f, 90f)] private float lookDownThreshold = 20f;
    [SerializeField, Range(0f, 10f)] private float lookDownHysteresis = 3f;
    private bool lookingDown;

    public int CharacterIndex
    {
        get { return characterIndex; }
        set { characterIndex = Mathf.Clamp(value, 0, Mathf.Max(0, characters.Count - 1)); }
    }

    [Tooltip("Character facing direction (+Z). Defaults to this transform.")]
    [SerializeField] private Transform directionSource;
    [Tooltip("Defaults to Camera.main.")]
    [SerializeField] private Camera viewCamera;
    [SerializeField] private MeshRenderer faceRenderer;

    [SerializeField] private Transform faceTransform;

    private MeshFilter faceFilter;
    private Mesh originalMesh;
    private Mesh displayMesh;
    private MaterialPropertyBlock properties;
    private readonly Vector2[] uv = new Vector2[4];
    private Sprite currentSprite;
    private bool currentMirror;
    private static readonly int MainTex = Shader.PropertyToID("_MainTex");
    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

    private void OnEnable()
    {
        if (faceRenderer == null)
            faceRenderer = GetComponentInChildren<MeshRenderer>();
        if (faceRenderer == null) return;
        faceFilter = faceRenderer.GetComponent<MeshFilter>();
        if (faceFilter == null || faceFilter.sharedMesh == null) return;
        originalMesh = faceFilter.sharedMesh;
        displayMesh = Instantiate(originalMesh);
        displayMesh.name = "FaceAnim (Instance)";
        faceFilter.sharedMesh = displayMesh;
        properties = new MaterialPropertyBlock();
        currentSprite = null;
        LateUpdate();
    }

    private void LateUpdate()
    {
        Camera cameraToUse = viewCamera != null ? viewCamera : Camera.main;
        if (cameraToUse == null) return;

        Transform source = directionSource != null ? directionSource : transform;
        // スプライトの選択・更新有無とは独立して、従来のカメラ正対を毎フレーム維持する。
        // rootやdirectionSourceは回さず、FaceTransformだけを補正する。
        if (faceTransform == null && faceRenderer != null) faceTransform = faceRenderer.transform;
        if (faceTransform != null && faceTransform != source && faceTransform != transform)
            faceTransform.rotation = cameraToUse.transform.rotation;
        if (displayMesh == null) return;
        float pitch = Mathf.Asin(Mathf.Clamp(-source.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
        float threshold = lookingDown ? Mathf.Max(0f, lookDownThreshold - lookDownHysteresis) : lookDownThreshold;
        lookingDown = pitch >= threshold;
        List<Sprite> sprites = SpriteList;
        if (characters != null && characters.Count > 0)
        {
            CharacterSprites character = characters[Mathf.Clamp(characterIndex, 0, characters.Count - 1)];
            if (character != null)
                sprites = lookingDown && character.LookDown.Count > 0 ? character.LookDown : character.Normal;
        }
        if (sprites == null || sprites.Count == 0) return;
        Vector3 forward = Vector3.ProjectOnPlane(source.forward, Vector3.up);
        // Preserve yaw at a vertical pitch, where the projected forward vector vanishes.
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.Cross(source.right, Vector3.up);
        Vector3 toCamera = cameraToUse.orthographic
            ? -cameraToUse.transform.forward
            : cameraToUse.transform.position - transform.position;
        toCamera = Vector3.ProjectOnPlane(toCamera, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f || toCamera.sqrMagnitude < 0.0001f) return;

        float angle = Vector3.SignedAngle(toCamera, forward, Vector3.up);
        int index = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(angle) / 180f * (sprites.Count - 1)), 0, sprites.Count - 1);
        bool mirror = angle < 0f;
        Sprite sprite = sprites[index];

        if (sprite == null || (sprite == currentSprite && mirror == currentMirror)) return;
        faceRenderer.GetPropertyBlock(properties);
        properties.SetTexture(MainTex, sprite.texture);
        properties.SetTexture(BaseMap, sprite.texture);
        faceRenderer.SetPropertyBlock(properties);

        // Set actual mesh UVs: Sprites/Default does not apply _MainTex_ST.
        Rect rect = sprite.textureRect;
        Vector2[] originalUV = originalMesh.uv;
        if (originalUV.Length != uv.Length) return;
        for (int i = 0; i < uv.Length; i++)
        {
            float x = mirror ? 1f - originalUV[i].x : originalUV[i].x;
            uv[i] = new Vector2((rect.x + x * rect.width) / sprite.texture.width,
                (rect.y + originalUV[i].y * rect.height) / sprite.texture.height);
        }
        displayMesh.uv = uv;
        currentSprite = sprite;
        currentMirror = mirror;
    }

    private void OnDisable()
    {
        if (faceFilter != null && faceFilter.sharedMesh == displayMesh)
            faceFilter.sharedMesh = originalMesh;
        if (faceRenderer != null) faceRenderer.SetPropertyBlock(null);
        if (displayMesh != null) Destroy(displayMesh);
        displayMesh = null;
        currentSprite = null;
    }
}
