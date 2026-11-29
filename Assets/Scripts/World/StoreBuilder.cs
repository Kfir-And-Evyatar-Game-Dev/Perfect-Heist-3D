using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Which outer wall of the store.</summary>
public enum WallSide { South, North, West, East }

/// <summary>One outer wall on one floor, with its doors and windows.</summary>
[Serializable]
public class WallSpec
{
    public WallSide side;
    [Tooltip("0 = ground floor, 1 = upper floor.")]
    public int floor;
    public List<WallOpening> openings = new List<WallOpening>();

    public WallSpec(WallSide side, int floor, params WallOpening[] openings)
    {
        this.side = side;
        this.floor = floor;
        this.openings.AddRange(openings);
    }
}

/// <summary>
/// Builds the two-floor jewelry store out of boxes: floors, outer walls with doors and windows
/// (cut with <see cref="WallMath"/>), the staircase, the display cases, furniture and lights.
/// It also leaves markers that the level randomizer uses: display-case spots (jewels),
/// safe spots (the diamond) and patrol points for the guards on each floor.
/// The object sits at the middle of the store's footprint, at street level.
/// Rebuild from the component's menu (⋮ > Rebuild store).
/// </summary>
public class StoreBuilder : MonoBehaviour
{
    [Header("Size")]
    [Tooltip("Half the store's width (x) and depth (z). Must match the terrain's store size.")]
    public Vector2 halfSize = new Vector2(12f, 8f);
    public float floorHeight = 4f;
    public float wallThickness = 0.3f;
    public float slabThickness = 0.3f;

    [Header("Staircase (along the west wall, going north)")]
    public float stairWidth = 2.4f;
    [Tooltip("Where the stairs start (z) on the ground floor.")]
    public float stairStartZ = -6f;
    [Tooltip("Horizontal length of the stairs.")]
    public float stairRun = 8f;
    [Tooltip("Height of one step. The player and the guards can climb steps up to about 0.3.")]
    public float stepHeight = 0.25f;
    public float railingHeight = 1f;

    [Header("Walls")]
    public List<WallSpec> walls = new List<WallSpec>
    {
        new WallSpec(WallSide.South, 0, WallOpening.Door(0f, 2.4f, 2.8f), WallOpening.Window(-7f, 6f, 0.6f, 3.2f), WallOpening.Window(7f, 6f, 0.6f, 3.2f)),
        new WallSpec(WallSide.North, 0),
        new WallSpec(WallSide.West, 0),
        new WallSpec(WallSide.East, 0, WallOpening.Door(-4f, 1.4f, 2.4f)),
        new WallSpec(WallSide.South, 1, WallOpening.Window(-7f, 4f, 1f, 3f), WallOpening.Window(0f, 4f, 1f, 3f), WallOpening.Window(7f, 4f, 1f, 3f)),
        new WallSpec(WallSide.North, 1, WallOpening.Door(4f, 1.6f, 2.6f), WallOpening.Window(-6f, 3f, 1.2f, 2.8f)),
        new WallSpec(WallSide.West, 1, WallOpening.Window(4f, 3f, 1.2f, 2.8f)),
        new WallSpec(WallSide.East, 1, WallOpening.Window(-2f, 3f, 1.2f, 2.8f)),
    };

    [Header("Back porch (outside the upper back door)")]
    public Vector2 porchX = new Vector2(2f, 6f);
    public float porchDepth = 3f;

    [Header("Inside")]
    [Tooltip("Display cases on the ground floor (x, z). The randomizer puts jewels in some of them.")]
    public List<Vector2> displayCases = new List<Vector2>
    {
        new Vector2(-6f, -3f), new Vector2(-2f, -3f), new Vector2(2f, -3f), new Vector2(6f, -3f),
        new Vector2(-6f, 1.5f), new Vector2(-2f, 1.5f), new Vector2(2f, 1.5f), new Vector2(6f, 1.5f),
    };
    public Vector3 caseSize = new Vector3(1.4f, 0.9f, 0.7f);
    public float caseGlassHeight = 0.4f;

    [Tooltip("Places on the upper floor (x, z) where the safe with the diamond may stand.")]
    public List<Vector2> safeSpots = new List<Vector2> { new Vector2(8f, 6.5f), new Vector2(-5f, 6.5f), new Vector2(10.5f, -6.5f) };

    [Tooltip("Patrol points on the ground floor (x, z).")]
    public List<Vector2> groundPatrol = new List<Vector2>
    {
        new Vector2(-7.5f, -5.5f), new Vector2(7.5f, -5.5f), new Vector2(9.5f, -0.7f),
        new Vector2(-7.5f, -0.7f), new Vector2(5f, 3.6f), new Vector2(-4f, 3.6f), new Vector2(10f, 6.5f),
    };

    [Tooltip("Patrol points on the upper floor (x, z).")]
    public List<Vector2> upperPatrol = new List<Vector2>
    {
        new Vector2(-6f, -5f), new Vector2(4f, -6.5f), new Vector2(9f, 1f),
        new Vector2(0f, 5f), new Vector2(-6f, 5f), new Vector2(3f, -1f), new Vector2(-7f, 0f),
    };

    [Header("Colors")]
    public Color wallColor = new Color(0.72f, 0.66f, 0.58f);
    public Color groundFloorColor = new Color(0.55f, 0.52f, 0.5f);
    public Color upperFloorColor = new Color(0.42f, 0.3f, 0.2f);
    public Color roofColor = new Color(0.2f, 0.2f, 0.22f);
    public Color glassColor = new Color(0.6f, 0.8f, 0.95f, 0.25f);
    public Color woodColor = new Color(0.3f, 0.18f, 0.1f);
    public Color metalColor = new Color(0.25f, 0.27f, 0.3f);
    public Color signColor = new Color(0.95f, 0.75f, 0.2f);
    public Color lampColor = new Color(1f, 0.85f, 0.6f);
    public float lampIntensity = 2.5f;
    public float lampRange = 11f;

    // Filled by Build(), read by the randomizer.
    [HideInInspector] public List<Transform> caseSpots = new List<Transform>();
    [HideInInspector] public List<Transform> safeMarkers = new List<Transform>();
    [HideInInspector] public List<Transform> groundPatrolMarkers = new List<Transform>();
    [HideInInspector] public List<Transform> upperPatrolMarkers = new List<Transform>();

    Material wallMat, groundMat, upperMat, roofMat, glassMat, woodMat, metalMat;

    [ContextMenu("Rebuild store")]
    public void Build()
    {
        Shapes.Clear(transform);
        MakeMaterials();

        BuildFloors();
        foreach (WallSpec wall in walls) BuildWall(wall);
        BuildStairs();
        BuildPorch();
        BuildSign();
        BuildCases();
        BuildFurniture();
        BuildLights();
        BuildMarkers();
    }

    void MakeMaterials()
    {
        wallMat = LevelMaterials.Get("Store Wall", wallColor);
        groundMat = LevelMaterials.Get("Store Tiles", groundFloorColor);
        upperMat = LevelMaterials.Get("Store Wood Floor", upperFloorColor);
        roofMat = LevelMaterials.Get("Store Roof", roofColor);
        glassMat = LevelMaterials.Get("Glass", glassColor, default, true);
        woodMat = LevelMaterials.Get("Dark Wood", woodColor);
        metalMat = LevelMaterials.Get("Metal", metalColor);
    }

    float HoleMaxX => -halfSize.x + wallThickness + stairWidth + wallThickness;
    float HoleMinZ => stairStartZ - 0.5f;
    float HoleMaxZ => stairStartZ + stairRun;

    void BuildFloors()
    {
        float hw = halfSize.x, hd = halfSize.y, t = slabThickness;
        Shapes.Box("Ground Floor", transform, new Vector3(0f, -t / 2f, 0f), new Vector3(2f * hw, t, 2f * hd), groundMat);

        // The upper floor has a hole above the stairs, so it is made of three pieces.
        float y = floorHeight - t / 2f;
        Slab("Upper Floor", HoleMaxX, hw, -hd, hd, y, upperMat);
        Slab("Upper Floor (behind stairs)", -hw, HoleMaxX, HoleMaxZ, hd, y, upperMat);
        Slab("Upper Floor (front of stairs)", -hw, HoleMaxX, -hd, HoleMinZ, y, upperMat);

        Slab("Roof", -hw - wallThickness, hw + wallThickness, -hd - wallThickness, hd + wallThickness, 2f * floorHeight + t / 2f, roofMat);

        // A railing around the stair hole.
        float ry = floorHeight + railingHeight / 2f;
        Shapes.Box("Railing (side)", transform, new Vector3(HoleMaxX, ry, (HoleMinZ + HoleMaxZ) / 2f),
                   new Vector3(0.1f, railingHeight, HoleMaxZ - HoleMinZ), woodMat);
        Shapes.Box("Railing (front)", transform, new Vector3((-hw + HoleMaxX) / 2f, ry, HoleMinZ),
                   new Vector3(HoleMaxX + hw, railingHeight, 0.1f), woodMat);
    }

    void Slab(string name, float x0, float x1, float z0, float z1, float y, Material material)
    {
        if (x1 <= x0 || z1 <= z0) return;
        Shapes.Box(name, transform, new Vector3((x0 + x1) / 2f, y, (z0 + z1) / 2f),
                   new Vector3(x1 - x0, slabThickness, z1 - z0), material);
    }

    /// <summary>Builds one outer wall: solid pieces between the openings, then the parts above, below and inside each opening.</summary>
    void BuildWall(WallSpec spec)
    {
        bool alongX = spec.side == WallSide.South || spec.side == WallSide.North;
        float length = alongX ? 2f * halfSize.x + wallThickness : 2f * halfSize.y - wallThickness;
        float offset = spec.side switch
        {
            WallSide.South => -halfSize.y,
            WallSide.North => halfSize.y,
            WallSide.West => -halfSize.x,
            _ => halfSize.x,
        };
        float baseY = spec.floor * floorHeight;
        string name = $"{spec.side} Wall {(spec.floor == 0 ? "Ground" : "Upper")}";

        foreach (Vector2 span in WallMath.SolidSpans(length, spec.openings))
            WallPiece(name, alongX, offset, span.x, span.y, baseY, baseY + floorHeight, wallMat, wallThickness);

        foreach (WallOpening o in spec.openings)
        {
            if (o.bottom > 0f) WallPiece(name + " (sill)", alongX, offset, o.Start, o.End, baseY, baseY + o.bottom, wallMat, wallThickness);
            if (o.top < floorHeight) WallPiece(name + " (lintel)", alongX, offset, o.Start, o.End, baseY + o.top, baseY + floorHeight, wallMat, wallThickness);
            if (o.glass) WallPiece(name + " (glass)", alongX, offset, o.Start, o.End, baseY + o.bottom, baseY + o.top, glassMat, wallThickness * 0.3f);
        }
    }

    void WallPiece(string name, bool alongX, float offset, float from, float to, float y0, float y1, Material material, float thickness)
    {
        float middle = (from + to) / 2f, length = to - from, height = y1 - y0;
        if (length <= 0f || height <= 0f) return;
        Vector3 center = alongX ? new Vector3(middle, (y0 + y1) / 2f, offset) : new Vector3(offset, (y0 + y1) / 2f, middle);
        Vector3 size = alongX ? new Vector3(length, height, thickness) : new Vector3(thickness, height, length);
        Shapes.Box(name, transform, center, size, material);
    }

    /// <summary>Solid steps along the west wall, from the ground floor up to the upper floor.</summary>
    void BuildStairs()
    {
        Transform stairs = new GameObject("Stairs").transform;
        stairs.SetParent(transform, false);

        int steps = Mathf.Max(1, Mathf.RoundToInt(floorHeight / stepHeight));
        float rise = floorHeight / steps, run = stairRun / steps;
        float x = -halfSize.x + wallThickness / 2f + stairWidth / 2f;
        for (int i = 0; i < steps; i++)
        {
            float top = (i + 1) * rise;
            Shapes.Box("Step " + (i + 1), stairs, new Vector3(x, top / 2f, stairStartZ + (i + 0.5f) * run),
                       new Vector3(stairWidth, top, run), i % 2 == 0 ? woodMat : upperMat);
        }
    }

    void BuildPorch()
    {
        float z0 = halfSize.y, z1 = halfSize.y + porchDepth;
        Shapes.Box("Back Porch", transform, new Vector3((porchX.x + porchX.y) / 2f, floorHeight - slabThickness / 2f, (z0 + z1) / 2f),
                   new Vector3(porchX.y - porchX.x, slabThickness, porchDepth), upperMat);
    }

    void BuildSign()
    {
        Shapes.Box("Sign", transform, new Vector3(0f, floorHeight - 0.4f, -halfSize.y - 0.35f),
                                     new Vector3(6f, 0.7f, 0.12f), woodMat, false);
        var textGo = new GameObject("Sign Text");
        textGo.transform.SetParent(transform, false);
        textGo.transform.localPosition = new Vector3(0f, floorHeight - 0.4f, -halfSize.y - 0.43f);
        TextMesh text = textGo.AddComponent<TextMesh>();
        text.text = "JEWELRY";
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.characterSize = 0.12f;
        text.fontSize = 48;
        text.color = signColor;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.font = font;
        textGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    void BuildCases()
    {
        caseSpots.Clear();
        for (int i = 0; i < displayCases.Count; i++)
        {
            Vector2 p = displayCases[i];
            Transform root = new GameObject("Display Case " + (i + 1)).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(p.x, 0f, p.y);

            Shapes.Box("Base", root, new Vector3(0f, caseSize.y / 2f, 0f), caseSize, woodMat);
            Shapes.Box("Glass", root, new Vector3(0f, caseSize.y + caseGlassHeight / 2f, 0f),
                       new Vector3(caseSize.x, caseGlassHeight, caseSize.z), glassMat, false);
            caseSpots.Add(Shapes.Marker("Jewel Spot", root, new Vector3(0f, caseSize.y + 0.12f, 0f)));
        }
    }

    void BuildFurniture()
    {
        Shapes.Box("Counter", transform, new Vector3(3f, 0.5f, 5.5f), new Vector3(10f, 1f, 0.8f), woodMat);
        Shapes.Box("Cash Register", transform, new Vector3(0f, 1.15f, 5.5f), new Vector3(0.6f, 0.3f, 0.5f), metalMat);

        float y = floorHeight;
        Shapes.Box("Desk 1", transform, new Vector3(2f, y + 0.4f, -4f), new Vector3(2f, 0.8f, 1f), woodMat);
        Shapes.Box("Desk 2", transform, new Vector3(6f, y + 0.4f, -4f), new Vector3(2f, 0.8f, 1f), woodMat);
        Shapes.Box("Shelves", transform, new Vector3(halfSize.x - 0.6f, y + 1f, 2f), new Vector3(0.6f, 2f, 4f), woodMat);
        Shapes.Box("Filing Cabinet", transform, new Vector3(-2f, y + 0.7f, halfSize.y - 0.5f), new Vector3(1.2f, 1.4f, 0.6f), metalMat);
    }

    void BuildLights()
    {
        Shapes.PointLight("Light Ground West", transform, new Vector3(-5f, floorHeight - 0.5f, -1f), lampColor, lampIntensity, lampRange);
        Shapes.PointLight("Light Ground East", transform, new Vector3(5f, floorHeight - 0.5f, -1f), lampColor, lampIntensity, lampRange);
        Shapes.PointLight("Light Upper West", transform, new Vector3(-4f, 2f * floorHeight - 0.5f, 1f), lampColor, lampIntensity * 0.8f, lampRange);
        Shapes.PointLight("Light Upper East", transform, new Vector3(6f, 2f * floorHeight - 0.5f, 1f), lampColor, lampIntensity * 0.8f, lampRange);
    }

    void BuildMarkers()
    {
        Transform markers = new GameObject("Markers").transform;
        markers.SetParent(transform, false);

        safeMarkers = MakeMarkers(markers, "Safe Spot", safeSpots, floorHeight);
        groundPatrolMarkers = MakeMarkers(markers, "Ground Patrol", groundPatrol, 0f);
        upperPatrolMarkers = MakeMarkers(markers, "Upper Patrol", upperPatrol, floorHeight);
    }

    static List<Transform> MakeMarkers(Transform parent, string name, List<Vector2> points, float y)
    {
        var list = new List<Transform>();
        for (int i = 0; i < points.Count; i++)
            list.Add(Shapes.Marker($"{name} {i + 1}", parent, new Vector3(points[i].x, y, points[i].y)));
        return list;
    }

    /// <summary>The safe's material (the randomizer builds the safe on the chosen spot).</summary>
    public Material SafeMaterial => metalMat != null ? metalMat : LevelMaterials.Get("Metal", metalColor);
}
