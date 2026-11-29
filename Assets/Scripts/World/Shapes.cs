using UnityEngine;

/// <summary>Small helpers that create the simple shapes the level is built from.</summary>
public static class Shapes
{
    /// <summary>A box with its center at <paramref name="localCenter"/> (in the parent's space).</summary>
    public static GameObject Box(string name, Transform parent, Vector3 localCenter, Vector3 size,
                                 Material material, bool solid = true)
    {
        return Make(PrimitiveType.Cube, name, parent, localCenter, size, material, solid);
    }

    public static GameObject Make(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
                                  Vector3 scale, Material material, bool solid = true)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) DestroyNow(go.GetComponent<Collider>());
        return go;
    }

    /// <summary>An empty marker object (a spawn point, a waypoint).</summary>
    public static Transform Marker(string name, Transform parent, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go.transform;
    }

    /// <summary>A point light (lamps, ceiling lights).</summary>
    public static Light PointLight(string name, Transform parent, Vector3 localPosition, Color color,
                                   float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    /// <summary>Removes all children (works both in the editor and while playing).</summary>
    public static void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--) DestroyNow(parent.GetChild(i).gameObject);
    }

    /// <summary>
    /// Destroys right away (not at the end of the frame), so a removed collider is already gone
    /// when the NavMesh is baked a moment later.
    /// </summary>
    public static void DestroyNow(Object o)
    {
        if (o != null) Object.DestroyImmediate(o);
    }
}
