// Capture d'une vue d'ensemble : crée une caméra temporaire « OverviewCam ».
// unity command script eval --file AgentScripts/Overview.cs, puis capture game_view --source camera --camera OverviewCam
using UnityEngine;
var old = GameObject.Find("OverviewCam");
if (old != null) Object.DestroyImmediate(old);
var go = new GameObject("OverviewCam");
var cam = go.AddComponent<Camera>();
cam.enabled = false;
cam.farClipPlane = 800f;
cam.fieldOfView = 50f;
go.transform.position = new Vector3(-55f, 48f, -70f);
go.transform.LookAt(new Vector3(0f, 0f, 0f));
return "ok";
