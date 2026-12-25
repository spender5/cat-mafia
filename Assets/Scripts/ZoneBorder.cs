using UnityEngine;

[RequireComponent(typeof(FightZone))]
public class ZoneBorder : MonoBehaviour
{
    public Color borderColor = new Color(0.4f, 0.8f, 1f, 1f);
    public float lineWidth = 0.08f;
    public int segments = 96;
    public float groundHeight = 0.05f;

    [Header("Pulse")]
    public float pulseSpeed = 2f;
    [Range(0f, 1f)] public float pulseMin = 0.5f;

    private FightZone zone;
    private LineRenderer line;

    void Start()
    {
        zone = GetComponent<FightZone>();

        line = gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = segments;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

        // Simple unlit material, so the ring shows the same color in any lighting
        Material m = new Material(Shader.Find("Sprites/Default"));
        m.color = borderColor;
        line.material = m;

        DrawCircle();
    }

    void DrawCircle()
    {
        float r = zone.Radius;
        Vector3 c = transform.position;

        for (int i = 0; i < segments; i++)
        {
            float a = i / (float)segments * Mathf.PI * 2f;
            line.SetPosition(i, new Vector3(c.x + Mathf.Cos(a) * r, groundHeight, c.z + Mathf.Sin(a) * r));
        }
    }

    void Update()
    {
        if (line == null) return;

        // The ring disappears once the fight is won
        if (zone.fightWon)
        {
            line.enabled = false;
            return;
        }

        // Gentle pulse in the alpha channel
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
        float alpha = Mathf.Lerp(pulseMin, 1f, wave);
        Color c = new Color(borderColor.r, borderColor.g, borderColor.b, alpha);
        line.startColor = c;
        line.endColor = c;
    }
}