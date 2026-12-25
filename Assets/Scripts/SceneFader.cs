using System.Collections;
using UnityEngine;

public class SceneFader : MonoBehaviour
{
    public float fadeTime = 1f;
    public float blackHoldTime = 0.5f;

    private float alpha = 0f;
    private Texture2D blackTex;

    void Awake()
    {
        blackTex = new Texture2D(1, 1);
        blackTex.SetPixel(0, 0, Color.black);
        blackTex.Apply();
    }

    public void FadeAndRespawn(PlayerRespawn respawn)
    {
        StartCoroutine(FadeRoutine(respawn));
    }

    IEnumerator FadeRoutine(PlayerRespawn respawn)
    {
        // Fade to black
        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            alpha = Mathf.Clamp01(t / fadeTime);
            yield return null;
        }
        alpha = 1f;

        // Hold black, then move the cat while the screen is hidden
        yield return new WaitForSeconds(blackHoldTime);
        if (respawn != null) respawn.Teleport();

        // Fade back in
        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            alpha = 1f - Mathf.Clamp01(t / fadeTime);
            yield return null;
        }
        alpha = 0f;
    }

    void OnGUI()
    {
        if (alpha <= 0f) return;

        GUI.color = new Color(0f, 0f, 0f, alpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), blackTex);
        GUI.color = Color.white;
    }
}