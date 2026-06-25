using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum MatchState { PreGame, TipOff, Playing, FreeThrow, QuarterBreak, GameOver }

[RequireComponent(typeof(AudioSource))]
public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }

    [Header("Takımlar / Top")]
    public TeamManager teamRed;
    public TeamManager teamBlue;
    public Ball ball;
    public HoopScoreDetector hoopA;
    public HoopScoreDetector hoopB;
    public TeamManager teamAttackingHoopA;
    public TeamManager teamAttackingHoopB;

    [Header("Maç Ayarları")]
    public float quarterLengthSeconds = 300f;
    public float overtimeLengthSeconds = 180f;
    public int totalRegulationQuarters = 4;
    public float shotClockReset = 24f;

    public MatchState State { get; private set; } = MatchState.PreGame;
    public bool IsGameplayActive => State == MatchState.Playing;
    public int CurrentQuarter { get; private set; } = 1;
    public float QuarterTimeRemaining { get; private set; }
    public float ShotClockRemaining { get; private set; }

    public event Action<int, int> OnScoreChanged;
    public event Action<float> OnShotClockChanged;
    public event Action<float> OnQuarterTimeChanged;
    public event Action<int> OnQuarterChanged;
    public event Action<string> OnStatusMessage;
    public event Action OnGameOver;

    readonly Dictionary<PlayerCharacter, PlayerStatLine> stats = new Dictionary<PlayerCharacter, PlayerStatLine>();

    Team? lastPossessionTeam;
    AudioSource audioSource;
    AudioClip scoreChime;
    AudioClip buzzer;

    void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        scoreChime = ProceduralAudio.CreateScoreChime();
        buzzer = ProceduralAudio.CreateBuzzer();
    }

    void Start()
    {
        QuarterTimeRemaining = quarterLengthSeconds;
        ShotClockRemaining = shotClockReset;

        if (hoopA != null) hoopA.OnScore += () => HandleScore(true);
        if (hoopB != null) hoopB.OnScore += () => HandleScore(false);
        if (ball != null) ball.OnPickedUp += HandleBallPickedUp;

        StartCoroutine(PreGameSequence());
    }

    void Update()
    {
        if (State != MatchState.Playing) return;

        QuarterTimeRemaining -= Time.deltaTime;
        ShotClockRemaining -= Time.deltaTime;

        TrackPossessionForShotClock();

        if (ShotClockRemaining <= 0f) ShotClockViolation();
        if (QuarterTimeRemaining <= 0f) EndQuarter();

        OnShotClockChanged?.Invoke(Mathf.Max(0f, ShotClockRemaining));
        OnQuarterTimeChanged?.Invoke(Mathf.Max(0f, QuarterTimeRemaining));
    }

    void TrackPossessionForShotClock()
    {
        if (ball == null || ball.holder == null) return;
        Team t = ball.holder.Team;
        if (lastPossessionTeam == null || lastPossessionTeam.Value != t)
        {
            lastPossessionTeam = t;
            ShotClockRemaining = shotClockReset;
        }
    }

    IEnumerator PreGameSequence()
    {
        State = MatchState.PreGame;
        OnStatusMessage?.Invoke("LEGENDS RED vs LEGENDS BLUE");
        yield return new WaitForSeconds(1.5f);
        State = MatchState.TipOff;
        OnStatusMessage?.Invoke("TOP HAVADA! (TIP-OFF)");
        yield return new WaitForSeconds(1.5f);
        lastPossessionTeam = null;
        State = MatchState.Playing;
        OnStatusMessage?.Invoke("");
    }

    public PlayerStatLine GetStatLine(PlayerCharacter player)
    {
        if (player == null) return null;
        if (!stats.TryGetValue(player, out var line))
        {
            line = new PlayerStatLine { player = player };
            stats[player] = line;
        }
        return line;
    }

    public IEnumerable<PlayerStatLine> AllStatLines => stats.Values;

    public void RecordShotAttempt(PlayerCharacter shooter, bool isThree)
    {
        var line = GetStatLine(shooter);
        line.fga++;
        if (isThree) line.threePa++;
    }

    void HandleBallPickedUp(PlayerCharacter newHolder)
    {
        if (ball.shooter != null)
        {
            GetStatLine(newHolder).rebounds++;
            ball.shooter = null;
        }
    }

    void HandleScore(bool fromHoopA)
    {
        if (ball.shooter == null) return;

        TeamManager scoringTeam = fromHoopA ? teamAttackingHoopA : teamAttackingHoopB;
        TeamManager defendingTeam = scoringTeam == teamRed ? teamBlue : teamRed;
        int points = ball.shooterIsThree ? 3 : 2;

        scoringTeam.AddScore(points);
        var line = GetStatLine(ball.shooter);
        line.points += points;
        line.fgm++;
        if (ball.shooterIsThree) line.threePm++;

        if (ball.lastPasser != null && ball.lastPasser != ball.shooter)
            GetStatLine(ball.lastPasser).assists++;

        string shooterName = ball.shooter.data != null ? ball.shooter.data.legendName : ball.shooter.name;
        ball.shooter = null;

        OnScoreChanged?.Invoke(teamRed.TeamScore, teamBlue.TeamScore);
        audioSource.PlayOneShot(scoreChime);
        OnStatusMessage?.Invoke($"{(points == 3 ? "ÜÇLÜK!" : "SEPET!")} {shooterName}");

        StartCoroutine(InboundAfterScore(defendingTeam));
    }

    IEnumerator InboundAfterScore(TeamManager defendingTeam)
    {
        yield return new WaitForSeconds(1.3f);
        if (State == MatchState.GameOver || defendingTeam.players.Count == 0) yield break;
        ball.PickUp(defendingTeam.players[0]);
        ShotClockRemaining = shotClockReset;
        lastPossessionTeam = null;
    }

    void ShotClockViolation()
    {
        if (lastPossessionTeam == null) { ShotClockRemaining = shotClockReset; return; }
        OnStatusMessage?.Invoke("24 SANİYE İHLALİ");
        TeamManager otherTeam = lastPossessionTeam.Value == Team.Red ? teamBlue : teamRed;
        ball.MakeLoose();
        if (otherTeam.players.Count > 0) ball.PickUp(otherTeam.players[0]);
        ShotClockRemaining = shotClockReset;
        lastPossessionTeam = otherTeam.team;
    }

    public void HandleShootingFoul(PlayerCharacter shooter, PlayerCharacter defender, bool isThree)
    {
        if (State != MatchState.Playing) return;
        TeamManager defTeam = defender.Team == Team.Red ? teamRed : teamBlue;
        defTeam.AddTeamFoul();
        string defName = defender.data != null ? defender.data.legendName : defender.name;
        string shooterName = shooter.data != null ? shooter.data.legendName : shooter.name;
        OnStatusMessage?.Invoke($"FAUL! {defName} -> {shooterName} serbest atış kullanacak");
        StartCoroutine(ResolveFreeThrows(shooter, isThree ? 3 : 2, defTeam));
    }

    IEnumerator ResolveFreeThrows(PlayerCharacter shooter, int attempts, TeamManager defendingTeam)
    {
        State = MatchState.FreeThrow;
        ball.MakeLoose();

        var line = GetStatLine(shooter);
        int shooting = shooter.data != null ? shooter.data.shooting : 70;
        float ftChance = Mathf.Lerp(0.55f, 0.93f, shooting / 99f);
        TeamManager scoringTeam = shooter.Team == Team.Red ? teamRed : teamBlue;

        for (int i = 0; i < attempts; i++)
        {
            yield return new WaitForSeconds(0.9f);
            line.fta++;
            bool make = UnityEngine.Random.value < ftChance;
            if (make)
            {
                line.ftm++;
                line.points++;
                scoringTeam.AddScore(1);
                audioSource.PlayOneShot(scoreChime);
                OnStatusMessage?.Invoke($"SERBEST ATIŞ İYİ ({i + 1}/{attempts})");
            }
            else
            {
                OnStatusMessage?.Invoke($"SERBEST ATIŞ KAÇTI ({i + 1}/{attempts})");
            }
            OnScoreChanged?.Invoke(teamRed.TeamScore, teamBlue.TeamScore);
        }

        yield return new WaitForSeconds(0.6f);
        if (defendingTeam.players.Count > 0) ball.PickUp(defendingTeam.players[0]);
        ShotClockRemaining = shotClockReset;
        lastPossessionTeam = null;
        State = MatchState.Playing;
    }

    void EndQuarter()
    {
        teamRed.ResetQuarterFouls();
        teamBlue.ResetQuarterFouls();
        CurrentQuarter++;

        if (CurrentQuarter > totalRegulationQuarters)
        {
            if (teamRed.TeamScore != teamBlue.TeamScore)
            {
                GameOver();
                return;
            }
            QuarterTimeRemaining = overtimeLengthSeconds;
            StartCoroutine(BreakThenResume("UZATMA!", 3f));
            return;
        }

        QuarterTimeRemaining = quarterLengthSeconds;
        bool half = CurrentQuarter == totalRegulationQuarters / 2 + 1;
        StartCoroutine(BreakThenResume(half ? "DEVRE ARASI" : $"{CurrentQuarter}. ÇEYREK", half ? 5f : 3f));
    }

    IEnumerator BreakThenResume(string message, float breakSeconds)
    {
        State = MatchState.QuarterBreak;
        OnStatusMessage?.Invoke(message);
        OnQuarterChanged?.Invoke(CurrentQuarter);
        audioSource.PlayOneShot(buzzer);

        ball.MakeLoose();
        Vector3 center = Vector3.Lerp(teamRed.attackHoopPosition, teamRed.defendHoopPosition, 0.5f);
        ball.transform.position = center + Vector3.up * 1.2f;

        yield return new WaitForSeconds(breakSeconds);

        ShotClockRemaining = shotClockReset;
        lastPossessionTeam = null;
        State = MatchState.Playing;
        OnStatusMessage?.Invoke("");
    }

    void GameOver()
    {
        State = MatchState.GameOver;
        audioSource.PlayOneShot(buzzer);
        string winner = teamRed.TeamScore > teamBlue.TeamScore ? "LEGENDS RED"
            : teamBlue.TeamScore > teamRed.TeamScore ? "LEGENDS BLUE" : "BERABERLİK";
        OnStatusMessage?.Invoke($"MAÇ BİTTİ - Kazanan: {winner}");
        OnGameOver?.Invoke();
    }

    public PlayerStatLine GetMvp()
    {
        PlayerStatLine best = null;
        float bestScore = float.MinValue;
        foreach (var line in stats.Values)
        {
            float score = line.points + line.rebounds * 1.2f + line.assists * 1.5f + line.steals * 2f + line.blocks * 2f;
            if (score > bestScore) { bestScore = score; best = line; }
        }
        return best;
    }
}
