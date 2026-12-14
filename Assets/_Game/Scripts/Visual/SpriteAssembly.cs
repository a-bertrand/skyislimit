using System;
using UnityEngine;

/// <summary>Assemblage enregistré dans l'éditeur ; aucun placement n'est recalculé en jeu.</summary>
[DisallowMultipleComponent]
public sealed class SpriteAssembly : MonoBehaviour
{
    [HideInInspector] public SpriteRenderer reference;
    [HideInInspector] public Texture2D texture;
    [HideInInspector] public Vector2 originPixels;
    [HideInInspector] public float pixelsPerUnit = 32;
    [HideInInspector] public Vector2 reflection = Vector2.one;
    [HideInInspector] public LevelVisualResources resources;
    [HideInInspector] public Piece[] pieces = Array.Empty<Piece>();

    [Serializable]
    public sealed class Piece
    {
        public Sprite sprite;
        public Sprite canvasSprite;
        public SpriteRenderer renderer;
    }
}
