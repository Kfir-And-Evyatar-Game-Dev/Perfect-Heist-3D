using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The random-generation algorithms of the level. Everything takes a System.Random made from
/// the level's seed, so the same seed always builds the same layout (and the tests can check it).
/// </summary>
public static class SeededPlacement
{
    /// <summary>
    /// Scatters up to <paramref name="count"/> points inside a rectangle, keeping every two points at
    /// least <paramref name="minDistance"/> apart and only where <paramref name="allowed"/> says yes
    /// (simple "dart throwing": try random points and reject the ones that break a rule).
    /// </summary>
    public static List<Vector2> Scatter(System.Random rng, Rect area, int count, float minDistance,
                                        Func<Vector2, bool> allowed, int triesPerPoint = 30)
    {
        var points = new List<Vector2>();
        int tries = count * triesPerPoint;
        float minSq = minDistance * minDistance;

        while (points.Count < count && tries-- > 0)
        {
            var p = new Vector2(area.xMin + (float)rng.NextDouble() * area.width,
                                area.yMin + (float)rng.NextDouble() * area.height);
            if (allowed != null && !allowed(p)) continue;

            bool tooClose = false;
            foreach (Vector2 q in points)
            {
                if ((p - q).sqrMagnitude < minSq) { tooClose = true; break; }
            }
            if (!tooClose) points.Add(p);
        }
        return points;
    }

    /// <summary>Shuffles a list in place (Fisher-Yates), so every order is equally likely.</summary>
    public static void Shuffle<T>(System.Random rng, IList<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    /// <summary>Picks <paramref name="count"/> different items (or all of them, if there are fewer), in random order.</summary>
    public static List<T> PickDistinct<T>(System.Random rng, IList<T> items, int count)
    {
        var copy = new List<T>(items);
        Shuffle(rng, copy);
        if (count < copy.Count) copy.RemoveRange(count, copy.Count - count);
        return copy;
    }

    /// <summary>A random whole number in [min, max] (both ends included).</summary>
    public static int Range(System.Random rng, int min, int max) => rng.Next(min, max + 1);
}
