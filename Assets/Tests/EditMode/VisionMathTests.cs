using NUnit.Framework;
using UnityEngine;

/// <summary>Unit tests for the guard's view cone and hearing (VisionMath).</summary>
public class VisionMathTests
{
    static readonly Vector3 Eye = new Vector3(0f, 1.6f, 0f);
    static readonly Vector3 North = Vector3.forward;

    [Test]
    public void StraightAhead_InRange_IsSeen()
    {
        Assert.IsTrue(VisionMath.InViewCone(Eye, North, new Vector3(0f, 1f, 8f), 10f, 45f));
    }

    [Test]
    public void BeyondTheRange_IsNotSeen()
    {
        Assert.IsFalse(VisionMath.InViewCone(Eye, North, new Vector3(0f, 1f, 12f), 10f, 45f));
    }

    [Test]
    public void BehindOrOutsideTheAngle_IsNotSeen()
    {
        Assert.IsFalse(VisionMath.InViewCone(Eye, North, new Vector3(0f, 1f, -3f), 10f, 45f), "behind");
        Assert.IsFalse(VisionMath.InViewCone(Eye, North, new Vector3(5f, 1f, 2f), 10f, 45f), "68 degrees to the side");
        Assert.IsTrue(VisionMath.InViewCone(Eye, North, new Vector3(2f, 1f, 5f), 10f, 45f), "22 degrees to the side");
    }

    [Test]
    public void HeightDifference_DoesNotChangeTheCone()
    {
        // A target one floor below, straight ahead, is still in the cone (walls are checked by raycast).
        Assert.IsTrue(VisionMath.InViewCone(Eye, North, new Vector3(0f, -4f, 6f), 10f, 45f));
    }

    [Test]
    public void SightStrength_IsOneUpClose_AndZeroAtTheEdge()
    {
        Assert.AreEqual(1f, VisionMath.SightStrength(Eye, Eye, 10f), 1e-4f);
        Assert.AreEqual(0.5f, VisionMath.SightStrength(Eye, Eye + new Vector3(0f, 0f, 5f), 10f), 1e-4f);
        Assert.AreEqual(0f, VisionMath.SightStrength(Eye, Eye + new Vector3(0f, 0f, 15f), 10f), 1e-4f);
    }

    [Test]
    public void Hearing_DependsOnTheNoiseRadius()
    {
        Vector3 noise = new Vector3(0f, 0f, 6f);
        Assert.IsTrue(VisionMath.CanHear(Vector3.zero, noise, 8f), "running is loud");
        Assert.IsFalse(VisionMath.CanHear(Vector3.zero, noise, 4f), "walking is quieter");
        Assert.IsFalse(VisionMath.CanHear(Vector3.zero, Vector3.zero, 0f), "standing still makes no noise");
    }
}
