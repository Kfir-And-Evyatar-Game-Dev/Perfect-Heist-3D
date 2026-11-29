using UnityEngine;

/// <summary>
/// The geometry of a guard's eyes and ears: is a point inside the view cone, how clearly is it
/// seen, and is it close enough to be heard. Walls are checked separately with a raycast
/// (GuardSenses); this part is pure math so it can be unit tested.
/// Heights are ignored: the cone is measured on the ground plane (x, z).
/// </summary>
public static class VisionMath
{
    /// <summary>Closer than this (meters), the target is "on top of" the eye and always seen.</summary>
    const float SamePlace = 0.001f;
    /// <summary>A forward vector shorter than this (squared) has no direction.</summary>
    const float NoDirection = 0.0001f;

    /// <summary>True when the target is within range and within halfAngle degrees of the forward direction.</summary>
    public static bool InViewCone(Vector3 eye, Vector3 forward, Vector3 target, float range, float halfAngle)
    {
        Vector3 toTarget = Flat(target - eye);
        float distance = toTarget.magnitude;
        if (distance > range) return false;
        if (distance < SamePlace) return true;
        Vector3 look = Flat(forward);
        if (look.sqrMagnitude < NoDirection) return false;
        return Vector3.Angle(look, toTarget) <= halfAngle;
    }

    /// <summary>1 when the target is right next to the eye, falling to 0 at the edge of the range.</summary>
    public static float SightStrength(Vector3 eye, Vector3 target, float range)
    {
        if (range <= 0f) return 0f;
        return Mathf.Clamp01(1f - Flat(target - eye).magnitude / range);
    }

    /// <summary>True when a noise made at noisePosition, audible up to noiseRadius, reaches the listener.</summary>
    public static bool CanHear(Vector3 listener, Vector3 noisePosition, float noiseRadius)
    {
        return noiseRadius > 0f && Vector3.Distance(listener, noisePosition) <= noiseRadius;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
