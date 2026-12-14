using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Références du terrain modulaire, entièrement éditable hors Play.</summary>
public sealed class ModularDesert : MonoBehaviour
{
    public Tilemap sand;
    public Tilemap trail;
    public Tilemap landingPad;
    public int pixelsPerUnit = 32;
    public Vector2Int referenceResolution = new Vector2Int(640, 360);
}
