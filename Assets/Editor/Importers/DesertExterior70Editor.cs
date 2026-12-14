using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class DesertExterior70Editor
{
    public const string AtlasPath = "Assets/_Game/Art/DesertModular/Exterieur70/desert-exterieur-70.png";
    public const string PrefabFolder = "Assets/_Game/Prefabs/DesertModular/Exterieur70";
    public const string PalettePath = "Assets/_Game/Art/Palettes/Desert-Exterieur-70.prefab";
    const string ArtFolder = "Assets/_Game/Art/DesertModular/Exterieur70/";
    const string Work = "output/desert-exterieur-70/_work/";

    [MenuItem("Tools/RPG/Desert exterieur 70/Verifier les lumieres")]
    public static void CheckLighting() => CaveSandLightingChecks.ValidatePrefabs(PrefabFolder, Work, 40, 8, new Vector2(11, 7));

    [MenuItem("Tools/RPG/Desert exterieur 70/Preparer la palette et les 40 prefabs")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Quitter Play avant de preparer les assets.");
        var active = SceneManager.GetActiveScene();
        bool dirty = active.isDirty;
        AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        DesertAtlas70Importer.ValidateAtlas(AtlasPath, 50, 44, Work + "unity-validation.txt");
        var material = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        if (material == null) throw new InvalidOperationException("Sprite-Lit-Default introuvable.");
        DesertBiomePrefabs.PrepareDecorations(AtlasPath, PrefabFolder, ArtFolder + "Decors.asset", Work + "prefabs-validation.txt", Decorations(), material);
        PreparePalette(material);
        Validate();
        if (SceneManager.GetActiveScene() != active || active.isDirty != dirty) throw new InvalidOperationException("Etat de la scene active modifie.");
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath);
        EditorGUIUtility.PingObject(Selection.activeObject);
    }

    static List<DesertBiomePrefabs.Decoration> Decorations()
    {
        var result = new List<DesertBiomePrefabs.Decoration>();
        string[] trees = { "Parasol", "Fourchu", "Incline", "Jeune", "Ancien", "Entrelace", "Haut", "Courbe", "Racines", "Etage" };
        string[] rocks = { "Stratifie", "Etage", "Fendu", "Dalle", "Groupe", "Colonne", "Massif", "Double", "Erode", "Eboulis" };
        string[] plants = { "Herbe-Doree", "Herbe-Bleue", "Buisson-Sec", "Succulente", "Epineux", "Roseaux", "Cactus-Bas", "Herbe-Claire", "Cactus-Branche", "Buisson-Courbe" };
        string[] cliffs = { "Front-A", "Front-B", "Angle-NO", "Angle-NE", "Retour-O", "Retour-E", "Angle-SO", "Angle-SE", "Renfoncement", "Terminaison" };
        for (int index = 0; index < 10; index++)
        {
            result.Add(new DesertBiomePrefabs.Decoration { Name = $"Arbre-{index + 1:00}-{trees[index]}", Cells = new RectInt(index * 5, 23, 5, 5), Solid = true, Tree = true });
            result.Add(new DesertBiomePrefabs.Decoration { Name = $"Rocher-{index + 1:00}-{rocks[index]}", Cells = new RectInt(index * 3, 28, 3, 3), Solid = true });
            result.Add(new DesertBiomePrefabs.Decoration { Name = $"Plante-{index + 1:00}-{plants[index]}", Cells = new RectInt(30 + index * 2, 28, 2, 2) });
            result.Add(new DesertBiomePrefabs.Decoration { Name = $"Falaise-{index + 1:00}-{cliffs[index]}", Cells = new RectInt(index % 5 * 10, 32 + index / 5 * 6, 10, 6), Solid = true, Cliff = true });
        }
        return result;
    }

    static Dictionary<Vector2Int, string> CellNames()
    {
        var names = new Dictionary<Vector2Int, string>();
        foreach (string line in File.ReadLines(Work + "inventaire.csv").Skip(1))
        {
            string[] values = line.Split(',');
            int left = int.Parse(values[1]), top = int.Parse(values[2]);
            int width = int.Parse(values[3]), height = int.Parse(values[4]);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                names.Add(new Vector2Int(left + x, top + y), values[0] + (width * height == 1 ? "" : $"_C{x + 1:00}_L{y + 1:00}"));
        }
        return names;
    }

    static void PreparePalette(Material material)
    {
        string tilesPath = ArtFolder + "TerrainTiles.asset";
        var main = AssetDatabase.LoadMainAssetAtPath(tilesPath);
        if (!(main is LevelVisualResources))
        {
            var container = ScriptableObject.CreateInstance<LevelVisualResources>();
            container.name = "TerrainTiles";
            if (main == null) AssetDatabase.CreateAsset(container, tilesPath);
            else
            {
                AssetDatabase.AddObjectToAsset(container, tilesPath);
                AssetDatabase.SetMainObject(container, tilesPath);
                main.name = "Sable_Variation_01";
                EditorUtility.SetDirty(main);
                AssetDatabase.SaveAssetIfDirty(main);
            }
        }
        var existing = AssetDatabase.LoadAllAssetsAtPath(tilesPath).OfType<Tile>().ToDictionary(tile => tile.name);
        var sprites = AssetDatabase.LoadAllAssetsAtPath(AtlasPath).OfType<Sprite>().ToDictionary(sprite => sprite.name);
        var names = CellNames();
        var tiles = new Dictionary<Vector3Int, Tile>();
        foreach (var pair in names)
        {
            int column = pair.Key.x, row = pair.Key.y;
            if (row > 21) continue;
            if (!existing.TryGetValue(pair.Value, out var tile))
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = pair.Value;
                AssetDatabase.AddObjectToAsset(tile, tilesPath);
            }
            tile.sprite = sprites[$"DesertExt_C{column + 1:00}_L{row + 1:00}"];
            tile.color = Color.white;
            tile.transform = Matrix4x4.identity;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            tiles.Add(new Vector3Int(column, -row, 0), tile);
        }
        AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(tilesPath));
        if (!File.Exists(PalettePath)) DesertAtlas70Editor.CreatePalette(tiles, PalettePath, "Desert-Exterieur-70", material);
    }

    [MenuItem("Tools/RPG/Desert exterieur 70/Verifier les assets")]
    public static void Validate()
    {
        DesertAtlas70Importer.ValidateAtlas(AtlasPath, 50, 44, Work + "unity-validation.txt");
        var report = new StringBuilder("PASS\n");
        foreach (var item in Decorations())
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + item.Name + ".prefab");
            if (prefab == null) throw new InvalidOperationException("Prefab absent " + item.Name);
            var renderer = prefab.GetComponentInChildren<SpriteRenderer>();
            if (!CaveSandLightingChecks.Supports2DLighting(renderer.sharedMaterial)) throw new InvalidOperationException("Materiau incompatible avec les lumieres " + item.Name);
            if (item.Cliff && (prefab.GetComponent<PolygonCollider2D>() == null || prefab.transform.Find(CliffSortingEditor.AnchorName) == null)) throw new InvalidOperationException("Emprise de falaise incorrecte " + item.Name);
            if (!item.Solid && prefab.GetComponent<Collider2D>() != null) throw new InvalidOperationException("Plante non traversable " + item.Name);
            report.AppendLine(item.Name + "=PASS");
        }
        var palette = AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath);
        var grid = palette.GetComponent<Grid>();
        var map = palette.GetComponentInChildren<Tilemap>();
        if (grid.cellSize.x != 1 || grid.cellSize.y != 1 || grid.cellGap != Vector3.zero) throw new InvalidOperationException("Grille de palette incorrecte.");
        var expected = CellNames().Where(pair => pair.Key.y <= 21).ToArray();
        foreach (var pair in expected)
        {
            var tile = map.GetTile<Tile>(new Vector3Int(pair.Key.x, -pair.Key.y, 0));
            if (tile == null || tile.name != pair.Value) throw new InvalidOperationException("Rangement de palette incorrect " + pair.Value);
        }
        report.AppendLine("Prefabs=40\nBoundaryCliffs=10\nSolidDecorations=30\nWalkThroughPlants=10\nTerrainTiles=" + expected.Length);
        File.WriteAllText(Work + "assets-validation.txt", report.ToString());
    }
}
