using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Caméra orbitale à la troisième personne.
/// Souris : glisser (clic gauche ou droit) pour tourner, molette pour zoomer.
/// Manette : stick droit. Tactile : glisser sur la moitié droite de l'écran.
/// Elle ne traverse pas le décor (sphere cast) et reste au-dessus de l'eau.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 targetOffset = new Vector3(0f, 1.5f, 0f);

    public float yaw = 0f;
    public float pitch = 15f;
    public float distance = 6f;

    [Header("Limites")]
    public float minPitch = -25f;
    public float maxPitch = 70f;
    public float minDistance = 2f;
    public float maxDistance = 12f;

    [Header("Sensibilité")]
    public float mouseSensitivity = 0.15f;  // degrés par pixel
    public float touchSensitivity = 0.25f;  // degrés par pixel
    public float gamepadSpeed = 140f;       // degrés / seconde
    public float zoomStep = 1f;

    [Header("Collisions")]
    public float collisionRadius = 0.25f;
    public LayerMask collisionMask = ~(1 << 2); // tout sauf « Ignore Raycast » (le joueur)
    public float waterLevel = 0f;
    public float minAboveWater = 0.4f;

    float _distanceSmooth;

    void Start()
    {
        _distanceSmooth = distance;
        if (target != null) yaw = target.eulerAngles.y;
        LateUpdate();
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.isPressed || mouse.rightButton.isPressed)
            {
                Vector2 d = mouse.delta.ReadValue();
                yaw += d.x * mouseSensitivity;
                pitch -= d.y * mouseSensitivity;
            }
            float scroll = mouse.scroll.ReadValue().y;
            // Le pas de molette varie selon la plateforme : on ne garde que le signe.
            if (Mathf.Abs(scroll) > 0.01f) distance -= Mathf.Sign(scroll) * zoomStep;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 s = pad.rightStick.ReadValue();
            yaw += s.x * gamepadSpeed * dt;
            pitch -= s.y * gamepadSpeed * dt;
        }
        yaw += TouchInput.Look.x * touchSensitivity;
        pitch -= TouchInput.Look.y * touchSensitivity;

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        if (target == null) return;
        Vector3 center = target.position + targetOffset;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rot * Vector3.back;

        float wanted = distance;
        if (Physics.SphereCast(center, collisionRadius, back, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            wanted = Mathf.Max(0.5f, hit.distance);

        // rapprochement immédiat (pas de clipping), éloignement doux
        _distanceSmooth = wanted < _distanceSmooth ? wanted : Mathf.Lerp(_distanceSmooth, wanted, 1f - Mathf.Exp(-6f * dt));

        Vector3 pos = center + back * _distanceSmooth;
        float minY = waterLevel + minAboveWater;
        if (pos.y < minY) pos.y = minY;
        transform.SetPositionAndRotation(pos, Quaternion.LookRotation(center - pos, Vector3.up));
    }
}
