using UnityEngine;

public class FightHUD : MonoBehaviour
{
    public FightZone fightZone;
    public float messageTime = 2.5f;

    private GUIStyle timerStyle;
    private GUIStyle messageStyle;
    private string message = "";
    private float messageTimer = 0f;

    void Awake()
    {
        if (fightZone == null)
            fightZone = FindFirstObjectByType<FightZone>();
    }

    void Update()
    {
        if (fightZone == null) return;

        // Show the result message when the fight ends
        if (fightZone.lastResult != FightZone.Result.None && messageTimer <= 0f)
        {
            message = fightZone.lastResult == FightZone.Result.Win ? "YOU WIN!" : "YOU LOST!";
            messageTimer = messageTime;
            fightZone.lastResult = FightZone.Result.None;
        }

        if (messageTimer > 0f)
            messageTimer -= Time.deltaTime;
    }

    void OnGUI()
    {
        if (fightZone == null) return;

        if (timerStyle == null)
        {
            timerStyle = new GUIStyle(GUI.skin.label);
            timerStyle.fontSize = 32;
            timerStyle.fontStyle = FontStyle.Bold;
            timerStyle.alignment = TextAnchor.UpperCenter;
            timerStyle.normal.textColor = Color.white;

            messageStyle = new GUIStyle(GUI.skin.label);
            messageStyle.fontSize = 56;
            messageStyle.fontStyle = FontStyle.Bold;
            messageStyle.alignment = TextAnchor.MiddleCenter;
            messageStyle.normal.textColor = Color.white;
        }

        // Timer during the fight
        if (fightZone.fightStarted)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, fightZone.timeLeft));
            DrawWithShadow(new Rect(Screen.width / 2f - 100, 20, 200, 60), seconds.ToString(), timerStyle);
        }

        // Win or lose message for a few seconds
        if (messageTimer > 0f)
        {
            Rect r = new Rect(0, Screen.height * 0.35f, Screen.width, 100);
            DrawWithShadow(r, message, messageStyle);
        }
    }

    void DrawWithShadow(Rect r, string text, GUIStyle style)
    {
        GUI.color = Color.black;
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
        GUI.color = Color.white;
        GUI.Label(r, text, style);
    }
}