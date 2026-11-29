using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>
/// Tools > Perfect Heist 3D > Build Level Scene: builds the whole level into the open scene
/// (Terrain, store, street, burglar, guards, game objects and night lighting) and saves it.
/// Materials and the terrain data are saved as assets under Assets/Level.
/// Running it again replaces what it built before, so the values in the Inspector of
/// TerrainBuilder / StoreBuilder / StreetBuilder can also be changed and rebuilt one by one.
/// </summary>
static class LevelSceneBuilder
{
    const string LevelFolder = "Assets/Level";
    const string MaterialFolder = "Assets/Level/Materials";
    const string TerrainDataPath = "Assets/Level/JewelryHill.asset";
    const int CharacterLayer = 2; // "Ignore Raycast": guards' sight and the NavMesh skip the characters

    static readonly string[] BuiltRoots = { "Terrain", "Store", "Street", "Burglar", "Guards", "Game", "Moon", "Directional Light" };

    /// <summary>
    /// Lets a script outside Unity ask for a rebuild: if the file Temp/BuildLevelScene.request
    /// exists after scripts reload, the level is built once and the file is deleted.
    /// </summary>
    [InitializeOnLoadMethod]
    static void BuildIfRequested()
    {
        const string request = "Temp/BuildLevelScene.request";
        if (!File.Exists(request)) return;
        File.Delete(request);
        EditorApplication.delayCall += Build;
    }

    [MenuItem("Tools/Perfect Heist 3D/Build Level Scene")]
    static void Build()
    {
        Directory.CreateDirectory(MaterialFolder);
        LevelMaterials.Factory = SaveMaterial;
        try
        {
            foreach (string name in BuiltRoots)
            {
                GameObject old = GameObject.Find(name);
                if (old != null) Object.DestroyImmediate(old);
            }

            TerrainBuilder terrain = BuildTerrain();
            TerrainShapeSettings shape = terrain.shape;

            var store = new GameObject("Store").AddComponent<StoreBuilder>();
            store.transform.position = new Vector3(shape.storeCenter.x, shape.streetHeight, shape.storeCenter.y);
            store.halfSize = shape.storeHalfSize;
            store.floorHeight = shape.floorHeight;
            store.Build();

            var street = new GameObject("Street").AddComponent<StreetBuilder>();
            street.terrain = terrain;
            street.Build();

            GameObject burglar = BuildBurglar(street);
            Camera camera = SetUpCamera(burglar);
            burglar.GetComponent<PlayerMover>().cameraTransform = camera.transform;

            Transform guardRoot = new GameObject("Guards").transform;
            GuardController outside = BuildGuard(guardRoot, "Guard (Outside)", street.outsidePatrolMarkers[0].position, burglar);
            GuardController ground = BuildGuard(guardRoot, "Guard (Ground Floor)", store.groundPatrolMarkers[0].position, burglar);
            GuardController upper = BuildGuard(guardRoot, "Guard (Upper Floor)", store.upperPatrolMarkers[0].position, burglar);

            BuildGame(terrain, store, street, burglar, camera, outside, ground, upper);
            SetUpLighting();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("Perfect Heist 3D: level scene built and saved.");
        }
        finally
        {
            LevelMaterials.Factory = null;
        }
    }

    // ---------- Terrain ----------

    static TerrainBuilder BuildTerrain()
    {
        TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
        if (data == null)
        {
            data = new TerrainData();
            AssetDatabase.CreateAsset(data, TerrainDataPath);
        }

        GameObject go = Terrain.CreateTerrainGameObject(data);
        go.name = "Terrain";
        Terrain terrain = go.GetComponent<Terrain>();
        terrain.materialTemplate = SaveTerrainMaterial();
        terrain.drawInstanced = false;

        TerrainBuilder builder = go.AddComponent<TerrainBuilder>();
        builder.Build();

        // Keep the generated layers and their textures inside the terrain data asset.
        foreach (TerrainLayer layer in data.terrainLayers)
        {
            if (AssetDatabase.Contains(layer)) continue;
            AssetDatabase.AddObjectToAsset(layer.diffuseTexture, data);
            AssetDatabase.AddObjectToAsset(layer, data);
        }
        EditorUtility.SetDirty(data);
        return builder;
    }

    static Material SaveTerrainMaterial()
    {
        string path = MaterialFolder + "/Terrain.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static Material SaveMaterial(string name, Color color, Color emission, bool transparent)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        LevelMaterials.Setup(m, name, color, emission, transparent);
        if (isNew) AssetDatabase.CreateAsset(m, path);
        else EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Characters ----------

    static GameObject BuildBurglar(StreetBuilder street)
    {
        var go = new GameObject("Burglar");
        go.transform.SetPositionAndRotation(street.playerStartMarker.position + Vector3.up * 0.1f, Quaternion.identity);

        CharacterController cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;
        cc.slopeLimit = 50f;

        Transform body = new GameObject("Body").transform;
        body.SetParent(go.transform, false);
        Material suit = LevelMaterials.Get("Burglar Suit", new Color(0.08f, 0.08f, 0.1f));
        Material hat = LevelMaterials.Get("Burglar Beanie", new Color(0.55f, 0.1f, 0.12f));
        Material skin = LevelMaterials.Get("Skin", new Color(0.85f, 0.65f, 0.5f));
        Material bag = LevelMaterials.Get("Loot Bag", new Color(0.45f, 0.38f, 0.25f));
        Shapes.Make(PrimitiveType.Capsule, "Torso", body, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), suit, false);
        Shapes.Make(PrimitiveType.Sphere, "Face", body, new Vector3(0f, 1.55f, 0.18f), new Vector3(0.38f, 0.3f, 0.2f), skin, false);
        Shapes.Make(PrimitiveType.Sphere, "Beanie", body, new Vector3(0f, 1.72f, 0f), new Vector3(0.48f, 0.3f, 0.48f), hat, false);
        Shapes.Make(PrimitiveType.Sphere, "Bag", body, new Vector3(0f, 1.05f, -0.38f), new Vector3(0.5f, 0.6f, 0.35f), bag, false);

        PlayerMover mover = go.AddComponent<PlayerMover>();
        mover.body = body;
        go.AddComponent<PlayerNoise>();
        go.AddComponent<LootCollector>();
        SetLayer(go, CharacterLayer);
        return go;
    }

    static Camera SetUpCamera(GameObject burglar)
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
        }
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.03f, 0.04f, 0.09f);
        camera.farClipPlane = 300f;
        camera.nearClipPlane = 0.1f;

        ThirdPersonCamera follow = camera.GetComponent<ThirdPersonCamera>();
        if (follow == null) follow = camera.gameObject.AddComponent<ThirdPersonCamera>();
        follow.target = burglar.transform;
        camera.transform.SetPositionAndRotation(burglar.transform.position + new Vector3(0f, 3.5f, -5f), Quaternion.Euler(20f, 0f, 0f));
        return camera;
    }

    static GuardController BuildGuard(Transform parent, string name, Vector3 position, GameObject burglar)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        Material uniform = LevelMaterials.Get("Guard Uniform", new Color(0.12f, 0.2f, 0.45f));
        Material cap = LevelMaterials.Get("Guard Cap", new Color(0.05f, 0.06f, 0.1f));
        Material skin = LevelMaterials.Get("Skin", new Color(0.85f, 0.65f, 0.5f));
        Material torch = LevelMaterials.Get("Flashlight", new Color(0.8f, 0.8f, 0.7f), new Color(1f, 1f, 0.8f));
        Shapes.Make(PrimitiveType.Capsule, "Torso", go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.75f, 0.9f, 0.75f), uniform, false);
        Shapes.Make(PrimitiveType.Sphere, "Face", go.transform, new Vector3(0f, 1.6f, 0.2f), new Vector3(0.38f, 0.3f, 0.2f), skin, false);
        Shapes.Make(PrimitiveType.Cylinder, "Cap", go.transform, new Vector3(0f, 1.82f, 0f), new Vector3(0.5f, 0.08f, 0.5f), cap, false);
        Shapes.Make(PrimitiveType.Cube, "Cap Visor", go.transform, new Vector3(0f, 1.77f, 0.27f), new Vector3(0.4f, 0.04f, 0.2f), cap, false);
        Shapes.Make(PrimitiveType.Cylinder, "Flashlight Body", go.transform, new Vector3(0.3f, 1.25f, 0.35f), new Vector3(0.08f, 0.15f, 0.08f), torch, false)
              .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        var lightGo = new GameObject("Flashlight Beam");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0.3f, 1.35f, 0.5f);
        lightGo.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        Light beam = lightGo.AddComponent<Light>();
        beam.type = LightType.Spot;
        beam.range = 16f;
        beam.spotAngle = 75f;
        beam.innerSpotAngle = 40f;
        beam.intensity = 6f;
        beam.shadows = LightShadows.None;

        var iconGo = new GameObject("Alert Icon");
        iconGo.transform.SetParent(go.transform, false);
        iconGo.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        TextMesh icon = iconGo.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        icon.font = font;
        iconGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        icon.fontSize = 64;
        icon.characterSize = 0.08f;
        icon.anchor = TextAnchor.MiddleCenter;
        icon.fontStyle = FontStyle.Bold;

        NavMeshAgent agent = go.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f;
        agent.height = 1.8f;
        agent.angularSpeed = 360f;
        agent.acceleration = 14f;
        agent.stoppingDistance = 0.3f;
        agent.enabled = false;

        go.AddComponent<GuardSenses>();
        GuardController guard = go.AddComponent<GuardController>();
        guard.player = burglar.GetComponent<PlayerMover>();
        guard.playerNoise = burglar.GetComponent<PlayerNoise>();

        GuardAlertIcon alert = go.AddComponent<GuardAlertIcon>();
        alert.guard = guard;
        alert.icon = icon;
        alert.flashlight = beam;

        SetLayer(go, CharacterLayer);
        return guard;
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
    }

    // ---------- Game ----------

    static void BuildGame(TerrainBuilder terrain, StoreBuilder store, StreetBuilder street, GameObject burglar, Camera camera,
                          GuardController outside, GuardController ground, GuardController upper)
    {
        var game = new GameObject("Game");

        NavMeshSurface surface = game.AddComponent<NavMeshSurface>();
        Rect area = street.playArea;
        surface.collectObjects = CollectObjects.Volume;
        surface.center = new Vector3(area.center.x, 15f, area.center.y);
        surface.size = new Vector3(area.width, 40f, area.height);
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~(1 << CharacterLayer);

        LevelRandomizer randomizer = game.AddComponent<LevelRandomizer>();
        randomizer.terrain = terrain.GetComponent<Terrain>();
        randomizer.terrainShape = terrain;
        randomizer.store = store;
        randomizer.street = street;
        randomizer.navMesh = surface;
        randomizer.templateMaterial = LevelMaterials.Get("Template", Color.white);
        randomizer.guards.Add(new GuardAssignment { guard = outside, zone = GuardZone.Outside });
        randomizer.guards.Add(new GuardAssignment { guard = ground, zone = GuardZone.GroundFloor });
        randomizer.guards.Add(new GuardAssignment { guard = upper, zone = GuardZone.UpperFloor });

        HeistGame heist = game.AddComponent<HeistGame>();
        heist.player = burglar.GetComponent<PlayerMover>();
        heist.collector = burglar.GetComponent<LootCollector>();
        heist.playerCamera = camera.GetComponent<ThirdPersonCamera>();
        heist.randomizer = randomizer;
        heist.van = street.vanMarker;

        HeistHud hud = game.AddComponent<HeistHud>();
        hud.game = heist;
        hud.collector = heist.collector;
        hud.randomizer = randomizer;
    }

    // ---------- Light ----------

    static void SetUpLighting()
    {
        var moon = new GameObject("Moon").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.55f, 0.65f, 1f);
        moon.intensity = 0.45f;
        moon.shadows = LightShadows.None; // shadow maps break in some WebGL browsers (black screen)
        moon.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.27f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.09f);
        RenderSettings.sun = moon;
    }
}
