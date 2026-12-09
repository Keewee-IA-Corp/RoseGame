// Sonde Play mode : vérifie que le jeu tourne, que le joueur avance, court, saute, et que la caméra tourne.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
async System.Threading.Tasks.Task Frames(int n) { int f = Time.frameCount; await Wait.Until(() => Time.frameCount >= f + n); }
var kb = Keyboard.current;
var player = Object.FindAnyObjectByType<ThirdPersonController>();
var cam = Object.FindAnyObjectByType<ThirdPersonCamera>();
await Frames(10);
int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup;
await Frames(60);
float fps = 60f / (Time.realtimeSinceStartup - t0);
Vector3 p0 = player.transform.position;
Vector3 camFwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
// marcher (touche W = Z en AZERTY)
InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W)); InputSystem.Update();
await Frames(60);
Vector3 p1 = player.transform.position;
float walk = player.CurrentSpeed;
// courir
InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W, Key.LeftShift)); InputSystem.Update();
await Frames(40);
float run = player.CurrentSpeed;
Vector3 p2 = player.transform.position;
InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update();
await Frames(30);
// sauter
float y0 = player.transform.position.y;
InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space)); InputSystem.Update();
await Frames(2);
InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update();
float yMax = y0;
for (int i = 0; i < 25; i++) { await Frames(1); yMax = Mathf.Max(yMax, player.transform.position.y); }
// tourner la caméra (glisser clic droit)
float yaw0 = cam.yaw;
for (int i = 0; i < 5; i++) { InputSystem.QueueStateEvent(Mouse.current, new MouseState { delta = new Vector2(100, 0), buttons = 2 }); InputSystem.Update(); await Frames(1); }
InputSystem.QueueStateEvent(Mouse.current, new MouseState()); InputSystem.Update();
float along = Vector3.Dot(p1 - p0, camFwd);
return $"playing={Application.isPlaying} fps~{fps:F0} | marche: {along:F2} m dans l'axe caméra, vitesse {walk:F2} | course: vitesse {run:F2}, {(p2 - p1).magnitude:F2} m | saut: +{yMax - y0:F2} m | yaw {yaw0:F0}->{cam.yaw:F0} | pos {player.transform.position}";
