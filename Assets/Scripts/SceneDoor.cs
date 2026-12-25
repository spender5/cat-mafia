using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Remembers which map scene the player came from so the tavern exit door can send them back
/// to the exact spot where they entered. Static state survives scene loads within a play session.
/// </summary>
public static class SceneTransition
{
    public static string ReturnScene { get; private set; } = "";
    public static Vector3 ReturnPosition { get; private set; }
    public static Quaternion ReturnRotation { get; private set; } = Quaternion.identity;

    private static bool hasReturnPoint = false;
    private static bool hasPendingSpawn = false;

    /// <summary>Called by a map door right before loading the tavern.</summary>
    public static void RememberMapPosition(string sceneName, Vector3 position, Quaternion rotation)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        ReturnScene = sceneName;
        ReturnPosition = position;
        ReturnRotation = rotation;
        hasReturnPoint = true;
        hasPendingSpawn = true;
    }

    /// <summary>Returns false when the player should use the scene's normal spawn (e.g. entering the tavern).</summary>
    public static bool TryConsumeReturn(out Vector3 position, out Quaternion rotation)
    {
        position = ReturnPosition;
        rotation = ReturnRotation;

        if (!hasPendingSpawn || !hasReturnPoint) return false;

        // Only the map scene we left may claim its return point, so the tavern's own exit
        // door running Start() cannot swallow it first.
        if (SceneManager.GetActiveScene().name != ReturnScene) return false;

        hasPendingSpawn = false;
        return true;
    }

    /// <summary>Scene to load from a return door. Falls back to the main forest map if nothing was recorded.</summary>
    public static string ResolveReturnScene()
    {
        return string.IsNullOrEmpty(ReturnScene) ? "Cats Mafia" : ReturnScene;
    }
}

public class SceneDoor : MonoBehaviour
{
    [Tooltip("Exact name of the scene to load, as it appears in Build Settings")]
    public string sceneName = "Bar";

    [Tooltip("When enabled, this door goes back to the scene the player came from (used by the tavern exit)")]
    public bool returnToPreviousScene = false;

    [Tooltip("Prompt shown while the player is close enough to use the door")]
    public string promptText = "Press F to enter";

    public float interactDistance = 2f;
    public KeyCode key = KeyCode.F;

    private Transform player;
    private FightZone fightZone;
    private bool inRange = false;
    private bool loading = false;
    private string errorMessage = "";

    void Start()
    {
        // Coming back from the tavern: stand where we left the map.
        if (SceneTransition.TryConsumeReturn(out Vector3 returnPos, out Quaternion returnRot))
            PlaceLocalPlayer(returnPos, returnRot);

        PlayerController p = FindFirstObjectByType<PlayerController>();
        if (p != null)
            player = p.transform;
        else
        {
            // Inside the tavern the playable character is the bartender.
            CatMafiaPlayerController bartender = FindFirstObjectByType<CatMafiaPlayerController>();
            if (bartender != null) player = bartender.transform;
        }

        fightZone = FindFirstObjectByType<FightZone>();
    }

    void PlaceLocalPlayer(Vector3 position, Quaternion rotation)
    {
        PlayerController p = FindFirstObjectByType<PlayerController>();
        if (p == null) return;

        CharacterController controller = p.GetComponent<CharacterController>();
        bool wasEnabled = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;
        p.transform.SetPositionAndRotation(position, rotation);
        if (controller != null) controller.enabled = wasEnabled;
    }

    void Update()
    {
        if (player == null || loading) return;

        Vector3 d = player.position - transform.position;
        d.y = 0f;
        inRange = d.magnitude <= interactDistance;

        // No leaving during a fight, so the fight state isn't lost mid-way
        bool fightActive = fightZone != null && fightZone.fightStarted;

        if (inRange && !fightActive && Input.GetKeyDown(key))
            GoThroughDoor();
    }

    void GoThroughDoor()
    {
        string targetScene = returnToPreviousScene ? SceneTransition.ResolveReturnScene() : sceneName;

        if (string.IsNullOrEmpty(targetScene) || !Application.CanStreamedLevelBeLoaded(targetScene))
        {
            errorMessage = "Scene '" + targetScene + "' is missing from Build Settings";
            Debug.LogWarning(errorMessage, this);
            return;
        }

        // Only a door that leads away from the map records the spot to come back to.
        if (!returnToPreviousScene)
            SceneTransition.RememberMapPosition(SceneManager.GetActiveScene().name, player.position, player.rotation);

        loading = true;
        errorMessage = "";
        SceneManager.LoadScene(targetScene);
    }

    void OnGUI()
    {
        if (!inRange || loading) return;

        bool fightActive = fightZone != null && fightZone.fightStarted;
        string text;
        if (!string.IsNullOrEmpty(errorMessage))
            text = errorMessage;
        else if (fightActive)
            text = "Finish the fight first";
        else
            text = promptText;

        GUI.Label(new Rect(Screen.width / 2f - 160, Screen.height - 80, 320, 30), text);
    }
}
