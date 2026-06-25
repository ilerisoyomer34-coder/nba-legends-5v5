using UnityEngine;

/// <summary>
/// 05_create_player.py'den export edilen Player.fbx hiyerarşisindeki parçaları
/// isimden bulup diğer sistemlerin (animasyon, top tutma, takım rengi) kullanımına açar.
/// </summary>
public class PlayerVisualRig : MonoBehaviour
{
    [HideInInspector] public Transform ballAnchor;
    [HideInInspector] public Transform headTop;

    [HideInInspector] public Transform head;
    [HideInInspector] public Transform neck;
    [HideInInspector] public Transform torsoChest;
    [HideInInspector] public Transform torsoWaist;
    [HideInInspector] public Transform pelvis;

    [HideInInspector] public Transform upperArmL, upperArmR;
    [HideInInspector] public Transform lowerArmL, lowerArmR;
    [HideInInspector] public Transform handL, handR;

    [HideInInspector] public Transform upperLegL, upperLegR;
    [HideInInspector] public Transform lowerLegL, lowerLegR;
    [HideInInspector] public Transform footL, footR;

    Renderer[] jerseyRenderers;
    Renderer[] shortsRenderers;

    void Awake()
    {
        Resolve();
    }

    public void Resolve()
    {
        Transform root = transform;
        ballAnchor = TransformUtil.FindDeepChild(root, "BallAnchor");
        headTop = TransformUtil.FindDeepChild(root, "HeadTop");

        head = TransformUtil.FindDeepChild(root, "Head");
        neck = TransformUtil.FindDeepChild(root, "Neck");
        torsoChest = TransformUtil.FindDeepChild(root, "Torso_Chest");
        torsoWaist = TransformUtil.FindDeepChild(root, "Torso_Waist");
        pelvis = TransformUtil.FindDeepChild(root, "Pelvis");

        upperArmL = TransformUtil.FindDeepChild(root, "UpperArm_L");
        upperArmR = TransformUtil.FindDeepChild(root, "UpperArm_R");
        lowerArmL = TransformUtil.FindDeepChild(root, "LowerArm_L");
        lowerArmR = TransformUtil.FindDeepChild(root, "LowerArm_R");
        handL = TransformUtil.FindDeepChild(root, "Hand_L");
        handR = TransformUtil.FindDeepChild(root, "Hand_R");

        upperLegL = TransformUtil.FindDeepChild(root, "UpperLeg_L");
        upperLegR = TransformUtil.FindDeepChild(root, "UpperLeg_R");
        lowerLegL = TransformUtil.FindDeepChild(root, "LowerLeg_L");
        lowerLegR = TransformUtil.FindDeepChild(root, "LowerLeg_R");
        footL = TransformUtil.FindDeepChild(root, "Foot_L");
        footR = TransformUtil.FindDeepChild(root, "Foot_R");

        jerseyRenderers = GetRenderers("Torso_Chest", "UpperArm_L", "UpperArm_R");
        shortsRenderers = GetRenderers("Pelvis", "Torso_Waist", "UpperLeg_L", "UpperLeg_R");
    }

    Renderer[] GetRenderers(params string[] names)
    {
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (string n in names)
        {
            Transform t = TransformUtil.FindDeepChild(transform, n);
            Renderer r = t != null ? t.GetComponent<Renderer>() : null;
            if (r != null) list.Add(r);
        }
        return list.ToArray();
    }

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    public void ApplyTeamColors(Color jerseyColor, Color shortsColor)
    {
        Tint(jerseyRenderers, jerseyColor);
        Tint(shortsRenderers, shortsColor);
    }

    static void Tint(Renderer[] renderers, Color color)
    {
        if (renderers == null) return;
        var mpb = new MaterialPropertyBlock();
        foreach (Renderer r in renderers)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, color);
            mpb.SetColor(ColorId, color);
            r.SetPropertyBlock(mpb);
        }
    }
}
