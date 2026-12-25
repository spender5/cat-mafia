using UnityEngine;

/// <summary>Short-lived world-space text that pops up and floats away (tips, secrets, refusals).</summary>
public sealed class CatMafiaFloatingText : MonoBehaviour
{
    TextMesh mesh;
    Color color = Color.white;
    Vector3 basePos;
    float age;
    float life = 1.3f;

    public static void Spawn(Vector3 worldPos, string text, Color color, float size = .5f)
    {
        if (string.IsNullOrEmpty(text)) return;
        var go = new GameObject("Floating Text: " + text);
        go.transform.position = worldPos;
        var t = go.AddComponent<TextMesh>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 100;
        t.characterSize = size * .026f;
        t.fontStyle = FontStyle.Bold;
        t.anchor = TextAnchor.MiddleCenter;
        t.alignment = TextAlignment.Center;
        t.color = color;
        var ft = go.AddComponent<CatMafiaFloatingText>();
        ft.mesh = t;
        ft.color = color;
        ft.basePos = worldPos;
    }

    void Update()
    {
        age += Time.deltaTime;
        float u = Mathf.Clamp01(age / life);
        transform.position = basePos + Vector3.up * (.3f + 1.0f * Mathf.SmoothStep(0f, 1f, u));
        float pop = 1f + .35f * Mathf.Sin(Mathf.Clamp01(age / .22f) * Mathf.PI);
        transform.localScale = Vector3.one * pop;
        var c = color;
        c.a = color.a * Mathf.Clamp01((1f - u) * 2.4f);
        if (mesh) mesh.color = c;
        if (Camera.main) transform.rotation = Quaternion.LookRotation(transform.position - Camera.main.transform.position);
        if (age >= life) Destroy(gameObject);
    }
}
