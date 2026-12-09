using UnityEngine;
var old = GameObject.Find("OverviewCam");
if (old != null) Object.DestroyImmediate(old);
UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
return "ok";
