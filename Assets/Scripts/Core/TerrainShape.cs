using System;
using UnityEngine;

/// <summary>
/// The shape of the hill around the jewelry store, as numbers that can be tuned in the Inspector.
/// All values are in meters, in world coordinates (x to the east, z to the north).
/// </summary>
[Serializable]
public class TerrainShapeSettings
{
    [Tooltip("Height of the street and of the store's ground floor.")]
    public float streetHeight = 2f;

    [Tooltip("Height of one store floor. The hill behind the store is this much higher than the street.")]
    public float floorHeight = 4f;

    [Tooltip("Center of the store's footprint (x, z).")]
    public Vector2 storeCenter = new Vector2(80f, 70f);

    [Tooltip("Half the store's width (x) and depth (z).")]
    public Vector2 storeHalfSize = new Vector2(12f, 8f);

    [Tooltip("How far behind the back wall the cliff reaches the upper level.")]
    public float cliffWidth = 2f;

    [Tooltip("Depth of the flat yard behind the store before the hills start.")]
    public float yardDepth = 14f;

    [Tooltip("How steeply the hills behind the store rise (meters up per meter north).")]
    public float backHillSlope = 0.4f;

    [Tooltip("Half the width of the valley. Outside it the side hills rise.")]
    public float valleyHalfWidth = 30f;

    [Tooltip("How steeply the side hills rise (meters up per meter sideways).")]
    public float sideHillSlope = 0.5f;

    [Tooltip("West and east edges (x) of the dirt path that climbs from the street to the yard.")]
    public Vector2 pathX = new Vector2(94f, 99f);

    [Tooltip("Width of the soft edge on each side of the path.")]
    public float pathEdge = 2f;

    [Tooltip("Height of the bumps on the hills.")]
    public float noiseHeight = 3f;

    [Tooltip("Size of the bumps: smaller numbers make wider bumps.")]
    public float noiseScale = 0.05f;

    [Tooltip("How far into the hills the bumps reach full height.")]
    public float noiseRampDistance = 10f;

    public float FrontZ => storeCenter.y - storeHalfSize.y;
    public float BackZ => storeCenter.y + storeHalfSize.y;
    public float YardHeight => streetHeight + floorHeight;
}

/// <summary>
/// Computes the ground height anywhere on the map. It is plain math, so it can be unit tested
/// and also used at runtime to place trees and waypoints on the ground.
/// The street and the store's ground floor are at street level. Right behind the store a short
/// cliff climbs one floor up to a flat yard (the back door of the upper floor opens onto it).
/// A dirt path on the east side climbs from the street to the yard, and hills rise beyond.
/// </summary>
public static class TerrainShape
{
    /// <summary>Smallest value we divide by, so a zero setting never divides by zero.</summary>
    const float MinDivisor = 0.01f;
    /// <summary>The path ramp ends this many cliff widths behind the back wall (on the yard).</summary>
    const float RampEndInCliffWidths = 2f;

    /// <summary>Ground height (meters) at world position (x, z).</summary>
    public static float Height(TerrainShapeSettings s, float x, float z)
    {
        float h = BaseHeight(s, z);

        // The dirt path: a straight ramp from the store's front line up to the yard.
        float pathBlend = PathBlend(s, x);
        if (pathBlend > 0f)
        {
            float rampEnd = s.BackZ + RampEndInCliffWidths * s.cliffWidth;
            float t = Mathf.Clamp01((z - s.FrontZ) / (rampEnd - s.FrontZ));
            float ramp = Mathf.Lerp(s.streetHeight, s.YardHeight, t);
            if (z >= s.FrontZ && z <= rampEnd) h = Mathf.Lerp(h, ramp, pathBlend);
        }

        float hills = HillRise(s, x, z);
        float bumps = Mathf.PerlinNoise(x * s.noiseScale, z * s.noiseScale) * s.noiseHeight;
        float bumpWeight = Mathf.Clamp01(hills / Mathf.Max(MinDivisor, s.noiseRampDistance * s.backHillSlope));
        return h + hills + bumps * bumpWeight;
    }

    /// <summary>Street level in front of the back wall, then a cliff up to the yard.</summary>
    static float BaseHeight(TerrainShapeSettings s, float z)
    {
        float t = Mathf.Clamp01((z - s.BackZ) / Mathf.Max(MinDivisor, s.cliffWidth));
        return Mathf.Lerp(s.streetHeight, s.YardHeight, Mathf.SmoothStep(0f, 1f, t));
    }

    /// <summary>1 inside the path, 0 outside it, with a soft edge between.</summary>
    public static float PathBlend(TerrainShapeSettings s, float x)
    {
        float outside = Mathf.Max(s.pathX.x - x, x - s.pathX.y, 0f);
        return 1f - Mathf.Clamp01(outside / Mathf.Max(MinDivisor, s.pathEdge));
    }

    /// <summary>Extra height of the hills behind the yard and on both sides of the valley.</summary>
    static float HillRise(TerrainShapeSettings s, float x, float z)
    {
        float behindYard = Mathf.Max(0f, z - (s.BackZ + s.cliffWidth + s.yardDepth));
        float sideways = Mathf.Max(0f, Mathf.Abs(x - s.storeCenter.x) - s.valleyHalfWidth);
        return behindYard * s.backHillSlope + sideways * s.sideHillSlope;
    }

    /// <summary>Steepness of the ground (degrees) at (x, z), measured over a small step.</summary>
    public static float SlopeDegrees(TerrainShapeSettings s, float x, float z, float step = 0.5f)
    {
        float dx = Height(s, x + step, z) - Height(s, x - step, z);
        float dz = Height(s, x, z + step) - Height(s, x, z - step);
        float rise = Mathf.Sqrt(dx * dx + dz * dz) / (2f * step);
        return Mathf.Atan(rise) * Mathf.Rad2Deg;
    }

    /// <summary>True for points on the store's footprint, with an extra margin around it.</summary>
    public static bool IsNearStore(TerrainShapeSettings s, float x, float z, float margin)
    {
        return Mathf.Abs(x - s.storeCenter.x) <= s.storeHalfSize.x + margin
            && Mathf.Abs(z - s.storeCenter.y) <= s.storeHalfSize.y + margin;
    }
}
