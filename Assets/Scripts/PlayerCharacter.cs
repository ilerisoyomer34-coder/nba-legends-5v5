using UnityEngine;

public enum Team { Red, Blue }

[RequireComponent(typeof(CharacterController))]
public class PlayerCharacter : MonoBehaviour
{
    [Header("Kimlik")]
    public PlayerData data;
    public bool isHumanControlled;

    [Header("Anchors (PlayerVisualRig'den doldurulur)")]
    public Transform handAnchor;     // top tutma/dripling noktası (BallAnchor)

    [Header("Stamina")]
    public float maxStamina = 100f;
    [HideInInspector] public float stamina = 100f;
    public float staminaDrainPerSecond = 9f;
    public float staminaRegenPerSecond = 14f;

    CharacterController controller;
    PlayerVisualRig visualRig;

    public Vector3 FacingDirection => transform.forward;
    public Team Team => data != null ? data.team : Team.Red;
    public float StaminaFactor => Mathf.Lerp(0.65f, 1f, stamina / maxStamina);

    public float BaseMoveSpeed => data != null ? Mathf.Lerp(3.4f, 6.2f, data.speed / 99f) : 4.8f;
    public float SprintMoveSpeed => BaseMoveSpeed * 1.45f;

    public Vector3 Velocity { get; private set; }
    Vector3 lastPosition;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        visualRig = GetComponentInChildren<PlayerVisualRig>();
        if (visualRig != null && handAnchor == null)
            handAnchor = visualRig.ballAnchor;
        stamina = maxStamina;
        lastPosition = transform.position;
    }

    void Update()
    {
        Velocity = (transform.position - lastPosition) / Mathf.Max(Time.deltaTime, 0.0001f);
        lastPosition = transform.position;
    }

    public void Move(Vector3 worldDirection, bool sprint)
    {
        bool moving = worldDirection.sqrMagnitude > 0.0001f;
        if (moving)
        {
            worldDirection.Normalize();
            Quaternion targetRot = Quaternion.LookRotation(worldDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 720f * Time.deltaTime);
        }

        float speed = (sprint ? SprintMoveSpeed : BaseMoveSpeed) * StaminaFactor;
        Vector3 motion = worldDirection * speed;
        motion.y = -2f; // CharacterController'ı zemine yapışık tutmak için
        controller.Move(motion * Time.deltaTime);

        bool drainStamina = sprint && moving;
        stamina += (drainStamina ? -staminaDrainPerSecond : staminaRegenPerSecond) * Time.deltaTime;
        stamina = Mathf.Clamp(stamina, 0f, maxStamina);
    }

    /// <summary>Karakteri belirli bir dünya pozisyonuna baktırır (top sahibi değilken bile).</summary>
    public void FaceTowards(Vector3 worldPosition)
    {
        Vector3 dir = worldPosition - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 720f * Time.deltaTime);
    }
}
