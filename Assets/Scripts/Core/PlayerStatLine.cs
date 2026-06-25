public class PlayerStatLine
{
    public PlayerCharacter player;
    public int points;
    public int rebounds;
    public int assists;
    public int steals;
    public int blocks;
    public int fga, fgm;
    public int threePa, threePm;
    public int ftm, fta;

    public float FieldGoalPct => fga > 0 ? (float)fgm / fga * 100f : 0f;
}
