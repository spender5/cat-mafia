using System.Collections.Generic;
using UnityEngine;

public class ChestPanel : MonoBehaviour
{
    public float showSeconds = 4f;

    private readonly List<string> lines = new List<string>();
    private float timer = 0f;
    private GUIStyle titleStyle;
    private GUIStyle lineStyle;
    private Texture2D bgTex;

    void Awake()
    {
        bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.75f));
        bgTex.Apply();
    }

    // Called by Chest when it opens
    public void ShowRewards(string itemName, int amount)
    {
        lines.Clear();
        lines.Add(itemName + " x" + amount);
        timer = showSeconds;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayGift();
    }

    void Update()
    {
        if (timer <= 0f) return;

        timer -= Time.deltaTime;

        // Close early with Enter or Esc
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
            timer = 0f;
    }

    void OnGUI()
    {
        if (timer <= 0f) return;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 28;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.alignment = TextAnchor.MiddleCenter;
            titleStyle.normal.textColor = Color.white;

            lineStyle = new GUIStyle(GUI.skin.label);
            lineStyle.fontSize = 22;
            lineStyle.alignment = TextAnchor.MiddleCenter;
            lineStyle.normal.textColor = Color.white;
        }

        float w = 360f;
        float h = 90f + lines.Count * 34f;
        Rect box = new Rect(Screen.width / 2f - w / 2f, Screen.height / 2f - h / 2f, w, h);

        GUI.DrawTexture(box, bgTex);
        GUI.Label(new Rect(box.x, box.y + 10, w, 40), "You found:", titleStyle);

        for (int i = 0; i < lines.Count; i++)
            GUI.Label(new Rect(box.x, box.y + 60 + i * 34, w, 30), lines[i], lineStyle);
    }
}