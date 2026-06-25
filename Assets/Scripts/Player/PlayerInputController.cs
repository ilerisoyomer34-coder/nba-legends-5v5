using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerCharacter))]
[RequireComponent(typeof(PlayerBallInteraction))]
public class PlayerInputController : MonoBehaviour
{
    public Camera followCamera;
    public Vector3 targetHoopPosition;
    [HideInInspector] public List<PlayerCharacter> teammates = new List<PlayerCharacter>();

    PlayerCharacter player;
    PlayerBallInteraction ballInteraction;

    public float maxChargeSeconds = 1.1f;
    float chargeStartTime = -1f;
    public float CurrentCharge01 => chargeStartTime < 0f ? 0f : Mathf.Clamp01((Time.time - chargeStartTime) / maxChargeSeconds);
    public bool IsCharging => chargeStartTime >= 0f;

    void Awake()
    {
        player = GetComponent<PlayerCharacter>();
        ballInteraction = GetComponent<PlayerBallInteraction>();
        if (followCamera == null) followCamera = Camera.main;
    }

    void Update()
    {
        if (MatchManager.Instance != null && !MatchManager.Instance.IsGameplayActive)
        {
            player.Move(Vector3.zero, false);
            return;
        }

        HandleMovement();
        HandlePass();
        HandleShoot();
    }

    void HandleMovement()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 input = new Vector3(h, 0f, v);
        if (input.sqrMagnitude > 1f) input.Normalize();

        Vector3 camForward = Vector3.forward;
        Vector3 camRight = Vector3.right;
        if (followCamera != null)
        {
            camForward = Vector3.ProjectOnPlane(followCamera.transform.forward, Vector3.up).normalized;
            camRight = Vector3.ProjectOnPlane(followCamera.transform.right, Vector3.up).normalized;
        }

        Vector3 worldDir = camForward * input.z + camRight * input.x;
        bool sprint = Input.GetKey(KeyCode.LeftShift);
        player.Move(worldDir, sprint);
    }

    void HandlePass()
    {
        if (!Input.GetKeyDown(KeyCode.E)) return;
        if (!ballInteraction.HasBall || teammates.Count == 0) return;

        PlayerCharacter best = null;
        float bestDist = float.MaxValue;
        foreach (var mate in teammates)
        {
            if (mate == player) continue;
            float d = Vector3.Distance(player.transform.position, mate.transform.position);
            if (d < bestDist) { bestDist = d; best = mate; }
        }
        if (best != null) ballInteraction.Pass(best);
    }

    void HandleShoot()
    {
        if (!ballInteraction.HasBall)
        {
            chargeStartTime = -1f;
            return;
        }

        if (Input.GetKeyDown(KeyCode.F))
            chargeStartTime = Time.time;

        if (Input.GetKeyUp(KeyCode.F) && chargeStartTime >= 0f)
        {
            ballInteraction.Shoot(targetHoopPosition, CurrentCharge01);
            chargeStartTime = -1f;
        }
    }
}
