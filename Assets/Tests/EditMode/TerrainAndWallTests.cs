using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>Unit tests for the hill shape (TerrainShape) and for cutting doors and windows into walls (WallMath).</summary>
public class TerrainAndWallTests
{
    static readonly TerrainShapeSettings Hill = new TerrainShapeSettings();

    [Test]
    public void Street_AndStoreFloor_AreAtStreetLevel()
    {
        Assert.AreEqual(Hill.streetHeight, TerrainShape.Height(Hill, 80f, 45f), 1e-3f, "street");
        Assert.AreEqual(Hill.streetHeight, TerrainShape.Height(Hill, 80f, 70f), 1e-3f, "under the store");
    }

    [Test]
    public void YardBehindTheStore_IsOneFloorUp()
    {
        float yardZ = Hill.BackZ + Hill.cliffWidth + 1f;
        Assert.AreEqual(Hill.YardHeight, TerrainShape.Height(Hill, 80f, yardZ), 1e-3f);
    }

    [Test]
    public void Path_ClimbsSteadily_AndIsWalkable()
    {
        float x = (Hill.pathX.x + Hill.pathX.y) / 2f;
        float previous = TerrainShape.Height(Hill, x, Hill.FrontZ);
        for (float z = Hill.FrontZ + 1f; z <= Hill.BackZ + 2f * Hill.cliffWidth; z += 1f)
        {
            float h = TerrainShape.Height(Hill, x, z);
            Assert.GreaterOrEqual(h, previous - 1e-4f, "never goes down");
            Assert.Less(TerrainShape.SlopeDegrees(Hill, x, z), 25f, "gentle enough to walk");
            previous = h;
        }
        Assert.AreEqual(Hill.YardHeight, previous, 1e-3f, "ends at the yard");
    }

    [Test]
    public void CliffBehindTheStore_IsTooSteepToWalk()
    {
        float z = Hill.BackZ + Hill.cliffWidth / 2f;
        Assert.Greater(TerrainShape.SlopeDegrees(Hill, 80f, z), 45f);
    }

    [Test]
    public void Hills_RiseOutsideTheValley()
    {
        Assert.Greater(TerrainShape.Height(Hill, 80f, 120f), Hill.YardHeight + 5f, "behind the yard");
        Assert.Greater(TerrainShape.Height(Hill, 20f, 45f), Hill.streetHeight + 5f, "beside the street");
    }

    [Test]
    public void IsNearStore_UsesTheMargin()
    {
        Assert.IsTrue(TerrainShape.IsNearStore(Hill, 80f, 70f, 0f));
        Assert.IsFalse(TerrainShape.IsNearStore(Hill, 93f, 70f, 0f));
        Assert.IsTrue(TerrainShape.IsNearStore(Hill, 93f, 70f, 2f));
    }

    [Test]
    public void Wall_WithoutOpenings_IsOneSolidPiece()
    {
        List<Vector2> spans = WallMath.SolidSpans(10f, new WallOpening[0]);
        CollectionAssert.AreEqual(new[] { new Vector2(-5f, 5f) }, spans);
    }

    [Test]
    public void Wall_WithADoorInTheMiddle_IsTwoPieces()
    {
        List<Vector2> spans = WallMath.SolidSpans(10f, new[] { WallOpening.Door(0f, 2f, 2.5f) });
        CollectionAssert.AreEqual(new[] { new Vector2(-5f, -1f), new Vector2(1f, 5f) }, spans);
    }

    [Test]
    public void Wall_OverlappingOrEdgeOpenings_AreMergedAndCut()
    {
        var openings = new[]
        {
            WallOpening.Window(2f, 2f, 1f, 3f),   // 1..3
            WallOpening.Door(3f, 2f, 2.5f),       // 2..4, overlaps the window
            WallOpening.Door(-5f, 2f, 2.5f),      // -6..-4, sticks out past the wall's end
        };
        List<Vector2> spans = WallMath.SolidSpans(10f, openings);
        CollectionAssert.AreEqual(new[] { new Vector2(-4f, 1f), new Vector2(4f, 5f) }, spans);
    }
}
