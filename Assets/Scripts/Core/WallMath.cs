using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>A hole in a wall: a door (from the floor up) or a window (with glass).</summary>
[Serializable]
public struct WallOpening
{
    [Tooltip("Position of the opening's middle along the wall, measured from the wall's middle.")]
    public float center;
    public float width;
    [Tooltip("Height of the opening's bottom edge above the floor (0 for a door).")]
    public float bottom;
    [Tooltip("Height of the opening's top edge above the floor.")]
    public float top;
    [Tooltip("Fill the opening with glass (a window you can see through but not walk through).")]
    public bool glass;

    public WallOpening(float center, float width, float bottom, float top, bool glass)
    {
        this.center = center;
        this.width = width;
        this.bottom = bottom;
        this.top = top;
        this.glass = glass;
    }

    public static WallOpening Door(float center, float width, float height) =>
        new WallOpening(center, width, 0f, height, false);

    public static WallOpening Window(float center, float width, float bottom, float top) =>
        new WallOpening(center, width, bottom, top, true);

    public float Start => center - width / 2f;
    public float End => center + width / 2f;
}

/// <summary>
/// Splits a wall into the solid pieces between its openings.
/// The wall runs from -length/2 to +length/2; the result is a list of (start, end) pairs.
/// Openings that overlap are merged, and parts outside the wall are cut off.
/// </summary>
public static class WallMath
{
    public static List<Vector2> SolidSpans(float length, IList<WallOpening> openings)
    {
        float half = length / 2f;

        var holes = new List<Vector2>();
        foreach (WallOpening o in openings)
        {
            float a = Mathf.Max(-half, o.Start), b = Mathf.Min(half, o.End);
            if (b > a) holes.Add(new Vector2(a, b));
        }
        holes.Sort((p, q) => p.x.CompareTo(q.x));

        var spans = new List<Vector2>();
        float cursor = -half;
        foreach (Vector2 hole in holes)
        {
            if (hole.x > cursor) spans.Add(new Vector2(cursor, hole.x));
            cursor = Mathf.Max(cursor, hole.y);
        }
        if (cursor < half) spans.Add(new Vector2(cursor, half));
        return spans;
    }
}
