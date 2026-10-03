string path = "Assets/NNN/Texture/Human/face/all_face_transparent.png";
UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceSynchronousImport);
var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
importer.textureType = UnityEditor.TextureImporterType.Sprite;
importer.spriteImportMode = UnityEditor.SpriteImportMode.Multiple;
importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
importer.maxTextureSize = 2048;
importer.mipmapEnabled = false;
importer.alphaIsTransparency = true;
importer.filterMode = UnityEngine.FilterMode.Point;
importer.npotScale = UnityEditor.TextureImporterNPOTScale.None;
var settings = new UnityEditor.TextureImporterSettings();
importer.ReadTextureSettings(settings);
settings.spriteMeshType = UnityEngine.SpriteMeshType.FullRect;
importer.SetTextureSettings(settings);
importer.SaveAndReimport();
var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
factory.Init();
var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
if (provider == null) throw new System.Exception("Sprite data provider unavailable");
provider.InitSpriteEditorDataProvider();
var edit = provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteFrameEditCapability>();
if (edit == null || !edit.GetEditCapability().HasCapability(UnityEditor.U2D.Sprites.EEditCapability.CreateAndDeleteSprite))
    throw new System.Exception("Slicing capability unavailable; aborted");
var ids = provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>();
if (ids == null) throw new System.Exception("Sprite ID provider unavailable; aborted");
int width, height;
importer.GetSourceTextureWidthAndHeight(out width, out height);
int[] xs = { 0, 106, 214, 322, 430, 538, 644, 738 };
int[] tops = { 0, 97, 186, 276, 366, 522, 617, 708, 797, 888 };
int[] bottoms = { 97, 186, 276, 366, 462, 617, 708, 797, 888, 992 };
var rects = new System.Collections.Generic.List<UnityEditor.SpriteRect>();
var pairs = new System.Collections.Generic.List<UnityEditor.SpriteNameFileIdPair>();
var old = provider.GetSpriteRects();
for (int row = 0; row < 10; row++)
for (int col = 0; col < 7; col++)
{
    string name = "Face_" + (row % 5 + 1).ToString("00") + (row < 5 ? "_Normal_" : "_Down_") + (col * 30).ToString("000");
    var id = UnityEditor.GUID.Generate();
    foreach (var previous in old) if (previous.name == name) id = previous.spriteID;
    int left = UnityEngine.Mathf.RoundToInt(xs[col] * width / 738f);
    int right = UnityEngine.Mathf.RoundToInt(xs[col + 1] * width / 738f);
    int top = UnityEngine.Mathf.RoundToInt(tops[row] * height / 992f);
    int bottom = UnityEngine.Mathf.RoundToInt(bottoms[row] * height / 992f);
    rects.Add(new UnityEditor.SpriteRect { name = name, spriteID = id,
        rect = new UnityEngine.Rect(left, height - bottom, right - left, bottom - top),
        alignment = UnityEngine.SpriteAlignment.Center, pivot = new UnityEngine.Vector2(0.5f, 0.5f) });
    pairs.Add(new UnityEditor.SpriteNameFileIdPair(name, id));
}
provider.SetSpriteRects(rects.ToArray());
ids.SetNameFileIdPairs(pairs);
provider.Apply();
importer.SaveAndReimport();
return "Sliced " + rects.Count + " sprites at " + width + "x" + height;
