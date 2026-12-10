// Infos sur le personnage dans la scène (renderers, matériaux, os de jupe)
using UnityEngine;
var go = GameObject.Find("Joueur");
string s = "";
foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s += $"{r.name} -> {r.sharedMaterial?.name} bones={r.bones.Length}\n";
var sk = go.GetComponentInChildren<SkirtDynamics>();
s += "skirt=" + (sk != null) + "\n";
return s;
