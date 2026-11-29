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

    /// <summary>Set before reloading the scene to force a seed (Retry / New layout).</summary>
    public static int? NextSeed;

    /// <summary>The seed used for the current layout (shown on screen).</summary>
    public int Seed { get; private set; }

    public static int NewSeed() => UnityEngine.Random.Range(1, 100000);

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
            MakeLoot("Jewels", spot.position, 0.22f, color, SeededPlacement.Range(rng, jewelValue.x, jewelValue.y),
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
        Material door = LevelMaterials.Get("Safe Door", new Color(0.12f, 0.13f, 0.15f));
        Shapes.Box("Body", safe, new Vector3(0f, 0.65f, 0f), new Vector3(1f, 1.3f, 0.9f), metal);
        GameObject doorGo = Shapes.Box("Door", safe, new Vector3(0f, 0.65f, 0.47f), new Vector3(0.85f, 1.1f, 0.06f), door, false);

        MakeLoot("The Diamond", safe.TransformPoint(new Vector3(0f, 1f, 0.8f)), 0.35f, diamondColor, diamondValue, true, doorGo);
    }

    void MakeLoot(string name, Vector3 position, float size, Color color, int value, bool diamond, GameObject hide)
    {
        Material material = LevelMaterials.Get(name, color, color * 1.2f);
        GameObject gem = Shapes.Make(PrimitiveType.Cube, name, generated, Vector3.zero, Vector3.one * size, material, false);
        gem.transform.SetPositionAndRotation(position, Quaternion.Euler(45f, 0f, 45f));
        gem.layer = 2; // not seen by raycasts or the NavMesh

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
        area.xMin += 1f; area.yMin += 1f; area.xMax -= 1f; area.yMax -= 1f;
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
        if (TerrainShape.IsNearStore(s, p.x, p.y, 3f)) return false;
        bool besidePath = p.x > s.pathX.x - 3f && p.x < s.pathX.y + 3f && p.y < s.BackZ + 3f * s.cliffWidth;
        if (besidePath) return false;
        if (TerrainShape.SlopeDegrees(s, p.x, p.y) > maxSlope) return false;
        Vector3 world = Ground(p);
        foreach (Vector3 c in keepClearPoints)
            if (Vector3.Distance(world, c) < keepClear) return false;
        Vector3 backDoor = store.transform.TransformPoint(new Vector3((store.porchX.x + store.porchX.y) / 2f, store.floorHeight, store.halfSize.y + store.porchDepth));
        return Vector3.Distance(world, backDoor) > keepClear * 2f;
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
        float height = 1.8f + (float)rng.NextDouble() * 1.4f;
        float crown = 2.2f + (float)rng.NextDouble() * 1.5f;
        Shapes.Make(PrimitiveType.Cylinder, "Trunk", tree, new Vector3(0f, height / 2f, 0f), new Vector3(0.35f, height / 2f, 0.35f), trunk);
        Shapes.Make(PrimitiveType.Sphere, "Crown", tree, new Vector3(0f, height + crown * 0.35f, 0f), Vector3.one * crown, leaves, false);
        Shapes.Make(PrimitiveType.Sphere, "Crown Top", tree, new Vector3(0.3f, height + crown * 0.8f, 0.2f), Vector3.one * crown * 0.65f, leaves, false);
    }

    void MakeBush(System.Random rng, Vector2 p, Material material)
    {
        Transform bush = Holder("Bush", p, rng);
        float w = 1.3f + (float)rng.NextDouble() * 0.9f, h = 1.1f + (float)rng.NextDouble() * 0.5f;
        Shapes.Make(PrimitiveType.Sphere, "Leaves", bush, new Vector3(0f, h * 0.45f, 0f), new Vector3(w, h, w), material);
    }

    void MakeRock(System.Random rng, Vector2 p, Material material)
    {
        Transform rock = Holder("Rock", p, rng);
        float s = 0.6f + (float)rng.NextDouble() * 1.1f;
        GameObject body = Shapes.Box("Stone", rock, new Vector3(0f, s * 0.3f, 0f), new Vector3(s * 1.3f, s * 0.8f, s), material);
        body.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 20f, 0f, (float)rng.NextDouble() * 20f);
    }

    Transform Holder(string name, Vector2 p, System.Random rng)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(generated, false);
        t.SetPositionAndRotation(Ground(p), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
        return t;
    }
}
