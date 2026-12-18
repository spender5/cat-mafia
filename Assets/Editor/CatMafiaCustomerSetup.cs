using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CatMafiaCustomerSetup
{
    const string ControllerPath = "Assets/CatMafiaCustomer.controller";
    static readonly string[] ModelPaths = { "Assets/c.fbx", "Assets/p.fbx" };

    [InitializeOnLoadMethod]
    static void EnsureOpenTavernGetsDoorRoute()
    {
        EditorSceneManager.sceneOpened += (scene, mode) =>
        {
            if (scene.name == "Cat mafia") EditorApplication.delayCall += InstallIfDoorRouteMissing;
        };
        EditorApplication.delayCall += InstallIfDoorRouteMissing;
    }

    static void InstallIfDoorRouteMissing()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Cat mafia") return;
        var setup = GameObject.Find("Cat Customer System");
        var manager = setup ? setup.GetComponent<CatMafiaBarManager>() : null;
        var serialized = manager ? new SerializedObject(manager) : null;
        var route = serialized != null ? serialized.FindProperty("entryRoute") : null;
        var hasDoor = Resources.FindObjectsOfTypeAll<GameObject>()
            .Any(go => go && go.scene == scene && go.name == "Front Wall Left of Entry");
        if (hasDoor && route != null && route.arraySize >= 2) return;
        Install();
    }

    [MenuItem("Tools/Cat Mafia/Install Cat Customers")]
    public static void Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Cat mafia")
        {
            const string scenePath = "Assets/Scenes/Cat mafia.unity";
            if (!File.Exists(scenePath))
            {
                Debug.LogError("Cat mafia scene is missing: " + scenePath);
                return;
            }
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || scene.name != "Cat mafia") return;
        }
        CatMafiaSceneBuilder.EnsureCustomerEntry(scene);

        var setup = GameObject.Find("Cat Customer System");
        if (!setup) setup = new GameObject("Cat Customer System");
        var manager = setup.GetComponent<CatMafiaBarManager>();
        if (!manager) manager = Undo.AddComponent<CatMafiaBarManager>(setup);

        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(go => go.scene == scene && go.name.StartsWith("Tall Stool")))
        {
            if (!go.GetComponent<CatMafiaChair>()) Undo.AddComponent<CatMafiaChair>(go);
        }

        var entrance = GameObject.Find("Customer Entrance");
        var doorwayInterior = GameObject.Find("Doorway Interior Point");
        var barApproach = GameObject.Find("Bar Approach Point");
        if (!entrance || !doorwayInterior || !barApproach)
        {
            Debug.LogError("The customer door route could not be created.");
            return;
        }

        var models = ModelPaths.Select(path => AssetDatabase.LoadAssetAtPath<GameObject>(path)).Where(model => model).ToArray();
        if (models.Length == 0)
        {
            Debug.LogError("Could not find the cat model FBXs at Assets/c.fbx and Assets/p.fbx.");
            return;
        }
        var controller = BuildController();
        var serialized = new SerializedObject(manager);
        var modelsProperty = serialized.FindProperty("catModels");
        modelsProperty.arraySize = models.Length;
        for (int i = 0; i < models.Length; i++) modelsProperty.GetArrayElementAtIndex(i).objectReferenceValue = models[i];
        var route = serialized.FindProperty("entryRoute");
        route.arraySize = 2;
        route.GetArrayElementAtIndex(0).objectReferenceValue = doorwayInterior.transform;
        route.GetArrayElementAtIndex(1).objectReferenceValue = barApproach.transform;
        serialized.FindProperty("customerController").objectReferenceValue = controller;
        serialized.FindProperty("entrance").objectReferenceValue = entrance.transform;
        serialized.FindProperty("spawnInterval").floatValue = 14f;
        serialized.FindProperty("maximumCustomers").intValue = 5;
        serialized.FindProperty("spawnOnPlay").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var buildScenes = EditorBuildSettings.scenes.ToList();
        buildScenes.RemoveAll(buildScene => buildScene.path == scene.path);
        buildScenes.Insert(0, new EditorBuildSettingsScene(scene.path, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scene.path);
        Debug.Log("Installed dynamic cat customers, tracked bar stools, drink orders, meters, secrets, and fight reactions.");
    }

    static RuntimeAnimatorController BuildController()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (!controller)
        {
            Directory.CreateDirectory("Assets");
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }
        var machine = controller.layers[0].stateMachine;
        foreach (var child in machine.states) machine.RemoveState(child.state);

        var sitClip = FirstClip("Assets/Sitting.fbx");
        var standClip = FirstClip("Assets/Stand Up.fbx");
        var defaultState = machine.AddState("Sit");
        defaultState.motion = sitClip ? sitClip : standClip;
        machine.defaultState = defaultState;
        AddAlias(machine, "Walk", standClip ? standClip : sitClip);
        AddAlias(machine, "Drink", sitClip ? sitClip : standClip);
        AddAlias(machine, "Fight", standClip ? standClip : sitClip);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static void AddAlias(AnimatorStateMachine machine, string name, Motion motion)
    {
        var state = machine.AddState(name);
        state.motion = motion;
    }

    static AnimationClip FirstClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(clip => clip && !clip.name.StartsWith("__preview__"));
    }
}
