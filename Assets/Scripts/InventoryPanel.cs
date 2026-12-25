using System.Collections.Generic;
using UnityEngine;

public class InventoryPanel : MonoBehaviour
{
    public KeyCode toggleKey = KeyCode.I;

    private bool open = false;
    private GUIStyle titleStyle;
    private GUIStyle lineStyle;
    private Texture2D bgTex;

    void Awake()
    {
        bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.8f));
        bgTex.Apply();
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            open = !open;
    }

    void OnGUI()
    {
        if (!open || Inventory.Instance == null) return;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 28;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.alignment = TextAnchor.MiddleCenter;
            titleStyle.normal.textColor = Color.white;

            lineStyle = new GUIStyle(GUI.skin.label);
            lineStyle.fontSize = 22;
            lineStyle.alignment = TextAnchor.MiddleLeft;
            lineStyle.normal.textColor = Color.white;
        }

        List<KeyValuePair<string, int>> all = Inventory.Instance.GetAll();

        float w = 360f;
        float h = 100f + Mathf.Max(1, all.Count) * 34f;
        Rect box = new Rect(Screen.width / 2f - w / 2f, Screen.height / 2f - h / 2f, w, h);

        GUI.DrawTexture(box, bgTex);
        GUI.Label(new Rect(box.x, box.y + 10, w, 40), "Inventory", titleStyle);

        if (all.Count == 0)
        {
            GUI.Label(new Rect(box.x + 20, box.y + 60, w - 40, 30), "Empty", lineStyle);
        }
        else
        {
            for (int i = 0; i < all.Count; i++)
            {
                GUI.Label(new Rect(box.x + 20, box.y + 60 + i * 34, w - 40, 30),
                    all[i].Key + "  x" + all[i].Value, lineStyle);
            }
        }

        GUI.Label(new Rect(box.x, box.y + h - 30, w, 24), "Press I to close", titleStyle);
    }
}