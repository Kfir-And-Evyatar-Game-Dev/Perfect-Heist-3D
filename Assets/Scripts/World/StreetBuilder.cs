using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds everything outside the store: the getaway van (where the heist starts and ends),
/// street lamps, invisible walls at the edge of the play area, and the outdoor patrol points.
/// Heights come from the terrain shape, so everything stands on the ground.
/// Rebuild from the component's menu (⋮ > Rebuild street).
/// </summary>
public class StreetBuilder : MonoBehaviour
{
    [Tooltip("The terrain whose shape is used to put things on the ground.")]
    public TerrainBuilder terrain;

    [Header("Getaway van")]
    public Vector2 vanPosition = new Vector2(56f, 43f);
    [Tooltip("Where the burglar starts (x, z), next to the van.")]
    public Vector2 playerStart = new Vector2(60f, 46f);
    public Color vanColor = new Color(0.15f, 0.2f, 0.28f);

    [Header("Street lamps")]
    public List<Vector2> lamps = new List<Vector2> { new Vector2(60f, 53f), new Vector2(80f, 53f), new Vector2(100f, 53f), new Vector2(96.5f, 72f) };
    public float lampHeight = 5f;
    public Color lampColor = new Color(1f, 0.8f, 0.5f);
    public float lampIntensity = 3f;
    public float lampRange = 14f;

    [Header("Play area (x, z rectangle closed by invisible walls)")]
    public Rect playArea = new Rect(46f, 36f, 68f, 70f);
    public float boundaryHeight = 30f;

    [Header("Outdoor patrol points (x, z)")]
    public List<Vector2> outsidePatrol = new List<Vector2>
    {
        new Vector2(84f, 57f), new Vector2(104f, 56f), new Vector2(96.5f, 66f), new Vector2(96.5f, 86f),
        new Vector2(80f, 88f), new Vector2(62f, 88f), new Vector2(104f, 66f), new Vector2(92f, 58f),
    };

    // Van model (meters, relative to the van's ground point; x = forward).
    static readonly Vector3 VanBodyCenter = new Vector3(0f, 1.3f, 0f);
    static readonly Vector3 VanBodySize = new Vector3(4.6f, 1.8f, 2f);
    static readonly Vector3 WindshieldCenter = new Vector3(2.2f, 1.7f, 0f);
    static readonly Vector3 WindshieldSize = new Vector3(0.25f, 0.7f, 1.8f);
    static readonly Vector3 HeadlightsCenter = new Vector3(2.32f, 0.85f, 0f);
    static readonly Vector3 HeadlightsSize = new Vector3(0.05f, 0.2f, 1.6f);
    const float WheelX = 1.5f;          // front and back axle
    const float WheelZ = 1f;            // left and right side
    const float WheelRadius = 0.4f;
    const float WheelWidth = 0.15f;
    static readonly Color TireColor = new Color(0.05f, 0.05f, 0.05f);
    static readonly Color VanWindowColor = new Color(0.1f, 0.12f, 0.15f);
    static readonly Color VanLightsColor = new Color(1f, 0.9f, 0.6f);
    static readonly Color VanLightsGlow = new Color(1f, 0.85f, 0.5f);

    // Street lamp model.
    const float PoleRadius = 0.15f;
    const float BulbSize = 0.45f;
    const float LightBelowBulb = 0.3f;
    const float BulbGlow = 2f;          // emission = lamp color x this
    static readonly Color PoleColor = new Color(0.12f, 0.12f, 0.14f);

    const float BoundaryThickness = 1f;

    // Filled by Build(), read by the randomizer and the game.
    [HideInInspector] public List<Transform> outsidePatrolMarkers = new List<Transform>();
    [HideInInspector] public Transform playerStartMarker;
    [HideInInspector] public Transform vanMarker;

    [ContextMenu("Rebuild street")]
    public void Build()
    {
        Shapes.Clear(transform);
        BuildVan();
        BuildLamps();
        BuildBoundaries();
        BuildMarkers();
    }

    Vector3 Ground(Vector2 xz) => new Vector3(xz.x, TerrainShape.Height(terrain.shape, xz.x, xz.y), xz.y);

    void BuildVan()
    {
        Material body = LevelMaterials.Get("Van", vanColor);
        Material dark = LevelMaterials.Get("Tire", TireColor);
        Material window = LevelMaterials.Get("Van Window", VanWindowColor);
        Material lights = LevelMaterials.Get("Van Lights", VanLightsColor, VanLightsGlow);

        Transform van = new GameObject("Getaway Van").transform;
        van.SetParent(transform, false);
        van.position = Ground(vanPosition);
        vanMarker = van;

        Shapes.Box("Body", van, VanBodyCenter, VanBodySize, body);
        Shapes.Box("Windshield", van, WindshieldCenter, WindshieldSize, window, false);
        Shapes.Box("Headlights", van, HeadlightsCenter, HeadlightsSize, lights, false);
        foreach (float x in new[] { -WheelX, WheelX })
        {
            foreach (float z in new[] { -WheelZ, WheelZ })
            {
                GameObject wheel = Shapes.Make(PrimitiveType.Cylinder, "Wheel", van, new Vector3(x, WheelRadius, z),
                                               new Vector3(WheelRadius * 2f, WheelWidth, WheelRadius * 2f), dark, false);
                wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // a cylinder stands up; lay it on its side
            }
        }
    }

    void BuildLamps()
    {
        Material pole = LevelMaterials.Get("Lamp Pole", PoleColor);
        Material bulb = LevelMaterials.Get("Lamp Bulb", lampColor, lampColor * BulbGlow);
        for (int i = 0; i < lamps.Count; i++)
        {
            Transform lamp = new GameObject("Street Lamp " + (i + 1)).transform;
            lamp.SetParent(transform, false);
            lamp.position = Ground(lamps[i]);
            Shapes.Make(PrimitiveType.Cylinder, "Pole", lamp, new Vector3(0f, lampHeight / 2f, 0f), new Vector3(PoleRadius, lampHeight / 2f, PoleRadius), pole);
            Shapes.Make(PrimitiveType.Sphere, "Bulb", lamp, new Vector3(0f, lampHeight, 0f), Vector3.one * BulbSize, bulb, false);
            Shapes.PointLight("Light", lamp, new Vector3(0f, lampHeight - LightBelowBulb, 0f), lampColor, lampIntensity, lampRange);
        }
    }

    void BuildBoundaries()
    {
        Transform walls = new GameObject("Play Area Walls").transform;
        walls.SetParent(transform, false);
        Rect r = playArea;
        float h = boundaryHeight, y = h / 2f;
        float t = BoundaryThickness;
        Boundary(walls, new Vector3(r.center.x, y, r.yMin), new Vector3(r.width, h, t));
        Boundary(walls, new Vector3(r.center.x, y, r.yMax), new Vector3(r.width, h, t));
        Boundary(walls, new Vector3(r.xMin, y, r.center.y), new Vector3(t, h, r.height));
        Boundary(walls, new Vector3(r.xMax, y, r.center.y), new Vector3(t, h, r.height));
    }

    static void Boundary(Transform parent, Vector3 center, Vector3 size)
    {
        var go = new GameObject("Invisible Wall");
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.AddComponent<BoxCollider>().size = size;
    }

    void BuildMarkers()
    {
        Transform markers = new GameObject("Markers").transform;
        markers.SetParent(transform, false);
        playerStartMarker = Shapes.Marker("Player Start", markers, Vector3.zero);
        playerStartMarker.position = Ground(playerStart);

        outsidePatrolMarkers.Clear();
        for (int i = 0; i < outsidePatrol.Count; i++)
        {
            Transform m = Shapes.Marker("Outside Patrol " + (i + 1), markers, Vector3.zero);
            m.position = Ground(outsidePatrol[i]);
            outsidePatrolMarkers.Add(m);
        }
    }
}
