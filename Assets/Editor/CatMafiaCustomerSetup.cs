using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CatMafiaCustomerSetup
{
    static readonly string[] ControllerPaths = { "Assets/CatMafiaCustomerA.controller", "Assets/CatMafiaCustomerB.controller" };
    static readonly string[] ModelPaths = { "Assets/c.fbx", "Assets/p.fbx" };
    static readonly string[] AnimationPaths = { "Assets/c.fbx", "Assets/c2.fbx", "Assets/c3.fbx", "Assets/c4.fbx", "Assets/p.fbx", "Assets/p2.fbx", "Assets/p3.fbx", "Assets/p4.fbx" };
    static readonly string[] MaterialPaths = { "Assets/CatMafiaMaterials/CatCustomerA.mat", "Assets/CatMafiaMaterials/CatCustomerB.mat" };
    static readonly string[] TextureFolders = { "Assets/CatMafiaTextures/CustomerA", "Assets/CatMafiaTextures/CustomerB" };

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
        var materials = serialized != null ? serialized.FindProperty("customerMaterials") : null;
        var avatars = serialized != null ? serialized.FindProperty("customerAvatars") : null;
        var controllers = serialized != null ? serialized.FindProperty("customerControllers") : null;
        var height = serialized != null ? serialized.FindProperty("customerHeight") : null;
        bool appearanceReady = materials != null && materials.arraySize >= ModelPaths.Length && avatars != null && avatars.arraySize >= ModelPaths.Length && controllers != null && controllers.arraySize >= ModelPaths.Length;
        if (appearanceReady)
            for (int i = 0; i < ModelPaths.Length; i++)
                appearanceReady &= materials.GetArrayElementAtIndex(i).objectReferenceValue && avatars.GetArrayElementAtIndex(i).objectReferenceValue && controllers.GetArrayElementAtIndex(i).objectReferenceValue;
        var script = manager ? MonoScript.FromMonoBehaviour(manager) : null;
        bool animationsReady = CustomerAnimationsReady();
        var hasDoor = Resources.FindObjectsOfTypeAll<GameObject>()
            .Any(go => go && go.scene == scene && go.name == "Front Wall Left of Entry");
        bool tablesReady = Resources.FindObjectsOfTypeAll<GameObject>().Any(go => go && go.scene == scene && go.name.StartsWith("Round Large Table") && go.GetComponent<CatMafiaRoundTable>());
        bool tableSeatsReady = Resources.FindObjectsOfTypeAll<GameObject>().Count(go => go && go.scene == scene && go.name.StartsWith("Standard Stool") && go.GetComponent<CatMafiaChair>()) >= 32;
        if (hasDoor && route != null && route.arraySize >= 2 && appearanceReady && animationsReady && tablesReady && tableSeatsReady && height != null && height.floatValue >= 2.2f && script && AssetDatabase.GetAssetPath(script) == "Assets/CatMafiaBarManager.cs") return;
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
        CatMafiaSceneBuilder.EnsureRoundTableSeats(scene);
        foreach (string modelPath in ModelPaths.Concat(AnimationPaths).Concat(new[] { "Assets/Sitting.fbx", "Assets/Stand Up.fbx" }).Distinct())
            EnsureGenericRig(modelPath);

        var setup = GameObject.Find("Cat Customer System");
        if (!setup) setup = new GameObject("Cat Customer System");
        foreach (var component in setup.GetComponents<MonoBehaviour>())
            if (component) Undo.DestroyObjectImmediate(component);
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(setup);
        var manager = Undo.AddComponent<CatMafiaBarManager>(setup);

        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(go => go.scene == scene && CatMafiaChair.IsChairCandidate(go)))
        {
            if (!go.GetComponent<CatMafiaChair>()) Undo.AddComponent<CatMafiaChair>(go);
        }
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(go => go.scene == scene && go.name.StartsWith("Round Large Table")))
            if (!go.GetComponent<CatMafiaRoundTable>()) Undo.AddComponent<CatMafiaRoundTable>(go);
        foreach (var table in Resources.FindObjectsOfTypeAll<CatMafiaRoundTable>())
            if (table && table.gameObject.scene == scene) table.RegisterSeats();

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
        var controllers = Enumerable.Range(0, models.Length).Select(BuildController).ToArray();
        var materials = BuildCustomerMaterials();
        var avatars = models.Select(GetModelAvatar).ToArray();
        for (int i = 0; i < avatars.Length; i++)
            if (!avatars[i]) Debug.LogWarning("No valid animation Avatar found for customer model " + models[i].name + ".");
        var serialized = new SerializedObject(manager);
        var modelsProperty = serialized.FindProperty("catModels");
        modelsProperty.arraySize = models.Length;
        for (int i = 0; i < models.Length; i++) modelsProperty.GetArrayElementAtIndex(i).objectReferenceValue = models[i];
        var materialProperty = serialized.FindProperty("customerMaterials");
        materialProperty.arraySize = materials.Length;
        for (int i = 0; i < materials.Length; i++) materialProperty.GetArrayElementAtIndex(i).objectReferenceValue = materials[i];
        var avatarProperty = serialized.FindProperty("customerAvatars");
        avatarProperty.arraySize = avatars.Length;
        for (int i = 0; i < avatars.Length; i++) avatarProperty.GetArrayElementAtIndex(i).objectReferenceValue = avatars[i];
        var route = serialized.FindProperty("entryRoute");
        route.arraySize = 2;
        route.GetArrayElementAtIndex(0).objectReferenceValue = doorwayInterior.transform;
        route.GetArrayElementAtIndex(1).objectReferenceValue = barApproach.transform;
        var leaveRoute = serialized.FindProperty("exitRoute");
        leaveRoute.arraySize = 2;
        leaveRoute.GetArrayElementAtIndex(0).objectReferenceValue = barApproach.transform;
        leaveRoute.GetArrayElementAtIndex(1).objectReferenceValue = doorwayInterior.transform;
        var controllerProperty = serialized.FindProperty("customerControllers");
        controllerProperty.arraySize = controllers.Length;
        for (int i = 0; i < controllers.Length; i++) controllerProperty.GetArrayElementAtIndex(i).objectReferenceValue = controllers[i];
        serialized.FindProperty("entrance").objectReferenceValue = entrance.transform;
        serialized.FindProperty("customerHeight").floatValue = 2.2f;
        serialized.FindProperty("spawnInterval").floatValue = 14f;
        serialized.FindProperty("maximumCustomers").intValue = 13;
        serialized.FindProperty("spawnOnPlay").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var buildScenes = EditorBuildSettings.scenes.ToList();
        buildScenes.RemoveAll(buildScene => buildScene.path == scene.path);
        buildScenes.Insert(0, new EditorBuildSettingsScene(scene.path, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scene.path);
        Debug.Log("Installed textured cat customers, round table groups, registered seats, and door entry/exit routes.");
    }

    [MenuItem("Tools/Cat Mafia/Report Customer Animations")]
    static void ReportCustomerAnimations()
    {
        foreach (var path in AnimationPaths.Concat(new[] { "Assets/Sitting.fbx", "Assets/Stand Up.fbx" }).Distinct())
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(clip => clip && !clip.name.StartsWith("__preview__") && clip.length > .01f).ToArray();
            foreach (var clip in clips)
                Debug.Log("Cat animation " + path + " | " + clip.name + " | " + clip.length.ToString("0.00") + "s | loop=" + clip.isLooping);
        }
    }

    static RuntimeAnimatorController BuildController(int modelIndex)
    {
        string controllerPath = ControllerPaths[Mathf.Clamp(modelIndex, 0, ControllerPaths.Length - 1)];
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (!controller)
        {
            Directory.CreateDirectory("Assets");
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        }
        var machine = controller.layers[0].stateMachine;
        foreach (var child in machine.states) machine.RemoveState(child.state);

        string sitPath = "Assets/Sitting.fbx";
        string walkPath = modelIndex == 0 ? "Assets/c2.fbx" : "Assets/p3.fbx";
        string drinkPath = modelIndex == 0 ? "Assets/c4.fbx" : "Assets/p4.fbx";
        var sitClip = FirstClip(sitPath);
        var walkClip = FirstClip(walkPath);
        var drinkClip = FirstClip(drinkPath);
        var defaultState = machine.AddState("Sit");
        defaultState.motion = sitClip;
        machine.defaultState = defaultState;
        AddAlias(machine, "Walk", walkClip);
        AddAlias(machine, "Drink", drinkClip);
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
            .FirstOrDefault(clip => clip && !clip.name.StartsWith("__preview__") && clip.length > .01f);
    }

    static AnimationClip FindClip(string path, params string[] hints) { return FindClip(new[] { path }, hints); }

    static AnimationClip FindClip(string[] paths, params string[] hints)
    {
        return paths.SelectMany(path => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
            .Where(clip => clip && !clip.name.StartsWith("__preview__") && clip.length > .01f)
            .FirstOrDefault(clip => hints.Any(hint => clip.name.IndexOf(hint, System.StringComparison.OrdinalIgnoreCase) >= 0));
    }

    static Avatar GetModelAvatar(GameObject model)
    {
        if (!model) return null;
        var animator = model.GetComponentInChildren<Animator>(true);
        if (animator && animator.avatar && animator.avatar.isValid) return animator.avatar;
        var path = AssetDatabase.GetAssetPath(model);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault(avatar => avatar && avatar.isValid);
    }

    static void EnsureGenericRig(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (!importer) return;
        bool changed = false;
        if (!importer.importAnimation) { importer.importAnimation = true; changed = true; }
        if (importer.animationType != ModelImporterAnimationType.Generic) { importer.animationType = ModelImporterAnimationType.Generic; changed = true; }
        if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; changed = true; }
        bool shouldLoop = path == "Assets/c2.fbx" || path == "Assets/p3.fbx" || path == "Assets/Sitting.fbx";
        bool shouldNotLoop = path == "Assets/c3.fbx" || path == "Assets/p2.fbx";
        if (shouldLoop || shouldNotLoop)
        {
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            bool clipChanged = false;
            foreach (var clip in clips)
            {
                bool loop = shouldLoop;
                if (clip.loopTime != loop) { clip.loopTime = loop; clipChanged = true; }
                if (clip.loopPose != loop) { clip.loopPose = loop; clipChanged = true; }
                if (path == "Assets/Sitting.fbx")
                {
                    float seatedStart = Mathf.Round(clip.lastFrame * .6f);
                    if (clip.firstFrame != seatedStart) { clip.firstFrame = seatedStart; clipChanged = true; }
                }
            }
            if (clipChanged) { importer.clipAnimations = clips; changed = true; }
        }
        if (changed) importer.SaveAndReimport();
    }

    static bool CustomerAnimationsReady()
    {
        string[] requiredStates = { "Drink", "Sit", "Walk" };
        foreach (var path in ControllerPaths)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!controller || controller.layers.Length == 0) return false;
            var states = controller.layers[0].stateMachine.states.Select(child => child.state.name).OrderBy(name => name).ToArray();
            if (!states.SequenceEqual(requiredStates)) return false;
        }

        var importer = AssetImporter.GetAtPath("Assets/Sitting.fbx") as ModelImporter;
        if (!importer) return false;
        var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
        return clips.Length > 0 && clips.All(clip => clip.loopTime && clip.loopPose && clip.firstFrame >= clip.lastFrame * .55f);
    }

    static Material[] BuildCustomerMaterials()
    {
        Directory.CreateDirectory("Assets/CatMafiaMaterials");
        AssetDatabase.Refresh();
        var results = new Material[TextureFolders.Length];
        for (int i = 0; i < results.Length; i++)
        {
            string folder = TextureFolders[i];
            string albedoPath = folder + "/texture_pbr_20250901.png";
            string normalPath = folder + "/texture_pbr_20250901_normal.png";
            ConfigureTexture(albedoPath, false);
            ConfigureTexture(normalPath, true);
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (!albedo) continue;
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPaths[i]);
            if (!material)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (!shader) continue;
                material = new Material(shader) { name = "Cat Customer " + (i == 0 ? "A" : "B") };
                AssetDatabase.CreateAsset(material, MaterialPaths[i]);
            }
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
            if (normal && material.HasProperty("_BumpMap")) { material.SetTexture("_BumpMap", normal); material.EnableKeyword("_NORMALMAP"); }
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", .12f);
            EditorUtility.SetDirty(material);
            results[i] = material;
        }
        AssetDatabase.SaveAssets();
        return results;
    }

    static void ConfigureTexture(string path, bool normalMap)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) return;
        bool changed = false;
        var type = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (importer.textureType != type) { importer.textureType = type; changed = true; }
        if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; changed = true; }
        if (importer.textureCompression != TextureImporterCompression.Compressed) { importer.textureCompression = TextureImporterCompression.Compressed; changed = true; }
        if (changed) importer.SaveAndReimport();
    }
}
