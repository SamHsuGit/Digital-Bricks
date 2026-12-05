using UnityEngine;

[CreateAssetMenu(fileName = "Planet", menuName = "ProcGen/Planet")]
public class Dimension : ScriptableObject
{
    [Header("Planet Attributes")]
    public string planetName;
    [Header("Surface Attributes")]
    public Biome[] biomes;
    public byte blockIDsubsurface;
    // public byte blockIDcore;
    public byte blockIDwater;
    // public byte blockIDBiome00;
    // public byte blockIDBiome01;
    // public byte blockIDBiome02;
    // public byte blockIDBiome03;
    // public byte blockIDBiome04;
    // public byte blockIDBiome05;
    // public byte blockIDBiome06;
    // public byte blockIDBiome07;
    // public byte blockIDBiome08;
    [Header("Flora Attributes")]
    public bool hasAtmosphere;
    public bool isAlive; // controls if the world is hospitable to flora
}
