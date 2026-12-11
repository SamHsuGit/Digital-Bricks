using UnityEngine;

[CreateAssetMenu(fileName = "Planet", menuName = "ProcGen/Planet")]
public class Dimension : ScriptableObject
{
    [Header("Dimension Attributes")]
    public Biome[] biomes;
    public byte waterBlockID;
    public bool hasAtmosphere;
    public Color cameraBackgroundColor;
}
