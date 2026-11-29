using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>Unit tests for the random level generation (SeededPlacement).</summary>
public class SeededPlacementTests
{
    static readonly Rect Area = new Rect(0f, 0f, 50f, 50f);

    [Test]
    public void Scatter_SameSeed_SameLayout()
    {
        List<Vector2> a = SeededPlacement.Scatter(new System.Random(42), Area, 20, 3f, null);
        List<Vector2> b = SeededPlacement.Scatter(new System.Random(42), Area, 20, 3f, null);
        CollectionAssert.AreEqual(a, b);
    }

    [Test]
    public void Scatter_DifferentSeed_DifferentLayout()
    {
        List<Vector2> a = SeededPlacement.Scatter(new System.Random(1), Area, 20, 3f, null);
        List<Vector2> b = SeededPlacement.Scatter(new System.Random(2), Area, 20, 3f, null);
        CollectionAssert.AreNotEqual(a, b);
    }

    [Test]
    public void Scatter_KeepsPointsApart_InsideTheArea()
    {
        List<Vector2> points = SeededPlacement.Scatter(new System.Random(7), Area, 40, 4f, null);
        Assert.AreEqual(40, points.Count);
        for (int i = 0; i < points.Count; i++)
        {
            Assert.IsTrue(Area.Contains(points[i]));
            for (int j = i + 1; j < points.Count; j++)
                Assert.GreaterOrEqual(Vector2.Distance(points[i], points[j]), 4f);
        }
    }

    [Test]
    public void Scatter_RespectsTheAllowedRule()
    {
        // Nothing may be placed on the left half (for example, the road).
        List<Vector2> points = SeededPlacement.Scatter(new System.Random(3), Area, 15, 2f, p => p.x > 25f);
        Assert.IsTrue(points.All(p => p.x > 25f));
    }

    [Test]
    public void Scatter_StopsWhenTheAreaIsFull()
    {
        // A 10x10 square cannot hold 50 points that are 5 apart: it gives up instead of looping forever.
        List<Vector2> points = SeededPlacement.Scatter(new System.Random(5), new Rect(0, 0, 10, 10), 50, 5f, null);
        Assert.Less(points.Count, 50);
    }

    [Test]
    public void PickDistinct_ReturnsDifferentItemsFromTheList()
    {
        var cases = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        List<int> picked = SeededPlacement.PickDistinct(new System.Random(9), cases, 4);
        Assert.AreEqual(4, picked.Count);
        Assert.AreEqual(4, picked.Distinct().Count());
        Assert.IsTrue(picked.All(cases.Contains));
        Assert.AreEqual(8, cases.Count, "the original list is not changed");
    }

    [Test]
    public void PickDistinct_MoreThanAvailable_ReturnsAll()
    {
        List<int> picked = SeededPlacement.PickDistinct(new System.Random(9), new[] { 1, 2, 3 }, 10);
        CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, picked);
    }

    [Test]
    public void Shuffle_KeepsTheSameItems()
    {
        var items = new List<int> { 1, 2, 3, 4, 5, 6 };
        SeededPlacement.Shuffle(new System.Random(11), items);
        CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5, 6 }, items);
    }

    [Test]
    public void Range_IncludesBothEnds()
    {
        var rng = new System.Random(13);
        var seen = new HashSet<int>();
        for (int i = 0; i < 200; i++) seen.Add(SeededPlacement.Range(rng, 3, 5));
        CollectionAssert.AreEquivalent(new[] { 3, 4, 5 }, seen);
    }
}
