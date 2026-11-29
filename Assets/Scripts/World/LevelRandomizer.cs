using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

/// <summary>Where a guard works: outside, on the ground floor or on the upper floor.</summary>
public enum GuardZone { Outside, GroundFloor, UpperFloor }

[Serializable]
public class GuardAssignment
{
    public GuardController guard;
    public GuardZone zone;
}

/// <summary>
/// Random level generation. From one seed it decides, every time the level loads:
/// where trees, bushes and rocks grow (cover to hide behind), which display cases hold jewels,
/// where the safe with the diamond stands, and the patrol route of every guard.
/// Then it bakes the NavMesh at runtime (the vegetation changes where guards can walk)
/// and starts the guards. The same seed always gives the same layout.
/// </summary>
[DefaultExecutionOrder(-50)]
public class LevelRandomizer : MonoBehaviour
{
    [Tooltip("The layout's seed. 0 = a new random layout every time the level starts.")]
    public int seed;

    [Header("Level parts")]
    public Terrain terrain;
    public TerrainBuilder terrainShape;
    public StoreBuilder store;
    public StreetBuilder street;
    public NavMeshSurface navMesh;
    [Tooltip("A saved Lit material that runtime materials are copied from.")]
    public Material templateMaterial;

    [Header("Guards")]
    public List<GuardAssignment> guards = new List<GuardAssignment>();
    [Tooltip("Smallest and largest number of points in a patrol route.")]
    public Vector2Int routeLength = new Vector2Int(3, 5);

    [Header("Loot")]
    [Tooltip("Smallest and largest number of display cases with jewels.")]
    public Vector2Int jewelCount = new Vector2Int(3, 5);
    public Vector2Int jewelValue = new Vector2Int(800, 2500);
    public int diamondValue = 25000;
    public Color[] jewelColors =
    {
        new Color(0.9f, 0.1f, 0.2f), new Color(0.1f, 0.8f, 0.3f), new Color(0.2f, 0.4f, 1f), new Color(1f, 0.8f, 0.2f),
    };
    public Color diamondColor = new Color(0.6f, 0.95f, 1f);

    [Header("Vegetation (cover)")]
    public int treeCount = 45;
    public int bushCount = 45;
    public int rockCount = 20;
    [Tooltip("Smallest distance between two plants or rocks (meters).")]
    public float minSpacing = 3f;
    [Tooltip("No cover steeper than this (degrees).")]
    public float maxSlope = 30f;
    [Tooltip("Keeps cover this far from patrol points, doors and the van.")]
    public float keepClear = 2.5f;
    public Color trunkColor = new Color(0.3f, 0.2f, 0.12f);
    public Color leafColor = new Color(0.12f, 0.28f, 0.12f);
    public Color bushColor = new Color(0.15f, 0.32f, 0.14f);
    public Color rockColor = new Color(0.38f, 0.38f, 0.4f);

    // ---------- Fixed sizes of the generated models (meters) ----------
    const int MaxSeed = 100000;
    const int IgnoreRaycastLayer = 2;                // loot is not seen by raycasts or the NavMesh
    const float JewelSize = 0.22f;
    const float DiamondSize = 0.35f;
    const float GemGlow = 1.2f;                      // emission = gem color x this
    static readonly Vector3 GemTilt = new Vector3(45f, 0f, 45f); // stands the cube on a corner, like a cut gem
    static readonly Vector3 SafeBodyCenter = new Vector3(0f, 0.65f, 0f);
    static readonly Vector3 SafeBodySize = new Vector3(1f, 1.3f, 0.9f);
    static readonly Vector3 SafeDoorCenter = new Vector3(0f, 0.65f, 0.47f);
    static readonly Vector3 SafeDoorSize = new Vector3(0.85f, 1.1f, 0.06f);
    static readonly Vector3 DiamondInFrontOfSafe = new Vector3(0f, 1f, 0.8f);
    static readonly Color SafeDoorColor = new Color(0.12f, 0.13f, 0.15f);

    const float AreaInset = 1f;                      // keep cover this far inside the play-area walls
    const float StoreMargin = 3f;                    // no cover this close to the store
    const float PathMargin = 3f;                     // no cover this close to the hill path
    const float BackDoorClearFactor = 2f;            // the back door gets keepClear x this

    const float TreeMinHeight = 1.8f, TreeExtraHeight = 1.4f;
    const float CrownMinSize = 2.2f, CrownExtraSize = 1.5f;
    const float TrunkRadius = 0.35f;
    const float CrownLift = 0.35f;                   // crown center above the trunk top (x crown size)
    const float CrownTopLift = 0.8f, CrownTopScale = 0.65f;
    static readonly Vector2 CrownTopOffset = new Vector2(0.3f, 0.2f);
    const float BushMinWidth = 1.3f, BushExtraWidth = 0.9f;
    const float BushMinHeight = 1.1f, BushExtraHeight = 0.5f;
    const float BushCenterHeight = 0.45f;            // x bush height, so the bush sinks a little into the ground
    const float RockMinSize = 0.6f, RockExtraSize = 1.1f;
    const float RockLength = 1.3f, RockHeight = 0.8f, RockCenterHeight = 0.3f;
    const float RockMaxTilt = 20f;
    const float FullTurn = 360f;

    /// <summary>Set before reloading the scene to force a seed (Retry / New layout).</summary>
    public static int? NextSeed;

    /// <summary>The seed used for the current layout (shown on screen).</summary>
    public int Seed { get; private set; }

    public static int NewSeed() => UnityEngine.Random.Range(1, MaxSeed);

    readonly List<Vector3> keepClearPoints = new List<Vector3>();
    Transform generated;

    void Awake()
    {
        Seed = NextSeed ?? (seed != 0 ? seed : NewSeed());
        NextSeed = null;
        var rng = new System.Random(Seed);
        LevelMaterials.Factory = null;
        LevelMaterials.Template = templateMaterial;

        generated = new GameObject("Generated (seed " + Seed + ")").transform;
        generated.SetParent(transform, false);

        CollectKeepClearPoints();
        PlaceJewels(rng);
        PlaceSafeAndDiamond(rng);
        AssignRoutes(rng);
        PlaceCover(rng);
    }

    void Start()
    {
        navMesh.BuildNavMesh();
        foreach (GuardAssignment a in guards) if (a.guard != null) a.guard.Activate();
    }

    void CollectKeepClearPoints()
    {
        keepClearPoints.Clear();
        foreach (Transform t in street.outsidePatrolMarkers) keepClearPoints.Add(t.position);
        keepClearPoints.Add(street.vanMarker.position);
        keepClearPoints.Add(street.playerStartMarker.position);
    }

    // ---------- Loot ----------

    void PlaceJewels(System.Random rng)
    {
        int count = SeededPlacement.Range(rng, jewelCount.x, jewelCount.y);
        foreach (Transform spot in SeededPlacement.PickDistinct(rng, store.caseSpots, count))
        {
            Color color = jewelColors[rng.Next(jewelColors.Length)];
            Transform glass = spot.parent.Find("Glass");
            MakeLoot("Jewels", spot.position, JewelSize, color, SeededPlacement.Range(rng, jewelValue.x, jewelValue.y),
                     false, glass != null ? glass.gameObject : null);
        }
    }

    void PlaceSafeAndDiamond(System.Random rng)
    {
        Transform spot = store.safeMarkers[rng.Next(store.safeMarkers.Count)];

        // The safe's door faces the middle of the room.
        Vector3 toCenter = store.transform.position + Vector3.up * store.floorHeight - spot.position;
        toCenter.y = 0f;
        Transform safe = new GameObject("Safe").transform;
        safe.SetParent(generated, false);
        safe.SetPositionAndRotation(spot.position, Quaternion.LookRotation(toCenter.normalized));

        Material metal = store.SafeMaterial;
        Material door = LevelMaterials.Get("Safe Door", SafeDoorColor);
        Shapes.Box("Body", safe, SafeBodyCenter, SafeBodySize, metal);
        GameObject doorGo = Shapes.Box("Door", safe, SafeDoorCenter, SafeDoorSize, door, false);

        MakeLoot("The Diamond", safe.TransformPoint(DiamondInFrontOfSafe), DiamondSize, diamondColor, diamondValue, true, doorGo);
    }

    void MakeLoot(string name, Vector3 position, float size, Color color, int value, bool diamond, GameObject hide)
    {
        Material material = LevelMaterials.Get(name, color, color * GemGlow);
        GameObject gem = Shapes.Make(PrimitiveType.Cube, name, generated, Vector3.zero, Vector3.one * size, material, false);
        gem.transform.SetPositionAndRotation(position, Quaternion.Euler(GemTilt));
        gem.layer = IgnoreRaycastLayer;

        Loot loot = gem.AddComponent<Loot>();
        loot.displayName = name;
        loot.value = value;
        loot.isDiamond = diamond;
        loot.hideWhenTaken = hide;
    }

    // ---------- Guards ----------

    void AssignRoutes(System.Random rng)
    {
        foreach (GuardAssignment a in guards)
        {
            if (a.guard == null) continue;
            List<Transform> candidates = a.zone switch
            {
                GuardZone.Outside => street.outsidePatrolMarkers,
                GuardZone.GroundFloor => store.groundPatrolMarkers,
                _ => store.upperPatrolMarkers,
            };
            int length = SeededPlacement.Range(rng, routeLength.x, routeLength.y);
            var points = new List<Vector3>();
            foreach (Transform t in SeededPlacement.PickDistinct(rng, candidates, length)) points.Add(t.position);
            a.guard.SetRoute(points);
        }
    }

    // ---------- Cover ----------

    void PlaceCover(System.Random rng)
    {
        Rect area = street.playArea;
        area.xMin += AreaInset; area.yMin += AreaInset; area.xMax -= AreaInset; area.yMax -= AreaInset;
        var placed = new List<Vector2>();
        bool Allowed(Vector2 p) => CanGrow(p) && placed.TrueForAll(q => (p - q).sqrMagnitude >= minSpacing * minSpacing);

        Material trunk = LevelMaterials.Get("Trunk", trunkColor);
        Material leaves = LevelMaterials.Get("Leaves", leafColor);
        Material bush = LevelMaterials.Get("Bush", bushColor);
        Material rock = LevelMaterials.Get("Rock", rockColor);

        foreach (Vector2 p in SeededPlacement.Scatter(rng, area, treeCount, minSpacing, Allowed))
        {
            placed.Add(p);
            MakeTree(rng, p, trunk, leaves);
        }
        foreach (Vector2 p in SeededPlacement.Scatter(rng, area, bushCount, minSpacing, Allowed))
        {
            placed.Add(p);
            MakeBush(rng, p, bush);
        }
        foreach (Vector2 p in SeededPlacement.Scatter(rng, area, rockCount, minSpacing, Allowed))
        {
            placed.Add(p);
            MakeRock(rng, p, rock);
        }
    }

    /// <summary>The rules for cover: not on the street, the path, the store or steep ground, and not blocking patrol points.</summary>
    bool CanGrow(Vector2 p)
    {
        TerrainShapeSettings s = terrainShape.shape;
        if (p.y < s.FrontZ) return false;                                   // street and sidewalk
        if (TerrainShape.IsNearStore(s, p.x, p.y, StoreMargin)) return false;
        bool besidePath = p.x > s.pathX.x - PathMargin && p.x < s.pathX.y + PathMargin && p.y < s.BackZ + PathMargin * s.cliffWidth;
        if (besidePath) return false;
        if (TerrainShape.SlopeDegrees(s, p.x, p.y) > maxSlope) return false;
        Vector3 world = Ground(p);
        foreach (Vector3 c in keepClearPoints)
            if (Vector3.Distance(world, c) < keepClear) return false;
        Vector3 backDoor = store.transform.TransformPoint(new Vector3((store.porchX.x + store.porchX.y) / 2f, store.floorHeight, store.halfSize.y + store.porchDepth));
        return Vector3.Distance(world, backDoor) > keepClear * BackDoorClearFactor;
    }

    Vector3 Ground(Vector2 p)
    {
        var world = new Vector3(p.x, 0f, p.y);
        world.y = terrain.SampleHeight(world) + terrain.transform.position.y;
        return world;
    }

    void MakeTree(System.Random rng, Vector2 p, Material trunk, Material leaves)
    {
        Transform tree = Holder("Tree", p, rng);
        float height = TreeMinHeight + (float)rng.NextDouble() * TreeExtraHeight;
        float crown = CrownMinSize + (float)rng.NextDouble() * CrownExtraSize;
        Shapes.Make(PrimitiveType.Cylinder, "Trunk", tree, new Vector3(0f, height / 2f, 0f), new Vector3(TrunkRadius, height / 2f, TrunkRadius), trunk);
        Shapes.Make(PrimitiveType.Sphere, "Crown", tree, new Vector3(0f, height + crown * CrownLift, 0f), Vector3.one * crown, leaves, false);
        Shapes.Make(PrimitiveType.Sphere, "Crown Top", tree, new Vector3(CrownTopOffset.x, height + crown * CrownTopLift, CrownTopOffset.y),
                    Vector3.one * crown * CrownTopScale, leaves, false);
    }

    void MakeBush(System.Random rng, Vector2 p, Material material)
    {
        Transform bush = Holder("Bush", p, rng);
        float w = BushMinWidth + (float)rng.NextDouble() * BushExtraWidth;
        float h = BushMinHeight + (float)rng.NextDouble() * BushExtraHeight;
        Shapes.Make(PrimitiveType.Sphere, "Leaves", bush, new Vector3(0f, h * BushCenterHeight, 0f), new Vector3(w, h, w), material);
    }

    void MakeRock(System.Random rng, Vector2 p, Material material)
    {
        Transform rock = Holder("Rock", p, rng);
        float s = RockMinSize + (float)rng.NextDouble() * RockExtraSize;
        GameObject body = Shapes.Box("Stone", rock, new Vector3(0f, s * RockCenterHeight, 0f), new Vector3(s * RockLength, s * RockHeight, s), material);
        body.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * RockMaxTilt, 0f, (float)rng.NextDouble() * RockMaxTilt);
    }

    Transform Holder(string name, Vector2 p, System.Random rng)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(generated, false);
        t.SetPositionAndRotation(Ground(p), Quaternion.Euler(0f, (float)rng.NextDouble() * FullTurn, 0f));
        return t;
    }
}
