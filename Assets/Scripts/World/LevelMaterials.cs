using System;
using UnityEngine;

/// <summary>
/// Makes the plain colored materials the level is built from (URP Lit).
/// In the editor, the level builder sets <see cref="Factory"/> so every material is saved
/// as an asset (Assets/Level/Materials) and the scene keeps it. At runtime, materials are
/// copied from <see cref="Template"/>, a saved material, so the shader is always in the build.
/// </summary>
public static class LevelMaterials
{
    /// <summary>Set by the editor builder: (name, color, emission, transparent) → saved material.</summary>
    public static Func<string, Color, Color, bool, Material> Factory;

    /// <summary>A saved Lit material to copy at runtime (set by LevelRandomizer).</summary>
    public static Material Template;

    public static Material Get(string name, Color color, Color emission = default, bool transparent = false)
    {
        if (Factory != null) return Factory(name, color, emission, transparent);
        Material m = Template != null ? new Material(Template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Setup(m, name, color, emission, transparent);
        return m;
    }

    /// <summary>Applies the color, glow and transparency to a URP Lit material.</summary>
    const float GlassSmoothness = 0.9f, MattSmoothness = 0.25f;

    public static void Setup(Material m, string name, Color color, Color emission, bool transparent)
    {
        m.name = name;
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", transparent ? GlassSmoothness : MattSmoothness);

        if (emission.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
        }

        if (transparent)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
        }
    }
}
