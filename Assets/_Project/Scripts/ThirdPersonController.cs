using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Déplacement à la troisième personne, relatif à la caméra.
/// Clavier : ZQSD (AZERTY) / WASD (QWERTY) / flèches, Maj = courir, Espace = sauter.
/// Manette : stick gauche, bouton Sud = sauter, gâchette gauche = courir. Tactile : voir TouchInput.
/// L'Input System lit les touches par position physique : « W » = la touche Z sur un clavier AZERTY.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class ThirdPersonController : MonoBehaviour
{
    public Transform cameraTransform;
    public Animator animator;              // optionnel : contrôleur Starter Assets (Speed, Grounded, Jump, FreeFall, MotionSpeed)

    [Header("Mouvement")]
    public float walkSpeed = 2.4f;         // proche des animations Starter Assets (marche 2, course 6)
    public float runSpeed = 5.8f;
    public float acceleration = 14f;
    public float turnSpeed = 720f;         // degrés / seconde

    [Header("Saut")]
    public float jumpHeight = 1.1f;
    public float gravity = -22f;

    [Header("Sol")]
    public float groundCheckRadius = 0.3f;
    public float groundCheckOffset = 0.1f;
    public LayerMask groundMask = ~(1 << 2);
    public float freeFallDelay = 0.2f;

    [Header("Sécurité")]
    public float respawnBelowY = -6f;

    public float CurrentSpeed { get; private set; }
    public bool Grounded { get; private set; }

    CharacterController _cc;
    Vector3 _moveDir;
    float _verticalVelocity;
    float _airTime;
    float _inputAmount;
    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int GroundedId = Animator.StringToHash("Grounded");
    static readonly int JumpId = Animator.StringToHash("Jump");
    static readonly int FreeFallId = Animator.StringToHash("FreeFall");
    static readonly int MotionSpeedId = Animator.StringToHash("MotionSpeed");
    Vector3 _spawnPos;
    Quaternion _spawnRot;

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        _spawnPos = transform.position;
        _spawnRot = transform.rotation;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        ReadInput(out Vector2 move, out bool sprint, out bool jump);

        Vector3 fwd = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-4f) fwd = transform.forward;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        Vector3 wish = fwd * move.y + right * move.x;
        float amount = Mathf.Clamp01(wish.magnitude);
        _inputAmount = amount;
        if (amount > 0.01f) wish /= wish.magnitude;

        float targetSpeed = amount * (sprint ? runSpeed : walkSpeed);
        CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, acceleration * dt);

        if (amount > 0.01f)
        {
            _moveDir = wish;
            Quaternion look = Quaternion.LookRotation(wish, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * dt);
        }

        Vector3 feet = transform.position + Vector3.up * (groundCheckRadius - groundCheckOffset);
        Grounded = _cc.isGrounded || (_verticalVelocity <= 0.5f && Physics.CheckSphere(feet, groundCheckRadius, groundMask, QueryTriggerInteraction.Ignore));
        bool jumped = false;
        if (Grounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
        if (jump && Grounded) { _verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity); jumped = true; Grounded = false; }
        _verticalVelocity += gravity * dt;
        _airTime = Grounded ? 0f : _airTime + dt;

        Vector3 velocity = _moveDir * CurrentSpeed + Vector3.up * _verticalVelocity;
        _cc.Move(velocity * dt);

        if (transform.position.y < respawnBelowY) Respawn();

        if (animator != null)
        {
            animator.SetFloat(SpeedId, CurrentSpeed);
            animator.SetFloat(MotionSpeedId, _inputAmount > 0.01f ? Mathf.Max(0.5f, _inputAmount) : 1f);
            animator.SetBool(GroundedId, Grounded);
            if (Grounded) animator.SetBool(JumpId, false);
            if (jumped) animator.SetBool(JumpId, true);
            animator.SetBool(FreeFallId, !Grounded && _airTime > freeFallDelay);
        }
    }

    void Respawn()
    {
        _cc.enabled = false;
        transform.SetPositionAndRotation(_spawnPos, _spawnRot);
        _cc.enabled = true;
        _verticalVelocity = 0f;
        CurrentSpeed = 0f;
    }

    static void ReadInput(out Vector2 move, out bool sprint, out bool jump)
    {
        move = Vector2.zero;
        sprint = false;
        jump = false;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            sprint |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            jump |= kb.spaceKey.wasPressedThisFrame;
        }

        var pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 s = pad.leftStick.ReadValue();
            if (s.sqrMagnitude > move.sqrMagnitude) move = s;
            sprint |= pad.leftTrigger.isPressed || pad.leftStickButton.isPressed;
            jump |= pad.buttonSouth.wasPressedThisFrame;
        }

        if (TouchInput.Move.sqrMagnitude > move.sqrMagnitude)
        {
            move = TouchInput.Move;
            sprint |= TouchInput.Move.magnitude > 0.95f;
        }
        jump |= TouchInput.Jump;

        move = Vector2.ClampMagnitude(move, 1f);
    }
}
