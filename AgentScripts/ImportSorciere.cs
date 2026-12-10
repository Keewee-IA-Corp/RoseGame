// Importe la sorcière (Blender -> FBX) en Humanoid et crée son matériau URP.
using UnityEditor;
using UnityEngine;
const string Dir = "Assets/_Project/Personnages/Sorciere";
AssetDatabase.ImportAsset(Dir, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);

var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + "/Sorciere_couleur.png");
ti.maxTextureSize = 1024; ti.sRGBTexture = true; ti.mipmapEnabled = true;
ti.textureCompression = TextureImporterCompression.Compressed;
ti.SaveAndReimport();

var mi = (ModelImporter)AssetImporter.GetAtPath(Dir + "/Sorciere.fbx");
mi.animationType = ModelImporterAnimationType.Human;
mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
mi.materialImportMode = ModelImporterMaterialImportMode.None;
mi.importAnimation = false;
mi.importCameras = false; mi.importLights = false;
mi.meshCompression = ModelImporterMeshCompression.Medium;
mi.SaveAndReimport();

string log = "";
Avatar avatar = null;
foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Dir + "/Sorciere.fbx")) if (o is Avatar a) avatar = a;
log += $"avatar={(avatar != null)} valid={avatar?.isValid} human={avatar?.isHuman}\n";

var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Sorciere.mat");
if (mat == null)
{
    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
    AssetDatabase.CreateAsset(mat, Dir + "/Sorciere.mat");
}
var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Sorciere_couleur.png");
mat.SetTexture("_BaseMap", tex);
mat.SetColor("_BaseColor", Color.white);
mat.SetFloat("_Smoothness", 0.12f);
mat.SetFloat("_Metallic", 0f);
mat.SetFloat("_Cull", 0f); // double face : l'intérieur du chapeau et de la cape
EditorUtility.SetDirty(mat);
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
