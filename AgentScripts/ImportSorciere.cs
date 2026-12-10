// Importe la sorcière (Blender -> FBX) en Humanoid et crée son matériau URP.
using UnityEditor;
using UnityEngine;
const string Dir = "Assets/_Project/Personnages/Sorciere";
AssetDatabase.ImportAsset(Dir, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);

foreach (var (file, size) in new[] { ("Sorciere_couleur.png", 2048), ("Sorciere_visage.png", 256) })
{
    var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + "/" + file);
    ti.maxTextureSize = size; ti.sRGBTexture = true; ti.mipmapEnabled = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    ti.textureCompression = TextureImporterCompression.Compressed;
    ti.SaveAndReimport();
}

var mi = (ModelImporter)AssetImporter.GetAtPath(Dir + "/Sorciere.fbx");
mi.animationType = ModelImporterAnimationType.Human;
mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
mi.materialImportMode = ModelImporterMaterialImportMode.None;
mi.importAnimation = false;
mi.importCameras = false; mi.importLights = false;
mi.meshCompression = ModelImporterMeshCompression.Medium;
mi.SaveAndReimport();

// correspondance humanoïde explicite (les os Jupe_* ne doivent pas troubler l'auto-détection)
{
    var root = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/Sorciere.fbx");
    var human = new System.Collections.Generic.List<HumanBone>();
    var all = root.GetComponentsInChildren<Transform>(true);
    foreach (string boneName in HumanTrait.BoneName)
    {
        string key = boneName.Replace(" ", "");
        foreach (var t in all)
            if (t.name == key) { human.Add(new HumanBone { boneName = t.name, humanName = boneName, limit = new HumanLimit { useDefaultValues = true } }); break; }
    }
    var skel = new System.Collections.Generic.List<SkeletonBone>();
    foreach (var t in all)
        skel.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
    var hd = mi.humanDescription;
    hd.human = human.ToArray(); hd.skeleton = skel.ToArray();
    hd.upperArmTwist = 0.5f; hd.lowerArmTwist = 0.5f; hd.upperLegTwist = 0.5f; hd.lowerLegTwist = 0.5f;
    hd.armStretch = 0.05f; hd.legStretch = 0.05f; hd.feetSpacing = 0f; hd.hasTranslationDoF = false;
    mi.humanDescription = hd;
    mi.SaveAndReimport();
}

string log = "";
Avatar avatar = null;
foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Dir + "/Sorciere.fbx")) if (o is Avatar a) avatar = a;
log += $"avatar={(avatar != null)} valid={avatar?.isValid} human={avatar?.isHuman}\n";

Material MakeMat(string name, string texFile, float smooth)
{
    var m = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/" + name + ".mat");
    if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, Dir + "/" + name + ".mat"); }
    m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/" + texFile));
    m.SetColor("_BaseColor", Color.white);
    m.SetFloat("_Smoothness", smooth);
    m.SetFloat("_Metallic", 0f);
    m.SetFloat("_Cull", 0f); // double face : intérieur du chapeau, des manches et de la cape
    EditorUtility.SetDirty(m);
    return m;
}
MakeMat("Sorciere", "Sorciere_couleur.png", 0.12f);
MakeMat("Sorciere_visage", "Sorciere_visage.png", 0.3f);
AssetDatabase.SaveAssets();

var model = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/Sorciere.fbx");
var smr = model.GetComponentInChildren<SkinnedMeshRenderer>();
log += $"bounds={smr.sharedMesh.bounds} verts={smr.sharedMesh.vertexCount} bones={smr.bones.Length}\n";
var anim = model.GetComponent<Animator>();
if (avatar != null && avatar.isHuman)
{
    var hd = mi.humanDescription;
    log += $"humanBones={hd.human.Length}\n";
}
return log;
