// Retire du paquet Starter Assets ce qui ne sert pas au jeu (démos, 1re personne, réglages de pipeline, assistant URP).
using UnityEditor;
var del = new[] {
    "Assets/Starter Assets/Sample",
    "Assets/Starter Assets/TutorialInfo",
    "Assets/Starter Assets/Editor",
    "Assets/Starter Assets/Runtime/FirstPersonController",
    "Assets/Starter Assets/Runtime/Settings",
    "Assets/Starter Assets/Runtime/SpaceRobotKyle",
    "Assets/Starter Assets/Runtime/Mobile",
    "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Materials/Built-in_RP",
};
var failed = new System.Collections.Generic.List<string>();
AssetDatabase.DeleteAssets(del, failed);
return "supprimés, échecs: " + string.Join(",", failed);
