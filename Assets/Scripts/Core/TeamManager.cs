using System;
using System.Collections.Generic;
using UnityEngine;

public class TeamManager : MonoBehaviour
{
    public Team team;
    public bool isUserControlled;
    public List<PlayerCharacter> players = new List<PlayerCharacter>(5);
    public TeamManager opposingTeam;
    public Ball ball;
    public Vector3 attackHoopPosition;
    public Vector3 defendHoopPosition;

    public event Action<PlayerCharacter> OnControlledPlayerChanged;

    int controlledIndex = 0;

    public int TeamFoulsThisQuarter { get; private set; }
    public int TeamScore { get; private set; }

    void Start()
    {
        WireRoster();
        if (isUserControlled)
            SetControlledPlayer(0);
        else
            SetAllAI();
    }

    void Update()
    {
        if (isUserControlled && Input.GetKeyDown(KeyCode.Tab))
        {
            int next = (controlledIndex + 1) % players.Count;
            SetControlledPlayer(next);
        }
    }

    void WireRoster()
    {
        for (int i = 0; i < players.Count; i++)
        {
            PlayerCharacter pc = players[i];
            var ai = pc.GetComponent<PlayerAI>();
            var input = pc.GetComponent<PlayerInputController>();

            if (ai != null)
            {
                ai.ball = ball;
                ai.attackHoopPosition = attackHoopPosition;
                ai.defendHoopPosition = defendHoopPosition;
                ai.teammates = players;
                if (opposingTeam != null)
                {
                    ai.opponents = opposingTeam.players;
                    if (i < opposingTeam.players.Count)
                        ai.manMarkAssignment = opposingTeam.players[i];
                }
            }

            if (input != null)
            {
                input.targetHoopPosition = attackHoopPosition;
                input.teammates = players;
            }

            var bi = pc.GetComponent<PlayerBallInteraction>();
            if (bi != null) bi.ball = ball;
        }
    }

    public void SetAllAI()
    {
        foreach (var pc in players)
        {
            pc.isHumanControlled = false;
            var ai = pc.GetComponent<PlayerAI>();
            var input = pc.GetComponent<PlayerInputController>();
            if (ai != null) ai.enabled = true;
            if (input != null) input.enabled = false;
        }
    }

    public void SetControlledPlayer(int index)
    {
        if (players.Count == 0) return;
        controlledIndex = ((index % players.Count) + players.Count) % players.Count;

        for (int i = 0; i < players.Count; i++)
        {
            PlayerCharacter pc = players[i];
            bool isControlled = i == controlledIndex;
            pc.isHumanControlled = isControlled;

            var ai = pc.GetComponent<PlayerAI>();
            var input = pc.GetComponent<PlayerInputController>();
            if (ai != null) ai.enabled = !isControlled;
            if (input != null) input.enabled = isControlled;

            var nameplate = pc.GetComponentInChildren<PlayerNameplate>();
            if (nameplate != null) nameplate.SetHighlighted(isControlled);
        }

        OnControlledPlayerChanged?.Invoke(players[controlledIndex]);
    }

    public PlayerCharacter ControlledPlayer => players.Count > 0 ? players[controlledIndex] : null;

    public void AddTeamFoul() => TeamFoulsThisQuarter++;
    public void ResetQuarterFouls() => TeamFoulsThisQuarter = 0;
    public void AddScore(int points) => TeamScore += points;
    public void ResetScore() => TeamScore = 0;
}
