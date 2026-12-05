using UnityEngine;

[CreateAssetMenu(fileName = "Biome", menuName = "ProcGen/Biome")]
public class Biome : ScriptableObject
{
    [Header("Biome Attributes")]
    public bool generateClouds;
    public float peaksAndValleysMultiplier; // increased slightly for mesa
    [HideInInspector] public byte surfaceBlock; // this value is changed by other scripts depending on dimension
    public byte subsurfaceBlock; // used to generate ice caves in cold biomes
    public byte soilBlock; // used to put a soil layer between top layer and subsurface layer
    public byte waterBlock;
    public byte caveBlockID1;
    public byte caveBlockID2;
    public SurfaceOb[] underwaterStructures; // for best performance do not add more than 2 values
    // public SurfaceOb[] mediumStructures; // for best performance do not add more than 2 values
    // public SurfaceOb[] largeStructures; // for best performance do not add more than 2 values
    public SurfaceOb[] smallFlora; // for best performance do not add more than 2 values
    public SurfaceOb[] largeFlora; // for best performance do not add more than 2 values
    public SurfaceOb[] undergroundStructures; // for best performance do not add more than 1 value
    public Lode[] lodes;
    public Material material;

    public Biome() // default constructor
    {
        generateClouds = true;
        peaksAndValleysMultiplier = 1f;
        surfaceBlock = 13;
        subsurfaceBlock = 3;
        soilBlock = 6;
        waterBlock = 37;
        caveBlockID1 = 3;
        caveBlockID2 = 3;
    }
}

[System.Serializable]
public class Lode
{
    public string nodeName;
    public byte blockID;
    public int minHeight;
    public int maxHeight;
    public float scale;
    public float threshold;
    public float noiseOffset;
}

[System.Serializable]
public class SurfaceOb
{
    public string name;
    public int floraIndex;
    public byte blockID;
    public float floraZoneScale = 1.3f;
    [Range(0.1f, 1f)]
    public float floraZoneThreshold = 0.6f;
    public float floraPlacementScale = 15f;
    [Range(0.1f, 1f)]
    public float floraPlacementThreshold = 0.8f;
    public float placementOffset = 1;
    public int minHeight = 5;
    public int maxHeight = 12;
    public int minRadius = 4;
    public int maxRadius = 8;
}