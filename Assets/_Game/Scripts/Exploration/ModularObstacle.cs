using UnityEngine;

/// <summary>Décor indépendant ; son collider représente son emprise au sol.</summary>
public sealed class ModularObstacle : MonoBehaviour
{
    public enum Kind { Cliff, Boulder, Tree, Cargo, Cave }
    public Kind kind;
    public SpriteRenderer body;
}
