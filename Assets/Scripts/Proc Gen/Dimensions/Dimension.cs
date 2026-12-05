using UnityEngine;

[CreateAssetMenu(fileName = "Planet", menuName = "ProcGen/Planet")]
public class Dimension : ScriptableObject
{
    [Header("Planet Attributes")]
    public string planetName;
    [Header("Surface Attributes")]
    public Biome[] biomes;
    public byte blockIDsubsurface;
    public byte blockIDwater;
    [Header("Flora Attributes")]
    public bool hasAtmosphere;
    public bool isAlive; // controls if the world is hospitable to flora
}
