// Importe Starter Assets (téléchargé par l'utilisateur depuis l'Asset Store) sans dialogue.
using UnityEditor;
var pkg = System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData)
    + "/Unity/Asset Store-5.x/Unity Technologies/3D ModelsCharacters/First Person Third Person Character Controllers.unitypackage";
if (!System.IO.File.Exists(pkg)) return "absent: " + pkg;
// contenu de démo du modèle de projet : sa classe Readme entrerait en conflit avec celle du paquet
AssetDatabase.DeleteAsset("Assets/TutorialInfo");
AssetDatabase.DeleteAsset("Assets/Readme.asset");
bool done = false; string err = null;
AssetDatabase.importPackageCompleted += n => done = true;
AssetDatabase.importPackageFailed += (n, e) => { done = true; err = e; };
AssetDatabase.ImportPackage(pkg, false);
await Wait.Until(() => done);
return err ?? "importé";
