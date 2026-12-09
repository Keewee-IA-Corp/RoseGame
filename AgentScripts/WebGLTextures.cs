// Réglages d'import WebGL pour les textures du personnage : 1024 px max, compression normale.
using UnityEditor;
int n = 0;
foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Starter Assets" }))
{
    var path = AssetDatabase.GUIDToAssetPath(guid);
    if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue;
    var ps = ti.GetPlatformTextureSettings("WebGL");
    ps.overridden = true;
    ps.maxTextureSize = 1024;
    ps.textureCompression = TextureImporterCompression.Compressed;
    ps.format = TextureImporterFormat.Automatic;
    ti.SetPlatformTextureSettings(ps);
    ti.SaveAndReimport();
    n++;
}
return n + " textures réglées";
