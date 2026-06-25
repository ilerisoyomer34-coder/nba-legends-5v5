using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class NBASceneBuilder
{
    const string HoopAssetPath = "Assets/Models/Hoop.fbx";
    const string BallAssetPath = "Assets/Models/Ball.fbx";
    const string CourtAssetPath = "Assets/Models/Court.fbx";
    const string StadiumAssetPath = "Assets/Models/Stadium.fbx";
    const string PlayerAssetPath = "Assets/Models/Player.fbx";
    const string ScenePath = "Assets/Scenes/Game.unity";

    const float BasketAY = 0.085f - 0.2286f;
    const float CourtLength = 28.65f;
    const float BaselineAY = BasketAY + 1.2f;
    const float BaselineBY = BaselineAY - CourtLength;
    const float BasketBY = BaselineBY + 1.2f;

    const float PlayerHeightRef = 2.00f;

    static readonly Color RedJersey = new Color(0.75f, 0.08f, 0.08f);
    static readonly Color RedShorts = new Color(0.45f, 0.05f, 0.05f);
    static readonly Color BlueJersey = new Color(0.10f, 0.30f, 0.75f);
    static readonly Color BlueShorts = new Color(0.05f, 0.15f, 0.45f);

    [MenuItem("NBA Legends/Build Complete Scene")]
    public static void BuildCompleteScene()
    {
        PlayerRosterFactory.Generate();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject hoopAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HoopAssetPath);
        GameObject ballAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BallAssetPath);
        GameObject courtAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CourtAssetPath);
        GameObject stadiumAsset = AssetDatabase.LoadAssetAtPath<GameObject>(StadiumAssetPath);
        GameObject playerAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerAssetPath);

        if (hoopAsset == null || ballAsset == null || courtAsset == null || stadiumAsset == null || playerAsset == null)
        {
            Debug.LogError("[NBASceneBuilder] Model dosyaları bulunamadı. Önce blender_scripts/run_all_blender.sh (+05_create_player.py) çalıştırılmalı.");
            return;
        }

        GameObject courtInstance = (GameObject)PrefabUtility.InstantiatePrefab(courtAsset);
        courtInstance.name = "Court";
        SetupCourtColliders(courtInstance);

        GameObject stadiumInstance = (GameObject)PrefabUtility.InstantiatePrefab(stadiumAsset);
        stadiumInstance.name = "Stadium";
        SetupStadiumColliders(stadiumInstance);

        // ── Hoop A (yakın uç) ──
        GameObject hoopAInstance = (GameObject)PrefabUtility.InstantiatePrefab(hoopAsset);
        hoopAInstance.name = "HoopA";
        Transform hoopARoot = TransformUtil.FindDeepChild(hoopAInstance.transform, "Hoop_Root") ?? hoopAInstance.transform;
        SetupHoopColliders(hoopARoot);
        Transform rimA = TransformUtil.FindDeepChild(hoopARoot, "Rim");
        Vector3 rimAPos = rimA != null ? rimA.position : new Vector3(0f, CourtConstants.RimHeight, -BasketAY);

        // ── Hoop B (uzak uç, 180° ayna) ──
        GameObject hoopBInstance = (GameObject)PrefabUtility.InstantiatePrefab(hoopAsset);
        hoopBInstance.name = "HoopB";
        hoopBInstance.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        Transform hoopBRoot = TransformUtil.FindDeepChild(hoopBInstance.transform, "Hoop_Root") ?? hoopBInstance.transform;
        Transform rimBRaw = TransformUtil.FindDeepChild(hoopBRoot, "Rim");
        Vector3 rimBMeasured = rimBRaw != null ? rimBRaw.position : new Vector3(0f, CourtConstants.RimHeight, BasketAY);
        Vector3 rimBTarget = new Vector3(0f, rimAPos.y, -BasketBY);
        hoopBInstance.transform.position += rimBTarget - rimBMeasured;
        SetupHoopColliders(hoopBRoot);
        Transform rimB = TransformUtil.FindDeepChild(hoopBRoot, "Rim");
        Vector3 rimBPos = rimB != null ? rimB.position : rimBTarget;

        // ── Top ──
        GameObject ballInstance = (GameObject)PrefabUtility.InstantiatePrefab(ballAsset);
        ballInstance.name = "Ball";
        ballInstance.tag = "Ball";
        Vector3 courtCenter = Vector3.Lerp(rimAPos, rimBPos, 0.5f);
        ballInstance.transform.position = new Vector3(0f, 1.3f, courtCenter.z);

        Rigidbody ballRb = ballInstance.AddComponent<Rigidbody>();
        ballRb.mass = 0.62f;
        SphereCollider ballCol = ballInstance.AddComponent<SphereCollider>();
        ballCol.radius = 0.1213f;
        ballCol.material = CreateBouncyPhysicsMaterial();

        Ball ball = ballInstance.AddComponent<Ball>();
        ball.hoopAPosition = rimAPos;
        ball.hoopBPosition = rimBPos;

        // ── Skor tetikleyicileri ──
        HoopScoreDetector detectorA = hoopARoot.gameObject.AddComponent<HoopScoreDetector>();
        hoopARoot.gameObject.tag = "Hoop";
        SetupScoreTrigger(hoopARoot, "ScoreTrigger_Top", true);
        SetupScoreTrigger(hoopARoot, "ScoreTrigger_Bottom", false);
        SetupNetCloth(hoopARoot, ballCol);

        HoopScoreDetector detectorB = hoopBRoot.gameObject.AddComponent<HoopScoreDetector>();
        hoopBRoot.gameObject.tag = "Hoop";
        SetupScoreTrigger(hoopBRoot, "ScoreTrigger_Top", true);
        SetupScoreTrigger(hoopBRoot, "ScoreTrigger_Bottom", false);
        SetupNetCloth(hoopBRoot, ballCol);

        SetupLight();

        // ── Takım Red: HoopB'ye hücum eder, HoopA'yı savunur ──
        // ── Takım Blue: HoopA'ye hücum eder, HoopB'yi savunur ──
        List<PlayerCharacter> redPlayers = BuildTeamRoster(Team.Red, playerAsset, rimBPos, rimAPos);
        List<PlayerCharacter> bluePlayers = BuildTeamRoster(Team.Blue, playerAsset, rimAPos, rimBPos);

        TeamManager teamRed = CreateTeamManager("TeamManager_Red", Team.Red, true, redPlayers, ball, rimBPos, rimAPos);
        TeamManager teamBlue = CreateTeamManager("TeamManager_Blue", Team.Blue, false, bluePlayers, ball, rimAPos, rimBPos);
        teamRed.opposingTeam = teamBlue;
        teamBlue.opposingTeam = teamRed;

        // Açılış: topu serbest bırak (tip-off scramble emergent olarak Playing'de başlar)
        ball.state = BallState.Loose;

        GameObject mmGO = new GameObject("MatchManager");
        MatchManager matchManager = mmGO.AddComponent<MatchManager>();
        matchManager.teamRed = teamRed;
        matchManager.teamBlue = teamBlue;
        matchManager.ball = ball;
        matchManager.hoopA = detectorA;
        matchManager.hoopB = detectorB;
        matchManager.teamAttackingHoopA = teamBlue;
        matchManager.teamAttackingHoopB = teamRed;

        Camera cam = SetupCamera(ball.transform, teamRed);

        HUDController hud = SetupUI(teamRed, teamBlue);

        EnsureScenesDirectory();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[NBASceneBuilder] Sahne oluşturuldu ve kaydedildi: " + ScenePath);
    }

    static List<PlayerCharacter> BuildTeamRoster(Team team, GameObject playerAsset, Vector3 attackHoopPos, Vector3 defendHoopPos)
    {
        PlayerData[] allData = Resources.LoadAll<PlayerData>("PlayerData");
        List<PlayerData> teamData = allData.Where(d => d.team == team).OrderBy(d => d.position).ToList();

        Vector3 attackDir = (attackHoopPos - defendHoopPos).normalized;
        Vector3 sideAxis = Vector3.Cross(Vector3.up, attackDir).normalized;
        Color jersey = team == Team.Red ? RedJersey : BlueJersey;
        Color shorts = team == Team.Red ? RedShorts : BlueShorts;

        var result = new List<PlayerCharacter>();
        for (int i = 0; i < teamData.Count; i++)
        {
            PlayerData data = teamData[i];
            Vector3 spawnPos = defendHoopPos + attackDir * (5f + i * 2.2f) + sideAxis * ((i % 2 == 0 ? 1f : -1f) * (1.5f + i * 0.6f));
            PlayerCharacter pc = CreatePlayer(data, playerAsset, spawnPos, attackDir, jersey, shorts);
            result.Add(pc);
        }
        return result;
    }

    static PlayerCharacter CreatePlayer(PlayerData data, GameObject playerAsset, Vector3 position, Vector3 facing, Color jerseyColor, Color shortsColor)
    {
        float scale = data.heightMeters / PlayerHeightRef;

        GameObject root = new GameObject($"Player_{data.legendName.Replace(" ", "_")}");
        root.transform.position = position;
        if (facing.sqrMagnitude > 0.0001f)
            root.transform.rotation = Quaternion.LookRotation(facing.normalized, Vector3.up);

        CharacterController controller = root.AddComponent<CharacterController>();
        controller.height = 1.85f * scale;
        controller.radius = 0.30f * scale;
        controller.center = new Vector3(0f, controller.height / 2f, 0f);

        PlayerCharacter pc = root.AddComponent<PlayerCharacter>();
        pc.data = data;

        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(playerAsset);
        visual.name = "Visual";
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale = Vector3.one * scale;

        PlayerVisualRig rig = visual.AddComponent<PlayerVisualRig>();
        rig.Resolve();
        rig.ApplyTeamColors(jerseyColor, shortsColor);
        pc.handAnchor = rig.ballAnchor;

        GameObject nameplateGO = new GameObject("NameplateAnchor");
        nameplateGO.transform.SetParent(root.transform, false);
        PlayerNameplate nameplate = nameplateGO.AddComponent<PlayerNameplate>();
        Color teamColor = jerseyColor;
        nameplate.Build(rig.headTop, $"#{data.jerseyNumber} {data.legendName}", teamColor);

        root.AddComponent<ProceduralPlayerAnimator>();
        root.AddComponent<PlayerBallInteraction>();
        root.AddComponent<PlayerAI>();
        var input = root.AddComponent<PlayerInputController>();
        input.enabled = false;

        return pc;
    }

    static TeamManager CreateTeamManager(string goName, Team team, bool userControlled, List<PlayerCharacter> players, Ball ball, Vector3 attackPos, Vector3 defendPos)
    {
        GameObject go = new GameObject(goName);
        TeamManager tm = go.AddComponent<TeamManager>();
        tm.team = team;
        tm.isUserControlled = userControlled;
        tm.players = players;
        tm.ball = ball;
        tm.attackHoopPosition = attackPos;
        tm.defendHoopPosition = defendPos;
        return tm;
    }

    static void SetupCourtColliders(GameObject courtInstance)
    {
        Transform floor = TransformUtil.FindDeepChild(courtInstance.transform, "Floor");
        if (floor != null) floor.gameObject.AddComponent<MeshCollider>();
    }

    static List<Transform> GetAllDescendants(Transform root)
    {
        var result = new List<Transform>();
        foreach (Transform child in root)
        {
            result.Add(child);
            result.AddRange(GetAllDescendants(child));
        }
        return result;
    }

    static void SetupStadiumColliders(GameObject stadiumInstance)
    {
        foreach (Transform t in GetAllDescendants(stadiumInstance.transform))
        {
            bool isPhysicalBoundary = t.name.Contains("_Row") || t.name.StartsWith("AdBoard_");
            if (isPhysicalBoundary && t.GetComponent<MeshFilter>() != null && t.GetComponent<Collider>() == null)
                t.gameObject.AddComponent<MeshCollider>();
        }
    }

    static void SetupHoopColliders(Transform hoopRoot)
    {
        foreach (string name in new[] { "Backboard", "Pole", "Arm", "Rim" })
        {
            Transform t = TransformUtil.FindDeepChild(hoopRoot, name);
            if (t != null) t.gameObject.AddComponent<MeshCollider>();
        }
    }

    static PhysicsMaterial CreateBouncyPhysicsMaterial()
    {
        var mat = new PhysicsMaterial("BallPhysics");
        mat.bounciness = 0.65f;
        mat.dynamicFriction = 0.4f;
        mat.staticFriction = 0.4f;
        mat.bounceCombine = PhysicsMaterialCombine.Maximum;
        return mat;
    }

    static void SetupScoreTrigger(Transform hoopRoot, string emptyName, bool isTop)
    {
        Transform t = TransformUtil.FindDeepChild(hoopRoot, emptyName);
        if (t == null) return;

        SphereCollider col = t.gameObject.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.22f;
        t.gameObject.tag = "ScoreTrigger";

        ScoreTriggerRelay relay = t.gameObject.AddComponent<ScoreTriggerRelay>();
        relay.isTopTrigger = isTop;
    }

    static void SetupNetCloth(Transform hoopRoot, SphereCollider ballCollider)
    {
        Transform net = TransformUtil.FindDeepChild(hoopRoot, "Net");
        if (net == null) return;

        MeshFilter mf = net.GetComponent<MeshFilter>();
        MeshRenderer mr = net.GetComponent<MeshRenderer>();
        if (mf == null || mr == null) return;

        Mesh netMesh = mf.sharedMesh;
        Material netMat = mr.sharedMaterial;
        Object.DestroyImmediate(mf);
        Object.DestroyImmediate(mr);

        SkinnedMeshRenderer smr = net.gameObject.AddComponent<SkinnedMeshRenderer>();
        smr.sharedMesh = netMesh;
        smr.sharedMaterial = netMat;

        Cloth cloth = net.gameObject.AddComponent<Cloth>();
        Vector3[] verts = netMesh.vertices;
        float maxY = verts.Length > 0 ? verts.Max(v => v.y) : 0f;
        var coeffs = new ClothSkinningCoefficient[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            coeffs[i] = new ClothSkinningCoefficient
            {
                maxDistance = verts[i].y >= maxY - 0.01f ? 0f : 0.18f,
                collisionSphereDistance = 0f
            };
        }
        cloth.coefficients = coeffs;
        cloth.stretchingStiffness = 0.85f;
        cloth.bendingStiffness = 0.4f;
        cloth.damping = 0.4f;
        cloth.useGravity = true;

        if (ballCollider != null)
            cloth.sphereColliders = new[] { new ClothSphereColliderPair(ballCollider) };
    }

    static void SetupLight()
    {
        GameObject lightGO = new GameObject("Directional Light");
        Light light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;
        lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    static Camera SetupCamera(Transform ballTransform, TeamManager userTeam)
    {
        GameObject camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        Camera cam = camGO.AddComponent<Camera>();
        camGO.AddComponent<AudioListener>();
        cam.fieldOfView = 60f;

        CameraRig rig = camGO.AddComponent<CameraRig>();
        rig.ball = ballTransform;
        rig.userTeam = userTeam;

        camGO.transform.position = new Vector3(rig.sideDistance, rig.height, ballTransform.position.z);
        return cam;
    }

    static HUDController SetupUI(TeamManager teamRed, TeamManager teamBlue)
    {
        GameObject esGO = new GameObject("EventSystem");
        esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
        esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        canvasGO.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Text redScore = CreateText(canvasGO.transform, "RedScore", font, "0", 44, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-90f, -20f), new Vector2(120f, 60f), TextAnchor.MiddleCenter, RedJersey);
        Text blueScore = CreateText(canvasGO.transform, "BlueScore", font, "0", 44, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(90f, -20f), new Vector2(120f, 60f), TextAnchor.MiddleCenter, BlueJersey);
        Text quarterText = CreateText(canvasGO.transform, "Quarter", font, "Q1", 28, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(100f, 40f), TextAnchor.MiddleCenter, Color.white);
        Text gameClock = CreateText(canvasGO.transform, "GameClock", font, "05:00", 30, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(160f, 40f), TextAnchor.MiddleCenter, Color.white);
        Text shotClock = CreateText(canvasGO.transform, "ShotClock", font, "24", 34, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(100f, 40f), TextAnchor.MiddleCenter, Color.white);
        Text redFouls = CreateText(canvasGO.transform, "RedFouls", font, "FAUL: 0", 20, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(160f, 30f), TextAnchor.UpperLeft, RedJersey);
        Text blueFouls = CreateText(canvasGO.transform, "BlueFouls", font, "FAUL: 0", 20, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(160f, 30f), TextAnchor.UpperRight, BlueJersey);
        Text controlledText = CreateText(canvasGO.transform, "ControlledPlayer", font, "", 24, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 70f), new Vector2(420f, 36f), TextAnchor.LowerLeft, Color.yellow);
        Text statusText = CreateText(canvasGO.transform, "Status", font, "", 36, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(800f, 60f), TextAnchor.MiddleCenter, Color.white);

        GameObject chargeBarBG = new GameObject("ChargeBarBG");
        chargeBarBG.transform.SetParent(canvasGO.transform, false);
        RectTransform chargeBgRect = chargeBarBG.AddComponent<RectTransform>();
        chargeBgRect.anchorMin = new Vector2(0.5f, 0f);
        chargeBgRect.anchorMax = new Vector2(0.5f, 0f);
        chargeBgRect.anchoredPosition = new Vector2(0f, 30f);
        chargeBgRect.sizeDelta = new Vector2(220f, 18f);
        Image chargeBg = chargeBarBG.AddComponent<Image>();
        chargeBg.color = new Color(0f, 0f, 0f, 0.5f);

        GameObject chargeBarFillGO = new GameObject("ChargeBarFill");
        chargeBarFillGO.transform.SetParent(chargeBarBG.transform, false);
        RectTransform fillRect = chargeBarFillGO.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image chargeFill = chargeBarFillGO.AddComponent<Image>();
        chargeFill.color = new Color(1f, 0.85f, 0.1f);
        chargeFill.type = Image.Type.Filled;
        chargeFill.fillMethod = Image.FillMethod.Horizontal;

        GameObject panelGO = new GameObject("GameOverPanel");
        panelGO.transform.SetParent(canvasGO.transform, false);
        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        Image panelImg = panelGO.AddComponent<Image>();
        panelImg.color = new Color(0f, 0f, 0f, 0.85f);
        panelGO.SetActive(false);

        Text titleText = CreateText(panelGO.transform, "Title", font, "MAÇ BİTTİ", 40, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(600f, 100f), TextAnchor.UpperCenter, Color.white);
        Text statsText = CreateText(panelGO.transform, "Stats", font, "", 20, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(900f, 400f), TextAnchor.UpperLeft, Color.white);

        GameObject hudGO = new GameObject("HUDController");
        HUDController hud = hudGO.AddComponent<HUDController>();
        hud.redScoreText = redScore;
        hud.blueScoreText = blueScore;
        hud.quarterText = quarterText;
        hud.gameClockText = gameClock;
        hud.shotClockText = shotClock;
        hud.redFoulsText = redFouls;
        hud.blueFoulsText = blueFouls;
        hud.controlledPlayerText = controlledText;
        hud.statusText = statusText;
        hud.chargeBarFill = chargeFill;
        hud.gameOverPanel = panelGO;
        hud.gameOverTitleText = titleText;
        hud.gameOverStatsText = statsText;
        hud.userTeam = teamRed;
        hud.teamRed = teamRed;
        hud.teamBlue = teamBlue;

        return hud;
    }

    static Text CreateText(Transform parent, string name, Font font, string content, int fontSize,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, TextAnchor alignment, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
        Text text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.text = content;
        text.color = color;
        text.alignment = alignment;
        return text;
    }

    static void EnsureScenesDirectory()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
    }
}
