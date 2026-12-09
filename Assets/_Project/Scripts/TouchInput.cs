using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Commandes tactiles : moitié gauche de l'écran = joystick de déplacement,
/// moitié droite = glisser pour tourner la caméra, bouton en bas à droite = saut.
/// Les valeurs sont lues par ThirdPersonController et ThirdPersonCamera.
/// </summary>
public class TouchInput : MonoBehaviour
{
    public static Vector2 Move;      // -1..1
    public static Vector2 Look;      // pixels ce frame
    public static bool Jump;         // vrai pendant le frame de l'appui
    public static bool Active;       // un écran tactile a servi

    public float joystickRadiusInches = 0.6f;

    int _moveId = -1, _lookId = -1, _jumpId = -1;
    Vector2 _moveOrigin, _moveCurrent, _lastLook;
    Texture2D _circle;

    float Dpi => Screen.dpi > 0 ? Screen.dpi : 160f;
    float JoyRadius => joystickRadiusInches * Dpi;
    float JumpRadius => 0.45f * Dpi;
    Vector2 JumpCenter => new Vector2(Screen.width - 0.9f * Dpi, 0.9f * Dpi);

    void Update()
    {
        Move = Vector2.zero;
        Look = Vector2.zero;
        Jump = false;
        var ts = Touchscreen.current;
        if (ts == null) return;

        bool moveSeen = false, lookSeen = false, jumpSeen = false;
        foreach (TouchControl t in ts.touches)
        {
            var phase = t.phase.ReadValue();
            bool active = phase == UnityEngine.InputSystem.TouchPhase.Began
                       || phase == UnityEngine.InputSystem.TouchPhase.Moved
                       || phase == UnityEngine.InputSystem.TouchPhase.Stationary;
            if (!active) continue;
            Active = true;
            int id = t.touchId.ReadValue();
            Vector2 p = t.position.ReadValue();

            if (id != _moveId && id != _lookId && id != _jumpId)
            {
                // nouveau doigt
                if (Vector2.Distance(p, JumpCenter) < JumpRadius * 1.3f) { _jumpId = id; Jump = true; }
                else if (p.x < Screen.width * 0.5f && _moveId < 0) { _moveId = id; _moveOrigin = p; }
                else if (_lookId < 0) { _lookId = id; _lastLook = p; }
            }

            if (id == _moveId)
            {
                moveSeen = true;
                _moveCurrent = p;
                Move = Vector2.ClampMagnitude((p - _moveOrigin) / JoyRadius, 1f);
            }
            else if (id == _lookId)
            {
                lookSeen = true;
                Look += p - _lastLook;
                _lastLook = p;
            }
            else if (id == _jumpId) jumpSeen = true;
        }
        if (!moveSeen) _moveId = -1;
        if (!lookSeen) _lookId = -1;
        if (!jumpSeen) _jumpId = -1;
    }

    void OnGUI()
    {
        if (!Active) return;
        if (_circle == null) _circle = MakeCircle(64);
        var old = GUI.color;
        // bouton de saut
        Vector2 jc = ToGui(JumpCenter);
        GUI.color = new Color(1f, 1f, 1f, _jumpId >= 0 ? 0.55f : 0.3f);
        DrawCircle(jc, JumpRadius);
        // joystick
        if (_moveId >= 0)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            DrawCircle(ToGui(_moveOrigin), JoyRadius);
            GUI.color = new Color(1f, 1f, 1f, 0.55f);
            Vector2 knob = _moveOrigin + Vector2.ClampMagnitude(_moveCurrent - _moveOrigin, JoyRadius);
            DrawCircle(ToGui(knob), JoyRadius * 0.4f);
        }
        GUI.color = old;
    }

    static Vector2 ToGui(Vector2 screen) => new Vector2(screen.x, Screen.height - screen.y);

    void DrawCircle(Vector2 c, float r) => GUI.DrawTexture(new Rect(c.x - r, c.y - r, 2 * r, 2 * r), _circle);

    static Texture2D MakeCircle(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float h = size * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(h, h)) / h;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 8f)));
        }
        tex.Apply();
        return tex;
    }
}
