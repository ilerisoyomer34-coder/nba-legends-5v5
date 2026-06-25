using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class HUDController : MonoBehaviour
{
    [Header("Skor / Saat")]
    public Text redScoreText;
    public Text blueScoreText;
    public Text quarterText;
    public Text gameClockText;
    public Text shotClockText;
    public Text redFoulsText;
    public Text blueFoulsText;
    public Text statusText;
    public Text controlledPlayerText;
    public Image chargeBarFill;

    [Header("Maç Sonu")]
    public GameObject gameOverPanel;
    public Text gameOverTitleText;
    public Text gameOverStatsText;

    public TeamManager userTeam;
    public TeamManager teamRed;
    public TeamManager teamBlue;

    PlayerInputController controlledInput;
    PlayerBallInteraction controlledBallInteraction;

    void Start()
    {
        var mm = MatchManager.Instance;
        if (mm != null)
        {
            mm.OnScoreChanged += UpdateScore;
            mm.OnShotClockChanged += UpdateShotClock;
            mm.OnQuarterTimeChanged += UpdateGameClock;
            mm.OnQuarterChanged += UpdateQuarter;
            mm.OnStatusMessage += UpdateStatus;
            mm.OnGameOver += ShowGameOver;
            UpdateQuarter(mm.CurrentQuarter);
        }

        if (userTeam != null)
        {
            userTeam.OnControlledPlayerChanged += HandleControlledPlayerChanged;
            if (userTeam.ControlledPlayer != null)
                HandleControlledPlayerChanged(userTeam.ControlledPlayer);
        }

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        UpdateScore(0, 0);
    }

    void HandleControlledPlayerChanged(PlayerCharacter pc)
    {
        controlledInput = pc.GetComponent<PlayerInputController>();
        controlledBallInteraction = pc.GetComponent<PlayerBallInteraction>();
        if (controlledPlayerText != null && pc.data != null)
            controlledPlayerText.text = $"#{pc.data.jerseyNumber} {pc.data.legendName}";
    }

    void Update()
    {
        if (redFoulsText != null && teamRed != null)
            redFoulsText.text = $"FAUL: {teamRed.TeamFoulsThisQuarter}";
        if (blueFoulsText != null && teamBlue != null)
            blueFoulsText.text = $"FAUL: {teamBlue.TeamFoulsThisQuarter}";

        if (chargeBarFill != null)
            chargeBarFill.fillAmount = controlledInput != null ? controlledInput.CurrentCharge01 : 0f;
    }

    void UpdateScore(int red, int blue)
    {
        if (redScoreText != null) redScoreText.text = red.ToString();
        if (blueScoreText != null) blueScoreText.text = blue.ToString();
    }

    void UpdateShotClock(float t)
    {
        if (shotClockText == null) return;
        shotClockText.text = Mathf.CeilToInt(t).ToString();
        shotClockText.color = t <= 5f ? Color.red : Color.white;
    }

    void UpdateGameClock(float t)
    {
        if (gameClockText == null) return;
        int minutes = Mathf.FloorToInt(t / 60f);
        int seconds = Mathf.FloorToInt(t % 60f);
        gameClockText.text = $"{minutes:00}:{seconds:00}";
    }

    void UpdateQuarter(int q)
    {
        if (quarterText == null) return;
        quarterText.text = q <= (MatchManager.Instance != null ? MatchManager.Instance.totalRegulationQuarters : 4)
            ? $"Q{q}" : $"OT{q - (MatchManager.Instance != null ? MatchManager.Instance.totalRegulationQuarters : 4)}";
    }

    void UpdateStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }

    void ShowGameOver()
    {
        if (gameOverPanel == null) return;
        gameOverPanel.SetActive(true);

        var mm = MatchManager.Instance;
        if (gameOverTitleText != null)
            gameOverTitleText.text = $"MAÇ BİTTİ\n{teamRed.TeamScore} - {teamBlue.TeamScore}";

        if (gameOverStatsText != null && mm != null)
        {
            var lines = mm.AllStatLines
                .OrderByDescending(l => l.points)
                .Select(l => $"#{l.player.data.jerseyNumber} {l.player.data.legendName,-22} " +
                              $"{l.points,3} PTS  {l.rebounds,2} REB  {l.assists,2} AST  FG {l.fgm}/{l.fga}  3P {l.threePm}/{l.threePa}");

            var mvp = mm.GetMvp();
            string mvpLine = mvp != null ? $"MVP: #{mvp.player.data.jerseyNumber} {mvp.player.data.legendName}\n\n" : "";
            gameOverStatsText.text = mvpLine + string.Join("\n", lines);
        }
    }
}
