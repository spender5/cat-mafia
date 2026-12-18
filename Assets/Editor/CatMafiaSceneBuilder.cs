using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;

public static class CatMafiaSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Cat mafia.unity";
    const string Props = "Assets/Low Poly Tarvern Pack/Prefabs/Probs/";
    const string DungeonProps = "Assets/Gridness Studios/Elementary Dungeon Pack Lite/Prefabs/";
    const string DungeonFireEffect = "Assets/Gridness Studios/Elementary Dungeon Pack Lite/VFX/Fire_Effect.prefab";
    static Transform root;
    static Material wood, darkWood, plaster, floorMat;

    [MenuItem("Tools/Cat Mafia/Build Bar Scene")]
    public static void Build()
    {

        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Cat mafia";
        root = new GameObject("Tavern Interior").transform;
        var architecture = Group("Architecture");
        var bar = Group("The Bar");
        var seating = Group("Guest Tables");
        var details = Group("Tavern Details");
        var lighting = Group("Lighting");

        wood = MakeMat("Warm Oak", new Color(.27f,.105f,.045f));
        darkWood = MakeMat("Smoked Walnut", new Color(.105f,.035f,.025f));
        plaster = MakeMat("Midnight Plum Plaster", new Color(.16f,.075f,.095f));
        floorMat = RockyGroundMaterial();

        Cube(architecture,"Raised timber floor",new Vector3(0,-.18f,-4.8f),new Vector3(20,.35f,20),floorMat);
        // Split the rear wall around a framed exit door.
        Cube(architecture,"Back wall left of door",new Vector3(-1.2f,2.8f,5.2f),new Vector3(17.6f,5.8f,.35f),plaster);
        Cube(architecture,"Back wall right of door",new Vector3(9.7f,2.8f,5.2f),new Vector3(.6f,5.8f,.35f),plaster);
        Cube(architecture,"Back door lintel",new Vector3(8.5f,4.25f,5.2f),new Vector3(1.8f,2.9f,.35f),plaster);
        Cube(architecture,"Left wall",new Vector3(-10,2.8f,-4.8f),new Vector3(.35f,5.8f,19.7f),plaster);
        Cube(architecture,"Right wall",new Vector3(10,2.8f,-4.8f),new Vector3(.35f,5.8f,19.7f),plaster);
        Cube(architecture,"Back dado left",new Vector3(-1.25f,.75f,4.96f),new Vector3(17.5f,1.5f,.18f),darkWood);
        Cube(architecture,"Back dado right",new Vector3(9.7f,.75f,4.96f),new Vector3(.6f,1.5f,.18f),darkWood);
        Cube(architecture,"Left dado",new Vector3(-9.77f,.75f,-4.8f),new Vector3(.18f,1.5f,19.2f),darkWood);
        Cube(architecture,"Right dado",new Vector3(9.77f,.75f,-4.8f),new Vector3(.18f,1.5f,19.2f),darkWood);
        for(int x=-9;x<=9;x+=2) if(x!=7 && x!=9) Cube(architecture,"Oak wall post",new Vector3(x,2.8f,4.88f),new Vector3(.16f,5.4f,.18f),wood);
        Cube(architecture,"Back crown beam",new Vector3(0,5.45f,4.82f),new Vector3(20,.28f,.38f),wood);
        Cube(architecture,"Left crown beam",new Vector3(-9.82f,5.45f,-4.8f),new Vector3(.38f,.28f,20),wood);
        Cube(architecture,"Right crown beam",new Vector3(9.82f,5.45f,-4.8f),new Vector3(.38f,.28f,20),wood);

        // Oversized counter shifted toward the room front, leaving a clear bartender aisle.
        Prefab("Bar Counter",bar,new Vector3(0,0,.8f),180);
        Prefab("Thin Wine Bottle 1",bar,new Vector3(-2.55f,1.05f,1.7f));
        Prefab("Thin Wine Bottle 2",bar,new Vector3(-1.45f,1.05f,1.7f));
        Prefab("Fat Mead Jug",bar,new Vector3(-.35f,1.05f,1.7f));
        Prefab("Full Foam Tankard",bar,new Vector3(.8f,1.05f,1.7f));
        Prefab("Empty Foam Tankard",bar,new Vector3(1.8f,1.05f,1.7f));
        Prefab("Clay Goblet",bar,new Vector3(2.65f,1.05f,1.7f));
        Prefab("Wooden Serving Plate",bar,new Vector3(3.3f,1.05f,1.7f));
        Prefab("Tall Stool",bar,new Vector3(-4f,0,-.65f));
        Prefab("Tall Stool",bar,new Vector3(-2f,0,-.65f));
        Prefab("Tall Stool",bar,new Vector3(0,0,-.65f));
        Prefab("Tall Stool",bar,new Vector3(2f,0,-.65f));
        Prefab("Tall Stool",bar,new Vector3(4f,0,-.65f));

        float[] tableXs={-6.3f,-2.1f,2.1f,6.3f};
        float[] tableZs={-4.5f,-10f};
        foreach(float tz in tableZs)
        foreach(float tx in tableXs)
        {
            Prefab("Round Large Table",seating,new Vector3(tx,0,tz));
            Prefab("Standard Stool",seating,new Vector3(tx-1.45f,0,tz),90);
            Prefab("Standard Stool",seating,new Vector3(tx+1.45f,0,tz),-90);
            Prefab("Standard Stool",seating,new Vector3(tx,0,tz-1.5f),0);
            Prefab("Standard Stool",seating,new Vector3(tx,0,tz+1.5f),180);
            Prefab("Single Candle 2",seating,new Vector3(tx,1.6f,tz));
        }
        Prefab("Full Foam Tankard",seating,new Vector3(-6.3f,1.6f,-4.5f));
        Prefab("Clay Goblet",seating,new Vector3(6.3f,1.6f,-10f));
        Prefab("Spilled Tankard",seating,new Vector3(-2.1f,1.6f,-10f),12);

        // Visible rear exit door with a recessed panel and brass colored hardware.
        Cube(architecture,"Back door frame left",new Vector3(7.65f,1.45f,4.82f),new Vector3(.16f,2.9f,.22f),wood);
        Cube(architecture,"Back door frame right",new Vector3(9.35f,1.45f,4.82f),new Vector3(.16f,2.9f,.22f),wood);
        Cube(architecture,"Back door frame top",new Vector3(8.5f,2.9f,4.82f),new Vector3(1.86f,.18f,.22f),wood);
        Cube(architecture,"Back door",new Vector3(8.5f,1.35f,4.92f),new Vector3(1.52f,2.55f,.14f),darkWood);
        Cube(architecture,"Door inset panel",new Vector3(8.5f,1.48f,4.82f),new Vector3(1.1f,1.72f,.06f),wood);
        Cube(architecture,"Door lower panel",new Vector3(8.5f,.48f,4.82f),new Vector3(1.1f,.42f,.06f),wood);
        Sphere(architecture,"Door handle",new Vector3(9.02f,1.35f,4.70f),new Vector3(.09f,.09f,.09f),MakeMat("Warm Brass",new Color(.72f,.46f,.16f)));

        // Bartender prep station: chilled ice well and tools on a compact worktop.
        var steel = MakeMat("Brushed Bar Steel",new Color(.42f,.47f,.50f)); steel.SetFloat("_Metallic",.78f);
        var ice = GreenBallsMaterial();
        Cube(details,"Bartender prep counter",new Vector3(0,1.32f,3.52f),new Vector3(6.4f,.14f,.76f),wood);
        Cube(details,"Ice well bottom",new Vector3(-2.05f,1.39f,3.52f),new Vector3(1.25f,.12f,.62f),steel);
        Cube(details,"Ice well front rim",new Vector3(-2.05f,1.56f,3.20f),new Vector3(1.32f,.32f,.10f),steel);
        Cube(details,"Ice well rear rim",new Vector3(-2.05f,1.56f,3.84f),new Vector3(1.32f,.32f,.10f),steel);
        Cube(details,"Ice well left rim",new Vector3(-2.71f,1.56f,3.52f),new Vector3(.10f,.32f,.62f),steel);
        Cube(details,"Ice well right rim",new Vector3(-1.39f,1.56f,3.52f),new Vector3(.10f,.32f,.62f),steel);
        for(int i=0;i<7;i++) Sphere(details,"Ice cubes",new Vector3(-2.48f+(i%3)*.35f,1.58f+(i%2)*.08f,3.34f+(i/3)*.17f),new Vector3(.22f,.18f,.20f),ice);
        Cylinder(details,"Cocktail shaker",new Vector3(.05f,1.62f,3.48f),new Vector3(.17f,.25f,.17f),steel);
        Cylinder(details,"Shaker cap",new Vector3(.05f,2.12f,3.48f),new Vector3(.11f,.06f,.11f),steel);
        Cylinder(details,"Mixing tin",new Vector3(.58f,1.58f,3.48f),new Vector3(.19f,.22f,.19f),steel);
        Cylinder(details,"Bar spoon handle",new Vector3(1.15f,1.7f,3.42f),new Vector3(.025f,.32f,.025f),steel,0,0,12);
        Cylinder(details,"Jigger",new Vector3(1.65f,1.53f,3.50f),new Vector3(.12f,.12f,.12f),steel);
        Cube(details,"Cutting board",new Vector3(2.55f,1.42f,3.52f),new Vector3(1.1f,.08f,.56f),darkWood);
        Sphere(details,"Lemon",new Vector3(2.38f,1.54f,3.52f),new Vector3(.24f,.18f,.18f),MakeMat("Lemon",new Color(.95f,.68f,.12f)));
        Cube(details,"Bar towel",new Vector3(3.35f,1.43f,3.52f),new Vector3(.58f,.035f,.40f),MakeMat("Linen",new Color(.76f,.69f,.55f)));

        // Back bar shelving filled with varied bottles and glassware.
        for(int level=0; level<3; level++)
        {
            float shelfY = 1.95f + level*1.28f;
            Cube(details,"Bottle shelf",new Vector3(0,shelfY,4.62f),new Vector3(14.6f,.14f,.52f),wood);
            Cube(details,"Shelf front lip",new Vector3(0,shelfY-.04f,4.34f),new Vector3(14.6f,.18f,.08f),darkWood);
            for(int x=-6; x<=6; x+=2) Cube(details,"Shelf bracket",new Vector3(x,shelfY-.22f,4.68f),new Vector3(.12f,.42f,.16f),wood);
        }
        string[] bottleKinds={"Thin Wine Bottle 1","Thin Wine Bottle 2","Fat Mead Jug","Thin Wine Bottle 2","Thin Wine Bottle 1","Fat Mead Jug","Thin Wine Bottle 1","Thin Wine Bottle 2","Fat Mead Jug"};
        for(int row=0;row<2;row++)
        {
            float y=2.08f+row*1.28f;
            for(int i=0;i<15;i++)
            {
                float x=-7f+i;
                Prefab(bottleKinds[(i+row*2)%bottleKinds.Length],details,new Vector3(x,y,4.48f));
                if(i%3==1) Prefab(i%2==0?"Clay Goblet":"Empty Foam Tankard",details,new Vector3(x+.32f,y,4.45f));
            }
        }
        Prefab("Thin Wine Bottle 1",details,new Vector3(-6.2f,4.64f,4.48f));
        Prefab("Fat Mead Jug",details,new Vector3(-4.2f,4.64f,4.48f));
        Prefab("Thin Wine Bottle 2",details,new Vector3(0,4.64f,4.48f));
        Prefab("Fat Mead Jug",details,new Vector3(4.2f,4.64f,4.48f));
        Prefab("Thin Wine Bottle 1",details,new Vector3(6.2f,4.64f,4.48f));
        // Amber potion bottles add a few different silhouettes to the top shelf.
        PrefabAt(DungeonProps+"Potion_Red.prefab",details,new Vector3(-2.1f,4.64f,4.48f));
        PrefabAt(DungeonProps+"Potion_Blue.prefab",details,new Vector3(2.1f,4.64f,4.48f));
        Prefab("Single Candle 1",details,new Vector3(-6.8f,4.64f,4.45f));
        Prefab("Single Candle 4",details,new Vector3(6.8f,4.64f,4.45f));
        Prefab("Single Candle 2",details,new Vector3(-6.8f,3.55f,4.55f));
        Prefab("Single Candle 3",details,new Vector3(6.8f,3.55f,4.55f));
        // Wall sconces and warm pools of light.
        for(int x=-5;x<=5;x+=2)
        {
            Prefab("Iron Torch Bracket",details,new Vector3(x,3.55f,4.55f));
            PointLight(lighting,"Amber wall sconce",new Vector3(x,3.65f,3.9f),new Color(1f,.49f,.18f),3.1f,7.5f);
        }
        PointLight(lighting,"Bar glow",new Vector3(0,3.8f,1.0f),new Color(1f,.62f,.30f),4.6f,9f);
        PointLight(lighting,"Front fill",new Vector3(0,4f,-4f),new Color(.58f,.68f,1f),1.2f,10f);
        var sun = new GameObject("Soft warm key light").AddComponent<Light>(); sun.transform.SetParent(lighting); sun.type=LightType.Directional; sun.color=new Color(1f,.78f,.58f); sun.intensity=.48f; sun.transform.rotation=Quaternion.Euler(38,-28,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.19f,.14f,.16f);
        RenderSettings.fog=true; RenderSettings.fogColor=new Color(.12f,.075f,.08f); RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogDensity=.012f;

        var camera = new GameObject("Cat Mafia — Hero Camera");
        camera.transform.position=new Vector3(8.3f,8.5f,-13.8f); camera.transform.LookAt(new Vector3(0,1.4f,-4.2f));
        var cam=camera.AddComponent<Camera>(); cam.tag="MainCamera"; cam.fieldOfView=58; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.075f,.045f,.06f); cam.nearClipPlane=.1f; cam.farClipPlane=100;
        camera.AddComponent<AudioListener>();
        camera.AddComponent<CatMafiaMouseCamera>();
        SceneView.lastActiveSceneView?.FrameSelected();
        ApplyRequestedSceneChanges(scene);
        ApplyCandleLights(scene);
        EditorSceneManager.SaveScene(scene,ScenePath);
        CatMafiaCustomerSetup.Install();
        AssetDatabase.Refresh();
        Debug.Log("Built Cat mafia bar scene at " + ScenePath);
    }

    public static void EnsureCustomerEntry(Scene scene)
    {
        if (!scene.IsValid() || scene.name != "Cat mafia") return;
        var rootObject = Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(go => go && go.scene == scene && go.name == "Tavern Interior");
        var architectureObject = Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(go => go && go.scene == scene && go.name == "Architecture");
        if (!rootObject || !architectureObject) return;

        var wallPiece = Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(go => go && go.scene == scene && go.name == "Back wall left of door");
        var wallMaterial = wallPiece ? wallPiece.GetComponent<Renderer>()?.sharedMaterial : null;
        var oldDoor = Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(go => go && go.scene == scene && go.name == "Back door");
        var doorMaterial = oldDoor ? oldDoor.GetComponent<Renderer>()?.sharedMaterial : wallMaterial;

        if (!Resources.FindObjectsOfTypeAll<GameObject>().Any(go => go && go.scene == scene && go.name == "Front Wall Left of Entry"))
        {
            var architecture = architectureObject.transform;
            Cube(architecture, "Front Wall Left of Entry", new Vector3(-9.5f, 2.8f, -14.78f), new Vector3(1f, 5.8f, .35f), wallMaterial);
            Cube(architecture, "Front Wall Right of Entry", new Vector3(1.5f, 2.8f, -14.78f), new Vector3(17f, 5.8f, .35f), wallMaterial);
            Cube(architecture, "Front Door Lintel", new Vector3(-8f, 4.4f, -14.78f), new Vector3(2f, 2.6f, .35f), wallMaterial);
            Cube(architecture, "Front Door Frame Left", new Vector3(-9f, 1.5f, -14.55f), new Vector3(.16f, 3f, .18f), doorMaterial);
            Cube(architecture, "Front Door Frame Right", new Vector3(-7f, 1.5f, -14.55f), new Vector3(.16f, 3f, .18f), doorMaterial);
            Cube(architecture, "Front Door Frame Top", new Vector3(-8f, 3f, -14.55f), new Vector3(2.16f, .18f, .18f), doorMaterial);
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "Front Door (Open)";
            door.transform.SetParent(architecture, false);
            door.transform.position = new Vector3(-9f, 1.4f, -15.55f);
            door.transform.localScale = new Vector3(.12f, 2.8f, 2f);
            door.GetComponent<Renderer>().sharedMaterial = doorMaterial;
        }

        var navigation = Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(go => go && go.scene == scene && go.name == "Customer Navigation Points");
        if (!navigation)
        {
            navigation = new GameObject("Customer Navigation Points");
            navigation.transform.SetParent(rootObject.transform, false);
        }
        CreateNavigationPoint(scene, navigation.transform, "Customer Entrance", new Vector3(-8f, 0f, -16.2f));
        CreateNavigationPoint(scene, navigation.transform, "Doorway Interior Point", new Vector3(-8f, 0f, -14.15f));
        CreateNavigationPoint(scene, navigation.transform, "Bar Approach Point", new Vector3(-8f, 0f, -2.2f));

        var heroCamera = Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(go => go && go.scene == scene && go.name == "Cat Mafia — Hero Camera");
        if (heroCamera)
        {
            heroCamera.transform.position = new Vector3(8.3f, 8.5f, -13.8f);
            heroCamera.transform.LookAt(new Vector3(0f, 1.4f, -4.2f));
            var camera = heroCamera.GetComponent<Camera>();
            if (camera) camera.fieldOfView = 58f;
        }
    }

    public static void EnsureRoundTableSeats(Scene scene)
    {
        if (!scene.IsValid()) return;
        var stoolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Props + "Standard Stool.prefab");
        if (!stoolPrefab) { Debug.LogError("Missing Standard Stool prefab for round table seating."); return; }
        var objects = Resources.FindObjectsOfTypeAll<GameObject>().Where(go => go && go.scene == scene).ToArray();
        foreach (var table in objects.Where(go => go.name.StartsWith("Round Large Table")))
        {
            var tablePosition = table.transform.position;
            var tablesStools = objects.Where(go => go.name.StartsWith("Standard Stool") &&
                Vector2.Distance(new Vector2(go.transform.position.x, go.transform.position.z), new Vector2(tablePosition.x, tablePosition.z)) < 2.3f).ToArray();
            if (tablesStools.Length >= 4) continue;
            var fourthSeat = table.transform.TransformPoint(new Vector3(0, 0, 1.5f));
            if (tablesStools.Any(stool => Vector2.Distance(new Vector2(stool.transform.position.x, stool.transform.position.z), new Vector2(fourthSeat.x, fourthSeat.z)) < .35f)) continue;
            var instance = PrefabUtility.InstantiatePrefab(stoolPrefab, scene) as GameObject;
            if (!instance) continue;
            Undo.RegisterCreatedObjectUndo(instance, "Add fourth round table seat");
            instance.name = "Standard Stool";
            if (table.transform.parent) instance.transform.SetParent(table.transform.parent, true);
            instance.transform.SetPositionAndRotation(fourthSeat, table.transform.rotation * Quaternion.Euler(0, 180, 0));
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    static Transform CreateNavigationPoint(Scene scene, Transform parent, string name, Vector3 position)
    {
        var existing = Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(go => go && go.scene == scene && go.name == name);
        if (!existing)
        {
            existing = new GameObject(name);
            existing.transform.SetParent(parent, false);
            existing.transform.position = position;
        }
        existing.transform.position = position;
        return existing.transform;
    }

    [MenuItem("Tools/Cat Mafia/Apply Physics and Stool Spacing")]
    public static void ApplyRequestedUpdates()
    {
        var scene=SceneManager.GetActiveScene();
        if(!scene.IsValid() || scene.name!="Cat mafia")
        {
            Debug.LogError("Open the Cat mafia scene before applying its bar updates.");
            return;
        }

        ApplyRequestedSceneChanges(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene,string.IsNullOrEmpty(scene.path)?ScenePath:scene.path);
        Debug.Log("Updated Cat mafia: green rough balls, gravity for bottles and bartending tools, and bar stools moved closer to the counter.");
    }

    [MenuItem("Tools/Cat Mafia/Make Ground Rocky")]
    public static void MakeGroundRocky()
    {
        var scene=SceneManager.GetActiveScene();
        if(!scene.IsValid() || scene.name!="Cat mafia")
        {
            Debug.LogError("Open the Cat mafia scene before changing its floor.");
            return;
        }

        var floor=Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(go=>go && go.scene==scene && go.name=="Raised timber floor");
        if(!floor)
        {
            Debug.LogError("Could not find the Cat mafia floor.");
            return;
        }

        var renderer=floor.GetComponent<Renderer>();
        if(!renderer)
        {
            Debug.LogError("The Cat mafia floor has no renderer.");
            return;
        }

        Undo.RecordObject(renderer,"Make tavern floor rocky");
        renderer.sharedMaterial=RockyGroundMaterial();
        EditorUtility.SetDirty(renderer);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene,string.IsNullOrEmpty(scene.path)?ScenePath:scene.path);
        Debug.Log("Changed the tavern floor to a rough, dark cobblestone rock surface.");
    }

    [MenuItem("Tools/Cat Mafia/Light Candles")]
    public static void LightCandles()
    {
        var scene=SceneManager.GetActiveScene();
        if(!scene.IsValid() || scene.name!="Cat mafia")
        {
            Debug.LogError("Open the Cat mafia scene before lighting its candles.");
            return;
        }

        int count=ApplyCandleLights(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene,string.IsNullOrEmpty(scene.path)?ScenePath:scene.path);
        Debug.Log("Lit "+count+" candles with warm point lights and the project Fire_Effect prefab.");
    }

    [MenuItem("Tools/Cat Mafia/Enable Mouse Camera")]
    public static void EnableMouseCamera()
    {
        var scene=SceneManager.GetActiveScene();
        if(!scene.IsValid() || scene.name!="Cat mafia")
        {
            Debug.LogError("Open the Cat mafia scene before enabling mouse camera controls.");
            return;
        }

        var cam=Camera.main;
        if(!cam || cam.gameObject.scene!=scene)
        {
            Debug.LogError("Could not find the Cat mafia main camera.");
            return;
        }

        if(!cam.GetComponent<CatMafiaMouseCamera>())
            Undo.AddComponent<CatMafiaMouseCamera>(cam.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene,string.IsNullOrEmpty(scene.path)?ScenePath:scene.path);
        Debug.Log("Mouse camera enabled: hold right mouse and drag to orbit; use the wheel to zoom.");
    }

    static int ApplyCandleLights(Scene scene)
    {
        var candles=Resources.FindObjectsOfTypeAll<GameObject>()
            .Where(go=>go && go.scene==scene && go.name.StartsWith("Single Candle"))
            .ToArray();
        var firePrefab=AssetDatabase.LoadAssetAtPath<GameObject>(DungeonFireEffect);
        int count=0;
        foreach(var candle in candles)
        {
            var renderers=candle.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length==0) continue;
            var bounds=renderers[0].bounds;
            for(int i=1;i<renderers.Length;i++) bounds.Encapsulate(renderers[i].bounds);
            var position=bounds.center;
            position.y=bounds.max.y-.04f;

            var glow=candle.transform.Find("Candle Glow");
            GameObject lightObject;
            if(glow) lightObject=glow.gameObject;
            else
            {
                lightObject=new GameObject("Candle Glow");
                Undo.RegisterCreatedObjectUndo(lightObject,"Light candle");
                lightObject.transform.SetParent(candle.transform,true);
            }

            Undo.RecordObject(lightObject.transform,"Position candle light");
            lightObject.transform.position=position;
            var light=lightObject.GetComponent<Light>();
            if(!light) light=Undo.AddComponent<Light>(lightObject);
            Undo.RecordObject(light,"Tune candle light");
            light.type=LightType.Point;
            light.color=new Color(1f,.57f,.27f);
            light.intensity=1.25f;
            light.range=2.8f;
            light.shadows=LightShadows.None;
            light.renderMode=LightRenderMode.Auto;
            EditorUtility.SetDirty(light);

            if(!firePrefab)
            {
                Debug.LogWarning("Candle fire prefab is missing: "+DungeonFireEffect);
            }
            else if(!candle.transform.Find("Candle Fire Effect"))
            {
                var fireObject=PrefabUtility.InstantiatePrefab(firePrefab,scene) as GameObject;
                if(fireObject)
                {
                    Undo.RegisterCreatedObjectUndo(fireObject,"Add fire effect to candle");
                    fireObject.name="Candle Fire Effect";
                    fireObject.transform.SetParent(candle.transform,false);
                    fireObject.transform.localPosition=candle.transform.InverseTransformPoint(position);
                    fireObject.transform.localRotation=Quaternion.identity;
                    fireObject.transform.localScale=Vector3.one*.9f;
                }
            }
            count++;
        }
        return count;
    }

    static void ApplyRequestedSceneChanges(Scene scene)
    {
        var objects=Resources.FindObjectsOfTypeAll<GameObject>()
            .Where(go=>go && go.scene==scene)
            .ToArray();

        GameObject firstWell=null;
        float bestDistance=float.MaxValue;
        var expectedWellPosition=new Vector3(-2.05f,1.39f,3.52f);
        foreach(var go in objects)
        {
            if(!go.name.StartsWith("Ice well bottom")) continue;
            float distance=(go.transform.position-expectedWellPosition).sqrMagnitude;
            if(distance<bestDistance){bestDistance=distance;firstWell=go;}
        }

        var greenBalls=GreenBallsMaterial();
        Vector3 wellPosition=firstWell?firstWell.transform.position:expectedWellPosition;
        int ballCount=0, dynamicCount=0, stoolCount=0;
        foreach(var go in objects)
        {
            if(go.name.StartsWith("Ice cubes") &&
               Vector2.Distance(new Vector2(go.transform.position.x,go.transform.position.z),new Vector2(wellPosition.x,wellPosition.z))<1.15f)
            {
                foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    Undo.RecordObject(renderer,"Color ice well balls green");
                    renderer.sharedMaterial=greenBalls;
                }
                ballCount++;
            }

            if(go.name.StartsWith("Tall Stool"))
            {
                Undo.RecordObject(go.transform,"Move bar stools closer to counter");
                var position=go.transform.position;
                position.z=-.65f;
                go.transform.position=position;
                stoolCount++;
            }

            if(IsGravityProp(go.name))
            {
                AddGravityPhysics(go);
                dynamicCount++;
            }
        }

        Debug.Log("Applied bar updates to "+ballCount+" balls, "+dynamicCount+" bottles/tools and "+stoolCount+" bar stools.");
    }

    static Material RockyGroundMaterial()
    {
        const string texturePath="Assets/Materials/Cat Mafia Rocky Ground.png";
        const string materialPath="Assets/Materials/Cat Mafia Rocky Ground.mat";
        Directory.CreateDirectory("Assets/Materials");

        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if(!texture)
        {
            var generated=GenerateRockTexture();
            File.WriteAllBytes(texturePath,generated.EncodeToPNG());
            Object.DestroyImmediate(generated);
            AssetDatabase.Refresh();
            var importer=AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if(importer)
            {
                importer.wrapMode=TextureWrapMode.Repeat;
                importer.filterMode=FilterMode.Bilinear;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled=true;
                importer.SaveAndReimport();
            }
            texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        }

        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(!material)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) shader=Shader.Find("Standard");
            material=new Material(shader){name="Cat Mafia Rocky Ground"};
            AssetDatabase.CreateAsset(material,materialPath);
        }

        material.color=Color.white;
        material.mainTexture=texture;
        material.mainTextureScale=new Vector2(5f,5f);
        if(material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness",.12f);
        if(material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness",.12f);
        if(material.HasProperty("_Metallic")) material.SetFloat("_Metallic",0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D GenerateRockTexture()
    {
        const int size=512;
        const int cells=12;
        var pixels=new Color32[size*size];
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Cat Mafia Rocky Ground"};
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++)
        {
            float gx=(x+.5f)/size*cells;
            float gy=(y+.5f)/size*cells;
            int baseX=Mathf.FloorToInt(gx), baseY=Mathf.FloorToInt(gy);
            float nearest=float.MaxValue, second=float.MaxValue;
            int stoneX=0, stoneY=0;
            for(int oy=-1;oy<=1;oy++)
            for(int ox=-1;ox<=1;ox++)
            {
                int cellX=baseX+ox, cellY=baseY+oy;
                int hashX=((cellX%cells)+cells)%cells, hashY=((cellY%cells)+cells)%cells;
                float centerX=cellX+.5f+(RockHash(hashX,hashY,1)-.5f)*.42f;
                float centerY=cellY+.5f+(RockHash(hashX,hashY,2)-.5f)*.42f;
                float dx=gx-centerX, dy=gy-centerY;
                float distance=dx*dx+dy*dy;
                if(distance<nearest){second=nearest;nearest=distance;stoneX=hashX;stoneY=hashY;}
                else if(distance<second) second=distance;
            }

            float edge=Mathf.Sqrt(second)-Mathf.Sqrt(nearest);
            float edgeLight=Mathf.SmoothStep(0f,.105f,edge);
            float stoneTone=.31f+RockHash(stoneX,stoneY,3)*.16f;
            float grain=Mathf.Sin((x*11f+y*7f)*(Mathf.PI*2f/size))*Mathf.Sin((y*13f-x*5f)*(Mathf.PI*2f/size))*.035f;
            float tone=Mathf.Lerp(stoneTone*.42f,stoneTone+grain,edgeLight);
            float variation=RockHash(stoneX,stoneY,4);
            byte r=(byte)Mathf.Clamp(Mathf.RoundToInt((tone*(.96f+variation*.10f))*255f),0,255);
            byte g=(byte)Mathf.Clamp(Mathf.RoundToInt((tone*(.99f+variation*.07f))*255f),0,255);
            byte b=(byte)Mathf.Clamp(Mathf.RoundToInt((tone*(1.02f-variation*.04f))*255f),0,255);
            pixels[y*size+x]=new Color32(r,g,b,255);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false,false);
        return texture;
    }

    static float RockHash(int x,int y,int salt)
    {
        unchecked
        {
            int hash=x*374761393+y*668265263+salt*1442695041;
            hash=(hash^(hash>>13))*1274126177;
            hash^=hash>>16;
            return (hash&0x7fffffff)/(float)int.MaxValue;
        }
    }

    static Material GreenBallsMaterial()
    {
        const string path="Assets/Materials/Cat Mafia Green Rough Balls.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material)
        {
            Directory.CreateDirectory("Assets/Materials");
            AssetDatabase.Refresh();
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) shader=Shader.Find("Standard");
            material=new Material(shader){name="Cat Mafia Green Rough Balls"};
            AssetDatabase.CreateAsset(material,path);
        }

        material.color=new Color(.18f,.62f,.14f,1f);
        if(material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness",.08f);
        if(material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness",.08f);
        if(material.HasProperty("_Metallic")) material.SetFloat("_Metallic",0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static bool IsGravityProp(string name)
    {
        return name.StartsWith("Thin Wine Bottle") || name=="Fat Mead Jug" || name.StartsWith("Potion_") ||
            name=="Cocktail shaker" || name=="Shaker cap" || name=="Mixing tin" || name=="Bar spoon handle" || name=="Jigger";
    }

    static void AddGravityPhysics(GameObject target)
    {
        var body=target.GetComponent<Rigidbody>();
        if(!body) body=Undo.AddComponent<Rigidbody>(target);
        body.useGravity=true;
        body.isKinematic=false;
        body.mass=.5f;
        body.interpolation=RigidbodyInterpolation.Interpolate;

        if(target.GetComponentsInChildren<Collider>(true).Length==0)
        {
            var renderers=target.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length>0)
            {
                var bounds=renderers[0].bounds;
                for(int i=1;i<renderers.Length;i++) bounds.Encapsulate(renderers[i].bounds);
                var collider=Undo.AddComponent<BoxCollider>(target);
                collider.center=target.transform.InverseTransformPoint(bounds.center);
                var size=target.transform.InverseTransformVector(bounds.size);
                collider.size=new Vector3(Mathf.Max(.05f,Mathf.Abs(size.x)),Mathf.Max(.05f,Mathf.Abs(size.y)),Mathf.Max(.05f,Mathf.Abs(size.z)));
            }
            else Undo.AddComponent<SphereCollider>(target);
        }
    }

    static Transform Group(string name){var o=new GameObject(name);o.transform.SetParent(root);return o.transform;}
    static Material MakeMat(string name,Color color,Color? emission=null){var s=Shader.Find("Universal Render Pipeline/Lit");if(s==null)s=Shader.Find("Standard");var m=new Material(s);m.name=name;m.color=color;if(emission.HasValue){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission.Value);}return m;}
    static void Cube(Transform p,string n,Vector3 pos,Vector3 scale,Material m,float rx=0,float ry=0,float rz=0){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;o.transform.SetParent(p);o.transform.position=pos;o.transform.rotation=Quaternion.Euler(rx,ry,rz);o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=m;}
    static void Sphere(Transform p,string n,Vector3 pos,Vector3 scale,Material m){var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name=n;o.transform.SetParent(p);o.transform.position=pos;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=m;}
    static void Cylinder(Transform p,string n,Vector3 pos,Vector3 scale,Material m,float rx=0,float ry=0,float rz=0){var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name=n;o.transform.SetParent(p);o.transform.position=pos;o.transform.rotation=Quaternion.Euler(rx,ry,rz);o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=m;}
    static void Text(Transform p,string value,Vector3 pos,float size,Material mat,TextAnchor anchor){var o=new GameObject(value);o.transform.SetParent(p);o.transform.position=pos;var t=o.AddComponent<TextMesh>();t.text=value;t.fontSize=100;t.characterSize=size/1.3f;t.anchor=anchor;t.alignment=TextAlignment.Center;t.color=mat.color;t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");o.transform.rotation=Quaternion.identity;}
    static void PointLight(Transform p,string n,Vector3 pos,Color c,float power,float range){var o=new GameObject(n);o.transform.SetParent(p);o.transform.position=pos;var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.intensity=power;l.range=range;l.shadows=LightShadows.Soft;}
    static void Prefab(string name,Transform parent,Vector3 pos,float yaw=0){PrefabAt(Props+name+".prefab",parent,pos,yaw);}
    static void PrefabAt(string path,Transform parent,Vector3 pos,float yaw=0){var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!asset){Debug.LogWarning("Missing prefab: "+path);return;}var o=(GameObject)PrefabUtility.InstantiatePrefab(asset);o.name=Path.GetFileNameWithoutExtension(path);o.transform.SetParent(parent);o.transform.position=pos;o.transform.rotation=Quaternion.Euler(0,yaw,0);if(o.name=="Bar Counter")o.transform.localScale=new Vector3(2.2f,1f,1.25f);}
}










