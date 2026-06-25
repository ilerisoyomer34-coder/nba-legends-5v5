using UnityEngine;

[RequireComponent(typeof(PlayerCharacter))]
public class PlayerBallInteraction : MonoBehaviour
{
    public Ball ball;

    PlayerCharacter player;
    ProceduralPlayerAnimator animator;

    public bool HasBall => ball != null && ball.holder == player;

    void Awake()
    {
        player = GetComponent<PlayerCharacter>();
        animator = GetComponent<ProceduralPlayerAnimator>();
    }

    public float GetContestFactor(float radius = 2.5f)
    {
        GetNearestDefender(radius, out float bestDist);
        return Mathf.Clamp01(1f - bestDist / radius);
    }

    public PlayerCharacter GetNearestDefender(float radius, out float bestDist)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, radius);
        PlayerCharacter best = null;
        bestDist = radius;
        foreach (var h in hits)
        {
            PlayerCharacter other = h.GetComponentInParent<PlayerCharacter>();
            if (other == null || other == player || other.Team == player.Team) continue;
            float d = Vector3.Distance(transform.position, other.transform.position);
            if (d < bestDist) { bestDist = d; best = other; }
        }
        return best;
    }

    public void Pass(PlayerCharacter target)
    {
        if (!HasBall || target == null) return;

        Vector3 targetPos = target.transform.position + Vector3.up * 1.3f;
        float distance = Vector3.Distance(transform.position, targetPos);
        float flightTime = Mathf.Clamp(distance * 0.10f, 0.16f, 0.55f);

        ball.lastPasser = player;
        animator?.PlayPassMotion();
        ball.LaunchBallistic(targetPos, flightTime);
    }

    public void Shoot(Vector3 hoopWorldPos, float chargeNormalized)
    {
        if (!HasBall) return;

        float distance = Vector3.Distance(new Vector3(transform.position.x, hoopWorldPos.y, transform.position.z), hoopWorldPos);
        bool isThree = distance >= CourtConstants.ThreePointRadius - 0.15f;
        PlayerCharacter defender = GetNearestDefender(2.5f, out float defenderDist);
        float contest = Mathf.Clamp01(1f - defenderDist / 2.5f);

        if (defender != null && contest > 0.75f)
        {
            int defStat = defender.data != null ? defender.data.defense : 70;
            float foulChance = Mathf.Lerp(0.20f, 0.03f, defStat / 99f);
            if (Random.value < foulChance)
            {
                MatchManager.Instance?.HandleShootingFoul(player, defender, isThree);
                return;
            }
        }

        float accuracy = ComputeAccuracy(distance, isThree, chargeNormalized, contest);
        bool make = Random.value < accuracy;

        Vector3 target = hoopWorldPos;
        if (make)
        {
            target += Random.insideUnitSphere * 0.03f;
        }
        else
        {
            Vector3 missDir = Random.insideUnitSphere;
            missDir.y = Mathf.Abs(missDir.y) * 0.25f;
            float magnitude = Mathf.Lerp(0.3f, 1.6f, Mathf.Clamp01(1f - accuracy));
            target += missDir.normalized * magnitude;
        }

        float flightDistance = Vector3.Distance(transform.position, target);
        float flightTime = Mathf.Clamp(0.5f + flightDistance * 0.075f, 0.5f, 1.6f);

        MatchManager.Instance?.RecordShotAttempt(player, isThree);

        animator?.PlayShootMotion(chargeNormalized, () =>
        {
            ball.shooter = player;
            ball.shooterIsThree = isThree;
            ball.LaunchBallistic(target, flightTime);
        });
    }

    float ComputeAccuracy(float distance, bool isThree, float chargeNormalized, float contest)
    {
        PlayerData data = player.data;
        int shooting = data != null ? data.shooting : 70;

        float baseSkill = isThree
            ? Mathf.Lerp(0.22f, 0.72f, shooting / 99f)
            : Mathf.Lerp(0.42f, 0.92f, shooting / 99f);

        float rangePenalty = isThree ? Mathf.Clamp01((distance - CourtConstants.ThreePointRadius) * 0.02f) : 0f;

        float chargeError = Mathf.Abs(chargeNormalized - 0.8f);
        float chargeBonus = chargeError < 0.08f ? 0.15f : -chargeError * 0.45f;

        float traitBonus = 0f;
        if (data != null)
        {
            switch (data.signatureTrait)
            {
                case SignatureTrait.QuickRelease3PT: if (isThree) traitBonus += 0.10f; break;
                case SignatureTrait.ClutchShooter: traitBonus += 0.05f; break;
                case SignatureTrait.FadeawayMidrange: if (!isThree) traitBonus += 0.05f; break;
                case SignatureTrait.SkyHook:
                case SignatureTrait.PaintFootwork:
                case SignatureTrait.PostDominance: if (distance < 3.5f) traitBonus += 0.08f; break;
            }
        }

        float accuracy = baseSkill + chargeBonus + traitBonus - rangePenalty - contest * 0.35f;
        return Mathf.Clamp(accuracy, 0.04f, 0.97f);
    }
}
