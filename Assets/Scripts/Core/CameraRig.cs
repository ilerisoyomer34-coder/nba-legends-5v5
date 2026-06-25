using UnityEngine;

public enum CameraMode { Broadcast, PlayerLock }

public class CameraRig : MonoBehaviour
{
    public CameraMode mode = CameraMode.Broadcast;
    public Transform ball;
    public Transform lockTarget;

    [Header("Broadcast (TV yayın açısı)")]
    public float sideDistance = 15f;
    public float height = 11f;
    public float followLerp = 3.5f;
    public float lookLerp = 4f;

    [Header("Player Lock (üçüncü şahıs)")]
    public Vector3 lockOffset = new Vector3(0f, 4.2f, -5.5f);
    public float lockFollowLerp = 8f;
    public float lockLookLerp = 10f;

    public TeamManager userTeam;

    public void SetLockTarget(Transform target) => lockTarget = target;
    void SetLockTarget(PlayerCharacter pc) => lockTarget = pc != null ? pc.transform : null;

    void Start()
    {
        if (userTeam != null)
        {
            userTeam.OnControlledPlayerChanged += SetLockTarget;
            SetLockTarget(userTeam.ControlledPlayer);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
            mode = mode == CameraMode.Broadcast ? CameraMode.PlayerLock : CameraMode.Broadcast;
    }

    void LateUpdate()
    {
        if (mode == CameraMode.Broadcast) UpdateBroadcast();
        else UpdatePlayerLock();
    }

    void UpdateBroadcast()
    {
        if (ball == null) return;

        Vector3 desiredPos = new Vector3(sideDistance, height, ball.position.z - 3f);
        transform.position = Vector3.Lerp(transform.position, desiredPos, followLerp * Time.deltaTime);

        Vector3 lookPoint = ball.position + Vector3.up * 1f;
        Vector3 lookDir = lookPoint - transform.position;
        if (lookDir.sqrMagnitude > 0.0001f)
        {
            Quaternion desiredRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, lookLerp * Time.deltaTime);
        }
    }

    void UpdatePlayerLock()
    {
        Transform target = lockTarget != null ? lockTarget : ball;
        if (target == null) return;

        Vector3 desiredPos = target.position + lockOffset;
        transform.position = Vector3.Lerp(transform.position, desiredPos, lockFollowLerp * Time.deltaTime);

        Vector3 lookPoint = target.position + Vector3.up * 1.2f;
        Vector3 lookDir = lookPoint - transform.position;
        if (lookDir.sqrMagnitude > 0.0001f)
        {
            Quaternion desiredRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, lockLookLerp * Time.deltaTime);
        }
    }
}
