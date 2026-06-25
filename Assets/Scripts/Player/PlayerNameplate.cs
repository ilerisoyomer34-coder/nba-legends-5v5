using UnityEngine;

/// <summary>
/// Oyuncunun başı üstünde kameraya her zaman dönük (billboard) numara + isim etiketi.
/// FBX'in içe aktarma rotasyonuna bağlı kalmamak için world rotation'ı her LateUpdate'te
/// doğrudan kameraya göre set eder.
/// </summary>
public class PlayerNameplate : MonoBehaviour
{
    public Transform anchor;
    public string label = "00 PLAYER";
    public Color color = Color.white;

    TextMesh textMesh;
    Camera mainCam;

    public void Build(Transform headTop, string text, Color tintColor)
    {
        anchor = headTop;
        label = text;
        color = tintColor;

        GameObject go = new GameObject("Nameplate");
        go.transform.SetParent(transform, false);
        textMesh = go.AddComponent<TextMesh>();
        textMesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textMesh.GetComponent<MeshRenderer>().sharedMaterial = textMesh.font.material;
        textMesh.text = label;
        textMesh.characterSize = 0.12f;
        textMesh.fontSize = 64;
        textMesh.anchor = TextAnchor.LowerCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = color;
    }

    void LateUpdate()
    {
        if (anchor != null)
            transform.position = anchor.position + Vector3.up * 0.15f;

        if (mainCam == null) mainCam = Camera.main;
        if (mainCam != null)
            transform.rotation = mainCam.transform.rotation;
    }

    public void SetHighlighted(bool highlighted)
    {
        if (textMesh != null)
            textMesh.color = highlighted ? Color.yellow : color;
    }
}
