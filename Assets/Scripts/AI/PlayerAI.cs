using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// NavMesh kullanmadan, açık dikdörtgen saha üzerinde steering tabanlı basit CPU oyuncu FSM'i.
/// Ofansta spacing/cut, defansta man-mark/help; top serbestken (tip-off / loose ball) topa koşar.
/// </summary>
[RequireComponent(typeof(PlayerCharacter))]
[RequireComponent(typeof(PlayerBallInteraction))]
public class PlayerAI : MonoBehaviour
{
    public Ball ball;
    public Vector3 attackHoopPosition;
    public Vector3 defendHoopPosition;
    [HideInInspector] public List<PlayerCharacter> teammates = new List<PlayerCharacter>();
    [HideInInspector] public List<PlayerCharacter> opponents = new List<PlayerCharacter>();
    public PlayerCharacter manMarkAssignment;

    PlayerCharacter player;
    PlayerBallInteraction ballInteraction;

    const float DecisionInterval = 0.2f;
    float nextDecisionTime;
    Vector3 currentTarget;
    bool wantsSprint;

    float cutTimer;
    bool isCutting;

    void Awake()
    {
        player = GetComponent<PlayerCharacter>();
        ballInteraction = GetComponent<PlayerBallInteraction>();
        currentTarget = transform.position;
    }

    void Update()
    {
        if (ball == null) return;
        if (MatchManager.Instance != null && !MatchManager.Instance.IsGameplayActive)
        {
            player.Move(Vector3.zero, false);
            return;
        }

        if (Time.time >= nextDecisionTime)
        {
            nextDecisionTime = Time.time + DecisionInterval;
            Decide();
        }

        Vector3 toTarget = currentTarget - transform.position;
        toTarget.y = 0f;
        if (toTarget.magnitude < 0.35f)
        {
            player.Move(Vector3.zero, false);
            player.FaceTowards(ball.transform.position);
        }
        else
        {
            player.Move(toTarget.normalized, wantsSprint);
        }
    }

    Vector3 AttackDir => (attackHoopPosition - defendHoopPosition).normalized;
    Vector3 SideAxis => Vector3.Cross(Vector3.up, AttackDir).normalized;

    void Decide()
    {
        bool ballLoose = ball.holder == null;
        bool myTeamHasBall = !ballLoose && ball.holder.Team == player.Team;
        bool iHaveBall = ball.holder == player;

        if (ballLoose)
        {
            float distToBall = Vector3.Distance(transform.position, ball.transform.position);
            if (distToBall < 9f)
            {
                currentTarget = ball.transform.position;
                wantsSprint = true;
                return;
            }
            currentTarget = OffSpotPosition();
            wantsSprint = false;
            return;
        }

        if (iHaveBall)
        {
            DecideWithBall();
            return;
        }

        if (myTeamHasBall)
        {
            DecideOffBall();
            return;
        }

        DecideDefense();
    }

    void DecideWithBall()
    {
        wantsSprint = true;
        float distToHoop = Vector3.Distance(transform.position, attackHoopPosition);
        float contest = ballInteraction.GetContestFactor();
        int shooting = player.data != null ? player.data.shooting : 70;

        float preferredRange = PreferredShootingRange();
        bool inRange = distToHoop <= preferredRange;
        bool openEnough = contest < 0.55f;

        if (inRange && openEnough && Random.value < Mathf.Lerp(0.02f, 0.10f, shooting / 99f))
        {
            float charge = Random.Range(0.72f, 0.88f);
            ballInteraction.Shoot(attackHoopPosition, charge);
            currentTarget = transform.position;
            return;
        }

        if (!inRange)
        {
            currentTarget = attackHoopPosition - AttackDir * preferredRange * 0.85f;
            return;
        }

        if (contest > 0.7f)
        {
            PlayerCharacter openMate = FindOpenTeammate();
            if (openMate != null)
            {
                ballInteraction.Pass(openMate);
                currentTarget = transform.position;
                return;
            }
        }

        currentTarget = transform.position - AttackDir * 0.5f; // hafif geri çekil, pozisyon koru
    }

    float PreferredShootingRange()
    {
        if (player.data == null) return 6.5f;
        switch (player.data.signatureTrait)
        {
            case SignatureTrait.QuickRelease3PT: return 8.5f;
            case SignatureTrait.ClutchShooter: return 7.5f;
            case SignatureTrait.SkyHook:
            case SignatureTrait.PaintFootwork:
            case SignatureTrait.PostDominance: return 2.6f;
            default: return Mathf.Lerp(4.5f, 7.2f, player.data.shooting / 99f);
        }
    }

    PlayerCharacter FindOpenTeammate()
    {
        PlayerCharacter best = null;
        float bestContest = 0.6f;
        foreach (var mate in teammates)
        {
            if (mate == player) continue;
            PlayerBallInteraction mateBI = mate.GetComponent<PlayerBallInteraction>();
            float c = mateBI != null ? mateBI.GetContestFactor() : 1f;
            if (c < bestContest)
            {
                bestContest = c;
                best = mate;
            }
        }
        return best;
    }

    void DecideOffBall()
    {
        wantsSprint = false;
        cutTimer -= DecisionInterval;
        if (!isCutting && cutTimer <= 0f && Random.value < 0.05f)
        {
            isCutting = true;
            cutTimer = 1.2f;
        }
        else if (isCutting && cutTimer <= 0f)
        {
            isCutting = false;
            cutTimer = Random.Range(2f, 5f);
        }

        currentTarget = isCutting
            ? attackHoopPosition - AttackDir * 1.6f
            : OffSpotPosition();
        wantsSprint = isCutting;
    }

    void DecideDefense()
    {
        wantsSprint = true;
        PlayerCharacter mark = manMarkAssignment;
        if (mark == null)
        {
            currentTarget = defendHoopPosition + AttackDir * 2.5f;
            return;
        }

        int def = player.data != null ? player.data.defense : 70;
        float gap = Mathf.Lerp(1.9f, 0.7f, def / 99f);

        if (ball.holder == mark)
        {
            Vector3 toBasket = (defendHoopPosition - mark.transform.position).normalized;
            currentTarget = mark.transform.position + toBasket * gap;
        }
        else
        {
            Vector3 helpSpot = Vector3.Lerp(mark.transform.position, defendHoopPosition, 0.35f);
            currentTarget = helpSpot;
        }
    }

    Vector3 OffSpotPosition()
    {
        CourtPosition pos = player.data != null ? player.data.position : CourtPosition.SF;
        float outDist; float lateral;
        switch (pos)
        {
            case CourtPosition.PG: outDist = 7.5f; lateral = 0f; break;
            case CourtPosition.SG: outDist = 7.0f; lateral = 4.0f; break;
            case CourtPosition.SF: outDist = 7.0f; lateral = -4.0f; break;
            case CourtPosition.PF: outDist = 4.0f; lateral = 3.0f; break;
            default: outDist = 1.5f; lateral = 0f; break; // C
        }
        return attackHoopPosition - AttackDir * outDist + SideAxis * lateral;
    }
}
