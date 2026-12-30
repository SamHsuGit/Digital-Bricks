using UnityEngine;

[CreateAssetMenu(fileName = "Biome", menuName = "ProcGen/Biome")]
public class Biome : ScriptableObject
{
    [Header("Biome Attributes")]
    public int terrainGenAlgorithm; // selectable terrainGenAlgorithm
    public bool generateClouds;
    public bool generateUpperLevelTerrain;
    public float peaksAndValleysMultiplier; // increased slightly for mesa
    public float ravinesThreshhold; // increased slightly for mesa
    public float weirdnessMultiplier;
    public float continentalnessMultiplier;
    public byte highestLevelBlockID;
    public byte cloudBlockID;
    public byte surfaceBlock;
    public byte subsurfaceBlockID;
    public byte soilBlock; // used to put a soil layer between top layer and subsurface layer
    public byte caveBlockID1;
    public byte caveBlockID2;
    public byte caveBlockID3;
    public byte sandBlockID;
    public byte coreLavaBlockID;
    public byte lowestLevelBlockID;
    public SurfaceOb[] underwaterStructures; // for best performance do not add more than 2 values
    public SurfaceOb[] smallFlora; // for best performance do not add more than 2 values
    public SurfaceOb[] largeFlora; // for best performance do not add more than 2 values
    public SurfaceOb[] undergroundStructures; // for best performance do not add more than 1 value
    public Lode[] lodes;

    public Biome() // default constructor
    {
        generateClouds = true;
        peaksAndValleysMultiplier = 1f;
        surfaceBlock = 13;
        soilBlock = 6;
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
    //public float floraZoneScale = 1.3f;
    //[Range(0.1f, 1f)]
    //public float floraZoneThreshold = 0.6f;
    public float floraPlacementScale = 15f;
    [Range(0.1f, 1f)]
    public float floraPlacementThreshold = 0.8f;
    public float placementOffset = 1;
    public int minHeight = 5;
    public int maxHeight = 12;
    public int minRadius = 4;
    public int maxRadius = 8;
}