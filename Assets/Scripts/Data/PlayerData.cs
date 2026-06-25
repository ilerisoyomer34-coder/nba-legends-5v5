using UnityEngine;

public enum CourtPosition { PG, SG, SF, PF, C }

public enum SignatureTrait
{
    None,
    FadeawayMidrange,   // Jordan
    DriveAndKick,       // LeBron
    SkyHook,            // Kareem
    PostDominance,      // Wilt
    AllAroundPlaymaker, // Oscar Robertson
    ClutchShooter,      // Bird
    NoLookPasser,       // Magic
    FootworkScorer,     // Kobe
    PaintFootwork,      // Hakeem
    QuickRelease3PT     // Curry
}

[CreateAssetMenu(fileName = "PlayerData", menuName = "NBA Legends/Player Data")]
public class PlayerData : ScriptableObject
{
    [Header("Kimlik")]
    public string legendName = "Player";
    public int jerseyNumber;
    public CourtPosition position;
    public Team team;

    [Header("Fiziksel")]
    public float heightMeters = 2.00f;
    public float weightKg = 95f;

    [Header("Öznitelikler (1-99)")]
    [Range(1, 99)] public int speed = 75;
    [Range(1, 99)] public int shooting = 75;
    [Range(1, 99)] public int defense = 75;
    [Range(1, 99)] public int rebounding = 75;
    [Range(1, 99)] public int athleticism = 75;

    public SignatureTrait signatureTrait;

    public float Overall => (speed + shooting + defense + rebounding + athleticism) / 5f;
}
