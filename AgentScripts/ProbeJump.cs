using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
async System.Threading.Tasks.Task Secs(float s) { float t = Time.time; await Wait.Until(() => Time.time >= t + s); }
var kb = Keyboard.current;
var player = Object.FindAnyObjectByType<ThirdPersonController>();
var cam = Object.FindAnyObjectByType<ThirdPersonCamera>();
await Secs(0.3f);
bool g = player.Grounded;
float y0 = player.transform.position.y;
InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space));   // traité par la boucle du jeu
await Secs(0.1f);
InputSystem.QueueStateEvent(kb, new KeyboardState());
float yMax = y0;
float t0 = Time.time;
await Wait.Until(() => { yMax = Mathf.Max(yMax, player.transform.position.y); return Time.time > t0 + 0.6f; });
// marche 1,5 s en ZQSD : Z = W physique, puis Q = A physique (gauche)
Vector3 p0 = player.transform.position;
InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W));
await Secs(1.5f);
Vector3 p1 = player.transform.position;
InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W, Key.LeftShift));
await Secs(1.5f);
Vector3 p2 = player.transform.position;
InputSystem.QueueStateEvent(kb, new KeyboardState());
await Secs(0.3f);
return $"grounded={g} saut +{yMax - y0:F2} m | marche 1,5 s : {(p1 - p0).magnitude:F2} m | course 1,5 s : {(p2 - p1).magnitude:F2} m | pos {player.transform.position} camDist {(Camera.main.transform.position - player.transform.position).magnitude:F1}";
