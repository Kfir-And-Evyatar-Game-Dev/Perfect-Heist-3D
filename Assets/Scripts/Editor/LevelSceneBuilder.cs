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

    // ---------- Burglar model (meters, from the feet) ----------
    const float SpawnLift = 0.1f;                 // start a little above the ground so the controller does not stick
    const float BodyHeight = 1.8f, BodyRadius = 0.35f, StepOffset = 0.35f, SlopeLimit = 50f;
    static readonly Vector3 TorsoCenter = new Vector3(0f, 0.9f, 0f);
    static readonly Vector3 BurglarTorsoSize = new Vector3(0.7f, 0.9f, 0.7f);
    static readonly Vector3 BurglarFaceCenter = new Vector3(0f, 1.55f, 0.18f);
    static readonly Vector3 FaceSize = new Vector3(0.38f, 0.3f, 0.2f);
    static readonly Vector3 BeanieCenter = new Vector3(0f, 1.72f, 0f), BeanieSize = new Vector3(0.48f, 0.3f, 0.48f);
    static readonly Vector3 BagCenter = new Vector3(0f, 1.05f, -0.38f), BagSize = new Vector3(0.5f, 0.6f, 0.35f);
    static readonly Color SuitColor = new Color(0.08f, 0.08f, 0.1f);
    static readonly Color BeanieColor = new Color(0.55f, 0.1f, 0.12f);
    static readonly Color SkinColor = new Color(0.85f, 0.65f, 0.5f);
    static readonly Color BagColor = new Color(0.45f, 0.38f, 0.25f);

    // ---------- Camera ----------
    static readonly Color NightSky = new Color(0.03f, 0.04f, 0.09f);
    const float CameraFar = 300f, CameraNear = 0.1f;
    static readonly Vector3 CameraStartOffset = new Vector3(0f, 3.5f, -5f);
    const float CameraStartPitch = 20f;

    // ---------- Guard model ----------
    static readonly Vector3 GuardTorsoSize = new Vector3(0.75f, 0.9f, 0.75f);
    static readonly Vector3 GuardFaceCenter = new Vector3(0f, 1.6f, 0.2f);
    static readonly Vector3 CapCenter = new Vector3(0f, 1.82f, 0f), CapSize = new Vector3(0.5f, 0.08f, 0.5f);
    static readonly Vector3 VisorCenter = new Vector3(0f, 1.77f, 0.27f), VisorSize = new Vector3(0.4f, 0.04f, 0.2f);
    static readonly Vector3 FlashlightCenter = new Vector3(0.3f, 1.25f, 0.35f), FlashlightSize = new Vector3(0.08f, 0.15f, 0.08f);
    static readonly Vector3 BeamStart = new Vector3(0.3f, 1.35f, 0.5f);
    const float BeamDownTilt = 12f;
    const float BeamRange = 16f, BeamAngle = 75f, BeamInnerAngle = 40f, BeamIntensity = 6f;
    const float IconHeight = 2.5f;
    const int IconFontSize = 64;
    const float IconCharacterSize = 0.08f;
    const float AgentRadius = 0.4f, AgentHeight = 1.8f, AgentTurnSpeed = 360f, AgentAcceleration = 14f, AgentStoppingDistance = 0.3f;
    static readonly Color UniformColor = new Color(0.12f, 0.2f, 0.45f);
    static readonly Color CapColor = new Color(0.05f, 0.06f, 0.1f);
    static readonly Color FlashlightColor = new Color(0.8f, 0.8f, 0.7f), FlashlightGlow = new Color(1f, 1f, 0.8f);
    static readonly Vector3 LieDown = new Vector3(90f, 0f, 0f); // turns a standing cylinder on its side

    // ---------- NavMesh volume (around the play area) ----------
    const float NavMeshCenterHeight = 15f, NavMeshHeight = 40f;

    // ---------- Night lighting ----------
    static readonly Color MoonColor = new Color(0.55f, 0.65f, 1f);
    const float MoonIntensity = 0.45f;
    static readonly Vector3 MoonAngle = new Vector3(45f, -35f, 0f);
    static readonly Color AmbientColor = new Color(0.16f, 0.18f, 0.27f);
    const float FogDensity = 0.012f;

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
        go.transform.SetPositionAndRotation(street.playerStartMarker.position + Vector3.up * SpawnLift, Quaternion.identity);

        CharacterController cc = go.AddComponent<CharacterController>();
        cc.height = BodyHeight;
        cc.radius = BodyRadius;
        cc.center = Vector3.up * (BodyHeight / 2f);
        cc.stepOffset = StepOffset;
        cc.slopeLimit = SlopeLimit;

        Transform body = new GameObject("Body").transform;
        body.SetParent(go.transform, false);
        Material suit = LevelMaterials.Get("Burglar Suit", SuitColor);
        Material hat = LevelMaterials.Get("Burglar Beanie", BeanieColor);
        Material skin = LevelMaterials.Get("Skin", SkinColor);
        Material bag = LevelMaterials.Get("Loot Bag", BagColor);
        Shapes.Make(PrimitiveType.Capsule, "Torso", body, TorsoCenter, BurglarTorsoSize, suit, false);
        Shapes.Make(PrimitiveType.Sphere, "Face", body, BurglarFaceCenter, FaceSize, skin, false);
        Shapes.Make(PrimitiveType.Sphere, "Beanie", body, BeanieCenter, BeanieSize, hat, false);
        Shapes.Make(PrimitiveType.Sphere, "Bag", body, BagCenter, BagSize, bag, false);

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
        camera.backgroundColor = NightSky;
        camera.farClipPlane = CameraFar;
        camera.nearClipPlane = CameraNear;

        ThirdPersonCamera follow = camera.GetComponent<ThirdPersonCamera>();
        if (follow == null) follow = camera.gameObject.AddComponent<ThirdPersonCamera>();
        follow.target = burglar.transform;
        camera.transform.SetPositionAndRotation(burglar.transform.position + CameraStartOffset, Quaternion.Euler(CameraStartPitch, 0f, 0f));
        return camera;
    }

    static GuardController BuildGuard(Transform parent, string name, Vector3 position, GameObject burglar)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        Material uniform = LevelMaterials.Get("Guard Uniform", UniformColor);
        Material cap = LevelMaterials.Get("Guard Cap", CapColor);
        Material skin = LevelMaterials.Get("Skin", SkinColor);
        Material torch = LevelMaterials.Get("Flashlight", FlashlightColor, FlashlightGlow);
        Shapes.Make(PrimitiveType.Capsule, "Torso", go.transform, TorsoCenter, GuardTorsoSize, uniform, false);
        Shapes.Make(PrimitiveType.Sphere, "Face", go.transform, GuardFaceCenter, FaceSize, skin, false);
        Shapes.Make(PrimitiveType.Cylinder, "Cap", go.transform, CapCenter, CapSize, cap, false);
        Shapes.Make(PrimitiveType.Cube, "Cap Visor", go.transform, VisorCenter, VisorSize, cap, false);
        Shapes.Make(PrimitiveType.Cylinder, "Flashlight Body", go.transform, FlashlightCenter, FlashlightSize, torch, false)
              .transform.localRotation = Quaternion.Euler(LieDown);

        var lightGo = new GameObject("Flashlight Beam");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = BeamStart;
        lightGo.transform.localRotation = Quaternion.Euler(BeamDownTilt, 0f, 0f);
        Light beam = lightGo.AddComponent<Light>();
        beam.type = LightType.Spot;
        beam.range = BeamRange;
        beam.spotAngle = BeamAngle;
        beam.innerSpotAngle = BeamInnerAngle;
        beam.intensity = BeamIntensity;
        beam.shadows = LightShadows.None;

        var iconGo = new GameObject("Alert Icon");
        iconGo.transform.SetParent(go.transform, false);
        iconGo.transform.localPosition = Vector3.up * IconHeight;
        TextMesh icon = iconGo.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        icon.font = font;
        iconGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        icon.fontSize = IconFontSize;
        icon.characterSize = IconCharacterSize;
        icon.anchor = TextAnchor.MiddleCenter;
        icon.fontStyle = FontStyle.Bold;

        NavMeshAgent agent = go.AddComponent<NavMeshAgent>();
        agent.radius = AgentRadius;
        agent.height = AgentHeight;
        agent.angularSpeed = AgentTurnSpeed;
        agent.acceleration = AgentAcceleration;
        agent.stoppingDistance = AgentStoppingDistance;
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
        surface.center = new Vector3(area.center.x, NavMeshCenterHeight, area.center.y);
        surface.size = new Vector3(area.width, NavMeshHeight, area.height);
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
        moon.color = MoonColor;
        moon.intensity = MoonIntensity;
        moon.shadows = LightShadows.None; // shadow maps break in some WebGL browsers (black screen)
        moon.transform.rotation = Quaternion.Euler(MoonAngle);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = AmbientColor;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = FogDensity;
        RenderSettings.fogColor = NightSky;
        RenderSettings.sun = moon;
    }
}
