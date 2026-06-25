using System.Collections;
using UnityEngine;

/// <summary>
/// Mocap/animasyon klipleri olmadan, limb transform'larını her frame matematiksel
/// olarak döndürerek koşu/dripling/şut hissi veren prosedürel animasyon sistemi.
/// </summary>
[RequireComponent(typeof(PlayerCharacter))]
public class ProceduralPlayerAnimator : MonoBehaviour
{
    PlayerCharacter player;
    PlayerVisualRig rig;

    Quaternion bindUpperArmL, bindUpperArmR, bindLowerArmL, bindLowerArmR;
    Quaternion bindUpperLegL, bindUpperLegR, bindLowerLegL, bindLowerLegR;
    Quaternion bindTorsoChest, bindHead;

    float locomotionPhase;
    bool busyWithAction;
    bool hasBall;

    void Awake()
    {
        player = GetComponent<PlayerCharacter>();
        rig = GetComponentInChildren<PlayerVisualRig>();
    }

    void Start()
    {
        if (rig == null) return;
        bindUpperArmL = rig.upperArmL.localRotation;
        bindUpperArmR = rig.upperArmR.localRotation;
        bindLowerArmL = rig.lowerArmL.localRotation;
        bindLowerArmR = rig.lowerArmR.localRotation;
        bindUpperLegL = rig.upperLegL.localRotation;
        bindUpperLegR = rig.upperLegR.localRotation;
        bindLowerLegL = rig.lowerLegL.localRotation;
        bindLowerLegR = rig.lowerLegR.localRotation;
        bindTorsoChest = rig.torsoChest.localRotation;
        bindHead = rig.head.localRotation;
    }

    public void SetHasBall(bool value) => hasBall = value;

    void Update()
    {
        if (rig == null || busyWithAction) return;

        Vector3 flatVelocity = player.Velocity;
        flatVelocity.y = 0f;
        float speedNorm = Mathf.Clamp01(flatVelocity.magnitude / Mathf.Max(player.SprintMoveSpeed, 0.01f));

        locomotionPhase += Time.deltaTime * Mathf.Lerp(2.2f, 11f, speedNorm) * (speedNorm > 0.03f ? 1f : 0.35f);

        float legSwing = Mathf.Sin(locomotionPhase) * Mathf.Lerp(4f, 38f, speedNorm);
        float armSwing = Mathf.Sin(locomotionPhase + Mathf.PI) * Mathf.Lerp(3f, 28f, speedNorm);
        float bob = Mathf.Sin(locomotionPhase * 2f) * Mathf.Lerp(0.5f, 2.5f, speedNorm);

        rig.upperLegL.localRotation = bindUpperLegL * Quaternion.Euler(legSwing, 0f, 0f);
        rig.upperLegR.localRotation = bindUpperLegR * Quaternion.Euler(-legSwing, 0f, 0f);
        rig.lowerLegL.localRotation = bindLowerLegL * Quaternion.Euler(Mathf.Max(0f, -legSwing) * 0.6f, 0f, 0f);
        rig.lowerLegR.localRotation = bindLowerLegR * Quaternion.Euler(Mathf.Max(0f, legSwing) * 0.6f, 0f, 0f);

        if (hasBall)
        {
            // Top elde: sağ kol top hizasında sabit, sol kol dengeleme için hafif sallanır.
            float dribble = Mathf.Sin(Time.time * 7f) * 6f;
            rig.upperArmR.localRotation = bindUpperArmR * Quaternion.Euler(-55f + dribble, 0f, 8f);
            rig.lowerArmR.localRotation = bindLowerArmR * Quaternion.Euler(35f, 0f, 0f);
            rig.upperArmL.localRotation = bindUpperArmL * Quaternion.Euler(armSwing * 0.4f, 0f, 0f);
        }
        else
        {
            rig.upperArmL.localRotation = bindUpperArmL * Quaternion.Euler(armSwing, 0f, 0f);
            rig.upperArmR.localRotation = bindUpperArmR * Quaternion.Euler(-armSwing, 0f, 0f);
            rig.lowerArmL.localRotation = bindLowerArmL;
            rig.lowerArmR.localRotation = bindLowerArmR;
        }

        rig.torsoChest.localRotation = bindTorsoChest * Quaternion.Euler(0f, 0f, bob * 0.3f);
        rig.head.localRotation = bindHead;
    }

    public void PlayShootMotion(float chargeNormalized, System.Action onRelease)
    {
        StartCoroutine(ShootRoutine(chargeNormalized, onRelease));
    }

    IEnumerator ShootRoutine(float chargeNormalized, System.Action onRelease)
    {
        busyWithAction = true;
        float windup = Mathf.Lerp(0.12f, 0.32f, chargeNormalized);
        float t = 0f;
        while (t < windup)
        {
            t += Time.deltaTime;
            float k = t / windup;
            rig.upperArmR.localRotation = bindUpperArmR * Quaternion.Euler(Mathf.Lerp(-55f, -150f, k), 0f, 8f);
            rig.upperArmL.localRotation = bindUpperArmL * Quaternion.Euler(Mathf.Lerp(0f, -100f, k), 0f, 0f);
            rig.lowerArmR.localRotation = bindLowerArmR * Quaternion.Euler(Mathf.Lerp(35f, 10f, k), 0f, 0f);
            yield return null;
        }

        onRelease?.Invoke();

        float follow = 0.18f;
        t = 0f;
        while (t < follow)
        {
            t += Time.deltaTime;
            float k = t / follow;
            rig.upperArmR.localRotation = bindUpperArmR * Quaternion.Euler(Mathf.Lerp(-150f, -20f, k), 0f, 8f);
            rig.upperArmL.localRotation = bindUpperArmL * Quaternion.Euler(Mathf.Lerp(-100f, 0f, k), 0f, 0f);
            yield return null;
        }
        busyWithAction = false;
    }

    public void PlayPassMotion()
    {
        StartCoroutine(PassRoutine());
    }

    IEnumerator PassRoutine()
    {
        busyWithAction = true;
        float dur = 0.16f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = t / dur;
            rig.upperArmR.localRotation = bindUpperArmR * Quaternion.Euler(Mathf.Lerp(-55f, -95f, Mathf.Sin(k * Mathf.PI)), 0f, 0f);
            rig.upperArmL.localRotation = bindUpperArmL * Quaternion.Euler(Mathf.Lerp(0f, -60f, Mathf.Sin(k * Mathf.PI)), 0f, 0f);
            yield return null;
        }
        busyWithAction = false;
    }
}
