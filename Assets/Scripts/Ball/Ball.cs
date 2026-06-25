using System;
using System.Collections.Generic;
using UnityEngine;

public enum BallState { Held, Loose }

[RequireComponent(typeof(Rigidbody))]
public class Ball : MonoBehaviour
{
    public BallState state = BallState.Loose;
    public PlayerCharacter holder;

    [HideInInspector] public PlayerCharacter shooter;
    [HideInInspector] public bool shooterIsThree;
    [HideInInspector] public PlayerCharacter lastPasser;

    public float pickupRadius = 0.7f;
    public float releaseCooldown = 0.18f;
    public Vector3 hoopAPosition;
    public Vector3 hoopBPosition;
    public float reboundContestRadius = 3.0f;

    public event Action<PlayerCharacter> OnPickedUp;
    public event Action OnReleased;

    Rigidbody rb;
    float pickupBlockedUntil;
    float dribbleClock;

    public bool IsHeld => state == BallState.Held;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (state == BallState.Held && holder != null)
        {
            FollowHolder();
            return;
        }

        if (Time.time < pickupBlockedUntil) return;

        TryAutoPickup();
    }

    void FollowHolder()
    {
        dribbleClock += Time.deltaTime;
        Transform anchor = holder.handAnchor;
        if (anchor == null) anchor = holder.transform;

        float bounce = Mathf.Abs(Mathf.Sin(dribbleClock * 6.5f)) * 0.12f;
        transform.position = anchor.position + Vector3.down * bounce;
        transform.rotation = Quaternion.identity;
    }

    void TryAutoPickup()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, pickupRadius);
        List<PlayerCharacter> candidates = null;
        for (int i = 0; i < hits.Length; i++)
        {
            PlayerCharacter pc = hits[i].GetComponentInParent<PlayerCharacter>();
            if (pc == null) continue;
            (candidates ??= new List<PlayerCharacter>()).Add(pc);
        }
        if (candidates == null || candidates.Count == 0) return;

        PlayerCharacter chosen;
        bool nearHoop = Vector3.Distance(transform.position, hoopAPosition) < reboundContestRadius
                         || Vector3.Distance(transform.position, hoopBPosition) < reboundContestRadius;
        if (nearHoop && candidates.Count > 1)
            chosen = WeightedByRebounding(candidates);
        else
            chosen = Closest(candidates);

        PickUp(chosen);
    }

    PlayerCharacter Closest(List<PlayerCharacter> candidates)
    {
        PlayerCharacter best = candidates[0];
        float bestDist = Vector3.Distance(transform.position, best.transform.position);
        for (int i = 1; i < candidates.Count; i++)
        {
            float d = Vector3.Distance(transform.position, candidates[i].transform.position);
            if (d < bestDist) { bestDist = d; best = candidates[i]; }
        }
        return best;
    }

    PlayerCharacter WeightedByRebounding(List<PlayerCharacter> candidates)
    {
        float total = 0f;
        foreach (var c in candidates)
        {
            float reb = c.data != null ? c.data.rebounding : 50f;
            total += 1f + reb / 50f;
        }
        float roll = UnityEngine.Random.value * total;
        float acc = 0f;
        foreach (var c in candidates)
        {
            float reb = c.data != null ? c.data.rebounding : 50f;
            acc += 1f + reb / 50f;
            if (roll <= acc) return c;
        }
        return candidates[candidates.Count - 1];
    }

    public void PickUp(PlayerCharacter player)
    {
        if (player == null) return;
        state = BallState.Held;
        holder = player;
        dribbleClock = 0f;
        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        var animator = player.GetComponent<ProceduralPlayerAnimator>();
        if (animator != null) animator.SetHasBall(true);

        OnPickedUp?.Invoke(player);
    }

    /// <summary>Topu serbest bırakır ve P0->P1 arası, verilen sürede iniş yapacak şekilde balistik fırlatır.</summary>
    public void LaunchBallistic(Vector3 to, float flightTime)
    {
        PlayerCharacter previousHolder = holder;
        ReleaseFromHolder(previousHolder);

        Vector3 from = transform.position;
        float g = Mathf.Abs(Physics.gravity.y);
        Vector3 deltaXZ = new Vector3(to.x - from.x, 0f, to.z - from.z);
        float vy = (to.y - from.y) / flightTime + 0.5f * g * flightTime;
        Vector3 velocity = deltaXZ / flightTime + Vector3.up * vy;

        rb.isKinematic = false;
        rb.linearVelocity = velocity;
        rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 6f;

        pickupBlockedUntil = Time.time + releaseCooldown;
        OnReleased?.Invoke();
    }

    public void MakeLoose()
    {
        ReleaseFromHolder(holder);
        rb.isKinematic = false;
        pickupBlockedUntil = Time.time + releaseCooldown;
    }

    void ReleaseFromHolder(PlayerCharacter previousHolder)
    {
        state = BallState.Loose;
        holder = null;
        if (previousHolder != null)
        {
            var animator = previousHolder.GetComponent<ProceduralPlayerAnimator>();
            if (animator != null) animator.SetHasBall(false);
        }
    }
}
