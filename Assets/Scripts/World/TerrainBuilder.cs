using UnityEngine;

/// <summary>
/// Shapes and paints the Unity Terrain of the level from <see cref="TerrainShape"/>:
/// sets the height map, then paints five texture layers (grass, dirt path, rock on steep
/// slopes, sidewalk and road). Run it from the component's menu (⋮ > Rebuild terrain) after
/// changing a value, or from Tools > Perfect Heist 3D > Build Level Scene.
/// </summary>
[RequireComponent(typeof(Terrain))]
public class TerrainBuilder : MonoBehaviour
{
    [Header("Shape")]
    public TerrainShapeSettings shape = new TerrainShapeSettings();

    [Tooltip("Width (x), maximum height (y) and length (z) of the terrain, in meters.")]
    public Vector3 size = new Vector3(160f, 40f, 160f);

    [Tooltip("Height map samples per side (2^n + 1).")]
    public int heightmapResolution = 257;

    [Tooltip("Texture paint samples per side.")]
    public int alphamapResolution = 256;

    [Header("Painting")]
    [Tooltip("Ground steeper than this (degrees) is painted as rock.")]
    public float rockSlope = 38f;

    [Tooltip("The road runs along the street between these z values.")]
    public Vector2 roadZ = new Vector2(38f, 52f);

    [Tooltip("Colors of the five layers: grass, dirt, rock, sidewalk, road.")]
    public Color[] layerColors =
    {
        new Color(0.22f, 0.34f, 0.16f),
        new Color(0.42f, 0.32f, 0.2f),
        new Color(0.4f, 0.4f, 0.42f),
        new Color(0.55f, 0.53f, 0.5f),
        new Color(0.16f, 0.16f, 0.18f),
    };

    [Tooltip("Size (meters) of one repeat of each layer's texture.")]
    public float tileSize = 4f;

    [Tooltip("Pixels per side of the generated layer textures.")]
    public int textureSize = 64;

    const int Grass = 0, Dirt = 1, Rock = 2, Sidewalk = 3, Road = 4;
    const float StreetTolerance = 0.25f;

    [ContextMenu("Rebuild terrain")]
    public void Build()
    {
        Terrain terrain = GetComponent<Terrain>();
        TerrainData data = terrain.terrainData;
        if (data == null)
        {
            data = new TerrainData();
            terrain.terrainData = data;
        }
        TerrainCollider terrainCollider = GetComponent<TerrainCollider>();
        if (terrainCollider != null) terrainCollider.terrainData = data;

        data.heightmapResolution = heightmapResolution;
        data.size = size;
        data.SetHeights(0, 0, BuildHeights(data.heightmapResolution));

        if (data.terrainLayers == null || data.terrainLayers.Length != layerColors.Length)
            data.terrainLayers = MakeLayers();
        data.alphamapResolution = alphamapResolution;
        data.SetAlphamaps(0, 0, BuildAlphas(data.alphamapResolution, data.terrainLayers.Length));
    }

    float[,] BuildHeights(int resolution)
    {
        var heights = new float[resolution, resolution];
        for (int iz = 0; iz < resolution; iz++)
        {
            for (int ix = 0; ix < resolution; ix++)
            {
                Vector2 world = WorldXZ(ix, iz, resolution - 1);
                heights[iz, ix] = Mathf.Clamp01(TerrainShape.Height(shape, world.x, world.y) / size.y);
            }
        }
        return heights;
    }

    float[,,] BuildAlphas(int resolution, int layers)
    {
        var alphas = new float[resolution, resolution, layers];
        for (int iz = 0; iz < resolution; iz++)
        {
            for (int ix = 0; ix < resolution; ix++)
            {
                Vector2 world = WorldXZ(ix + 0.5f, iz + 0.5f, resolution);
                alphas[iz, ix, LayerAt(world.x, world.y)] = 1f;
            }
        }
        return alphas;
    }

    /// <summary>Picks the texture for one spot of ground.</summary>
    int LayerAt(float x, float z)
    {
        float h = TerrainShape.Height(shape, x, z);
        bool atStreetLevel = h <= shape.streetHeight + StreetTolerance && z < shape.BackZ;
        if (atStreetLevel && z >= roadZ.x && z <= roadZ.y) return Road;
        if (atStreetLevel && z < shape.FrontZ) return Sidewalk;
        if (TerrainShape.SlopeDegrees(shape, x, z) > rockSlope) return Rock;
        if (TerrainShape.PathBlend(shape, x) > 0.5f && z >= shape.FrontZ - 2f) return Dirt;
        return Grass;
    }

    Vector2 WorldXZ(float ix, float iz, float steps)
    {
        Vector3 origin = transform.position;
        return new Vector2(origin.x + ix / steps * size.x, origin.z + iz / steps * size.z);
    }

    TerrainLayer[] MakeLayers()
    {
        var result = new TerrainLayer[layerColors.Length];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = new TerrainLayer
            {
                name = "Layer " + i,
                diffuseTexture = NoiseTexture(layerColors[i], i),
                tileSize = new Vector2(tileSize, tileSize),
            };
        }
        return result;
    }

    /// <summary>
    /// A small texture with soft blotches and speckles. Built only from waves that repeat
    /// exactly across the texture and from per-pixel noise, so it tiles without seams.
    /// </summary>
    // Texture noise: wave counts across the texture (whole numbers, so the texture tiles), strengths and per-layer phase.
    const float BlotchWavesU = 2f, BlotchWavesV = 3f, BlotchStrength = 0.08f;
    const float DiagonalWavesU = 5f, DiagonalWavesV = 4f, DiagonalStrength = 0.05f;
    const float PhaseU = 0.3f, PhaseV = 0.7f;
    const float SpeckleStrength = 0.18f;

    Texture2D NoiseTexture(Color color, int seed)
    {
        var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, true) { name = "Layer texture " + seed };
        var rng = new System.Random(seed + 1);
        float tau = Mathf.PI * 2f;
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float u = x / (float)textureSize, v = y / (float)textureSize;
                float blotch = Mathf.Sin(tau * (u * BlotchWavesU + seed * PhaseU)) * Mathf.Sin(tau * (v * BlotchWavesV + seed * PhaseV)) * BlotchStrength
                             + Mathf.Sin(tau * (u * DiagonalWavesU + v * DiagonalWavesV)) * DiagonalStrength;
                float speckle = ((float)rng.NextDouble() - 0.5f) * SpeckleStrength; // -0.5..0.5
                float shade = 1f + blotch + speckle;
                texture.SetPixel(x, y, new Color(color.r * shade, color.g * shade, color.b * shade, 1f));
            }
        }
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.Apply();
        return texture;
    }
}
