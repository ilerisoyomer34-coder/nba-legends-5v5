using System.IO;
using UnityEditor;
using UnityEngine;

public static class PlayerRosterFactory
{
    const string OutDir = "Assets/Resources/PlayerData";

    struct Def
    {
        public string name; public int number; public CourtPosition pos; public Team team;
        public float height; public float weight;
        public int spd, sht, def, reb, ath;
        public SignatureTrait trait;

        public Def(string name, int number, CourtPosition pos, Team team, float height, float weight,
            int spd, int sht, int def, int reb, int ath, SignatureTrait trait)
        {
            this.name = name; this.number = number; this.pos = pos; this.team = team;
            this.height = height; this.weight = weight;
            this.spd = spd; this.sht = sht; this.def = def; this.reb = reb; this.ath = ath;
            this.trait = trait;
        }
    }

    static readonly Def[] Roster =
    {
        new Def("Michael Jordan", 23, CourtPosition.SG, Team.Red, 1.98f, 98f, 88, 92, 90, 75, 95, SignatureTrait.FadeawayMidrange),
        new Def("LeBron James", 6, CourtPosition.SF, Team.Red, 2.06f, 113f, 85, 84, 86, 88, 96, SignatureTrait.DriveAndKick),
        new Def("Kareem Abdul-Jabbar", 33, CourtPosition.C, Team.Red, 2.18f, 102f, 65, 88, 85, 90, 80, SignatureTrait.SkyHook),
        new Def("Wilt Chamberlain", 13, CourtPosition.C, Team.Red, 2.16f, 125f, 60, 70, 88, 99, 90, SignatureTrait.PostDominance),
        new Def("Oscar Robertson", 14, CourtPosition.PG, Team.Red, 1.96f, 95f, 80, 82, 78, 85, 78, SignatureTrait.AllAroundPlaymaker),

        new Def("Larry Bird", 33, CourtPosition.SF, Team.Blue, 2.06f, 100f, 70, 90, 78, 83, 72, SignatureTrait.ClutchShooter),
        new Def("Magic Johnson", 32, CourtPosition.PG, Team.Blue, 2.06f, 100f, 78, 75, 80, 82, 82, SignatureTrait.NoLookPasser),
        new Def("Kobe Bryant", 11, CourtPosition.SG, Team.Blue, 1.98f, 93f, 87, 93, 88, 78, 90, SignatureTrait.FootworkScorer),
        new Def("Hakeem Olajuwon", 34, CourtPosition.C, Team.Blue, 2.13f, 116f, 72, 75, 96, 90, 88, SignatureTrait.PaintFootwork),
        new Def("Stephen Curry", 3, CourtPosition.PG, Team.Blue, 1.91f, 84f, 90, 99, 65, 60, 80, SignatureTrait.QuickRelease3PT),
    };

    [MenuItem("NBA Legends/Generate Player Roster")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(OutDir))
            AssetDatabase.CreateFolder("Assets/Resources", "PlayerData");

        foreach (Def d in Roster)
        {
            var data = ScriptableObject.CreateInstance<PlayerData>();
            data.legendName = d.name;
            data.jerseyNumber = d.number;
            data.position = d.pos;
            data.team = d.team;
            data.heightMeters = d.height;
            data.weightKg = d.weight;
            data.speed = d.spd;
            data.shooting = d.sht;
            data.defense = d.def;
            data.rebounding = d.reb;
            data.athleticism = d.ath;
            data.signatureTrait = d.trait;

            string safeName = d.name.Replace(" ", "_").Replace(".", "").Replace("-", "_");
            string path = $"{OutDir}/{d.team}_{safeName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<PlayerData>(path);
            if (existing != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PlayerRosterFactory] {Roster.Length} oyuncu PlayerData asset'i oluşturuldu: {OutDir}");
    }
}
