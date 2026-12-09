using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
float t = Time.time; await Wait.Until(() => Time.time > t + 0.8f);
var a = Object.FindAnyObjectByType<ThirdPersonController>().animator;
return $"anim speed={a.GetFloat("Speed"):F2} grounded={a.GetBool("Grounded")} state={a.GetCurrentAnimatorStateInfo(0).shortNameHash}";
