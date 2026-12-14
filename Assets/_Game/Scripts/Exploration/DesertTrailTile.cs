using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Tuile de chemin : raccorde les neuf morceaux de terrain aux cellules voisines.</summary>
[CreateAssetMenu(menuName = "RPG/Tuile de chemin désert")]
public sealed class DesertTrailTile : TileBase
{
    [Tooltip("Neuf sprites : de gauche à droite, rangée du bas puis milieu puis haut.")]
    public Sprite[] patches = new Sprite[9];

    public override void RefreshTile(Vector3Int position, ITilemap tilemap)
    {
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++) tilemap.RefreshTile(position + new Vector3Int(x, y, 0));
    }

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        bool Has(Vector3Int delta) => tilemap.GetTile(position + delta) == this;
        int x = !Has(Vector3Int.left) ? 0 : !Has(Vector3Int.right) ? 2 : 1;
        int y = !Has(Vector3Int.down) ? 0 : !Has(Vector3Int.up) ? 2 : 1;
        tileData.sprite = patches[y * 3 + x];
        tileData.color = Color.white;
        tileData.transform = Matrix4x4.identity;
        tileData.flags = TileFlags.LockColor | TileFlags.LockTransform;
        tileData.colliderType = Tile.ColliderType.None;
    }
}
