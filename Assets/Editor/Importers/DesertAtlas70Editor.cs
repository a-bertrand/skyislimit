using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

/// <summary>Fixed import contract for the new atlas only; existing artwork is untouched.</summary>
public sealed class DesertAtlas70Importer : AssetPostprocessor
{
    public const string CompleteBiomePath = "Assets/_Game/Art/DesertModular/Complet70/desert-complet-70.png";

    void OnPreprocessTexture()
    {
        bool completeBiome = assetPath == CompleteBiomePath;
        bool cave = assetPath == CaveSand70Editor.AtlasPath;
        bool exterior = assetPath == DesertExterior70Editor.AtlasPath;
        if (assetPath != DesertAtlas70Editor.AtlasPath && !completeBiome && !cave && !exterior) return;
        int rows = exterior ? 44 : completeBiome || cave ? 28 : 9;
        int columns = exterior ? 50 : cave ? 24 : completeBiome ? 32 : 16;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 70;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = completeBiome || exterior ? 4096 : 2048;
        importer.mipmapEnabled = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.isReadable = false;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteExtrude = 0;
        importer.SetTextureSettings(settings);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects().ToDictionary(rect => rect.name, rect => rect.spriteID);
        var rects = new List<SpriteRect>();
        for (int row = 0; row < rows; row++)
        for (int col = 0; col < columns; col++)
        {
            string name = exterior ? $"DesertExt_C{col + 1:00}_L{row + 1:00}" : cave ? $"Grotte_C{col + 1:00}_L{row + 1:00}" : completeBiome ? $"Desert_C{col + 1:00}_L{row + 1:00}" : DesertAtlas70Editor.SpriteName(col, row);
            rects.Add(new SpriteRect
            {
                name = name,
                spriteID = previous.TryGetValue(name, out var id) ? id : GUID.Generate(),
                rect = new Rect(col * 70, (rows - 1 - row) * 70, 70, 70),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                border = Vector4.zero
            });
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
        provider.Apply();
    }

    [MenuItem("Tools/RPG/Palette desert 70/Verifier le desert complet")]
    public static void ValidateCompleteBiome()
    {
        ValidateAtlas(CompleteBiomePath, 32, 28, "output/desert-complet-70/_work/unity-validation.txt");
    }

    internal static void ValidateAtlas(string path, int columns, int rows, string report)
    {
        int width = columns * 70, height = rows * 70, count = columns * rows;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null || texture.width != width || texture.height != height)
            throw new InvalidOperationException($"La texture {path} doit mesurer {width} x {height} dans Unity.");

        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        if (sprites.Length != count)
            throw new InvalidOperationException($"{count} rectangles de decoupage attendus pour {path}, {sprites.Length} obtenus.");
        foreach (var sprite in sprites)
        {
            if (sprite.rect.width != 70 || sprite.rect.height != 70
                || sprite.rect.x % 70 != 0 || sprite.rect.y % 70 != 0
                || Mathf.Abs(sprite.pixelsPerUnit - 70) > .001f
                || Mathf.Abs(sprite.bounds.size.x - 1) > .001f
                || Mathf.Abs(sprite.bounds.size.y - 1) > .001f)
                throw new InvalidOperationException("Decoupage ou echelle incorrecte pour " + sprite.name);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.maxTextureSize < Math.Max(width, height) || importer.filterMode != FilterMode.Point
            || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            throw new InvalidOperationException("Reglages de texture incorrects pour le desert complet.");

        Directory.CreateDirectory(Path.GetDirectoryName(report));
        File.WriteAllText(report, $"PASS\nImportedTexture={width}x{height}\nSpriteRects={count}\nSpriteSize=70x70\n"
            + "PixelsPerUnit=70\nWorldSize=1x1\nFilter=Point\nCompression=None\nMipmaps=False\n"
            + "MaxSize=" + importer.maxTextureSize + "\n");
        Debug.Log($"Atlas verifie dans Unity, {count} cases de 70 pixels pour {path}.");
    }
}

[InitializeOnLoad]
public static class DesertAtlas70Editor
{
    public const string AtlasPath = "Assets/_Game/Art/DesertModular/Atlas70/desert-atlas-70-v2.png";
    public const string PalettePath = "Assets/_Game/Art/Palettes/Desert70.prefab";
    const string TilesPath = "Assets/_Game/Art/DesertModular/Atlas70/Desert70Tiles.asset";
    const string ReportPath = "output/desert-atlas-70-v2/unity-validation.txt";
    static bool building;

    static DesertAtlas70Editor() => EditorApplication.delayCall += PrepareIfMissing;

    static void PrepareIfMissing()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += PrepareIfMissing;
            return;
        }
        if (File.Exists(AtlasPath) && (!File.Exists(PalettePath) || !File.Exists(ReportPath))) Prepare(false);
    }

    [MenuItem("Tools/RPG/Palette desert 70/Preparer et verifier")]
    public static void PrepareMenu() => Prepare(true);

    public static string SpriteName(int col, int row)
    {
        string family = row < 4 ? new[] { "Chemin", "Plateau", "EauPeuProfonde", "EauProfonde" }[col / 4]
            : row == 4 && col < 4 ? "Sable"
            : row >= 4 && row <= 5 && col >= 4 && col <= 8 ? "Falaise"
            : row >= 4 && row <= 5 && col >= 9 && col <= 10 ? "Rampe"
            : row >= 4 && row <= 5 && col == 11 ? "Escalier"
            : row >= 4 && row <= 5 && col >= 12 && col <= 13 ? "Grotte"
            : "Decor";
        return $"{family}_C{col:00}_L{row:00}";
    }

    static void Prepare(bool select)
    {
        if (building) return;
        building = true;
        var activeBefore = SceneManager.GetActiveScene();
        bool dirtyBefore = activeBefore.isDirty;
        try
        {
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            if (texture == null || texture.width != 1120 || texture.height != 630)
                throw new InvalidOperationException("L'atlas importe doit mesurer exactement 1120 x 630.");
            var sprites = AssetDatabase.LoadAllAssetsAtPath(AtlasPath).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            if (sprites.Count != 144) throw new InvalidOperationException("144 cases de 70 pixels attendues.");

            var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color32[] sourcePixels;
            try
            {
                if (!ImageConversion.LoadImage(pixels, File.ReadAllBytes(AtlasPath))) throw new IOException("PNG invalide.");
                sourcePixels = pixels.GetPixels32();
            }
            finally { Object.DestroyImmediate(pixels); }

            var existing = AssetDatabase.LoadAllAssetsAtPath(TilesPath).OfType<Tile>().ToDictionary(tile => tile.name);
            var placed = new Dictionary<Vector3Int, Tile>();
            bool containerExists = File.Exists(TilesPath);
            foreach (var sprite in sprites.Values)
            {
                if (sprite.rect.width != 70 || sprite.rect.height != 70 || Mathf.Abs(sprite.pixelsPerUnit - 70) > 0.001f)
                    throw new InvalidOperationException("Un sprite n'utilise pas le contrat 70 pixels / 70 PPU.");
                int x = Mathf.RoundToInt(sprite.rect.x), y = Mathf.RoundToInt(sprite.rect.y);
                bool visible = false;
                for (int py = 0; py < 70 && !visible; py++)
                for (int px = 0; px < 70 && !visible; px++)
                    visible = sourcePixels[(y + py) * 1120 + x + px].a > 0;
                if (!visible) continue;
                if (Mathf.Abs(sprite.bounds.size.x - 1) > 0.001f || Mathf.Abs(sprite.bounds.size.y - 1) > 0.001f)
                    throw new InvalidOperationException("Un sprite ne mesure pas une unite dans Unity.");
                if (!existing.TryGetValue(sprite.name, out var tile))
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = sprite.name;
                    if (!containerExists) { AssetDatabase.CreateAsset(tile, TilesPath); containerExists = true; }
                    else AssetDatabase.AddObjectToAsset(tile, TilesPath);
                }
                tile.sprite = sprite;
                tile.color = Color.white;
                tile.transform = Matrix4x4.identity;
                tile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                placed.Add(new Vector3Int(x / 70, y / 70, 0), tile);
            }
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(TilesPath));
            if (!File.Exists(PalettePath)) CreatePalette(placed);

            var palette = AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath);
            var grid = palette.GetComponent<Grid>();
            var map = palette.GetComponentInChildren<Tilemap>();
            if (grid.cellSize.x != 1 || grid.cellSize.y != 1 || grid.cellGap != Vector3.zero
                || grid.transform.localScale != Vector3.one || map.transform.localScale != Vector3.one)
                throw new InvalidOperationException("La palette doit utiliser des cases 1 x 1 sans espacement ni mise a l'echelle.");
            int count = 0;
            foreach (var position in map.cellBounds.allPositionsWithin) if (map.HasTile(position)) count++;
            if (count != placed.Count) throw new InvalidOperationException("Le nombre de tuiles de la palette ne correspond pas au PNG.");
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            if (importer.filterMode != FilterMode.Point || importer.mipmapEnabled
                || importer.textureCompression != TextureImporterCompression.Uncompressed)
                throw new InvalidOperationException("Reglages de texture non conformes.");
            if (SceneManager.GetActiveScene() != activeBefore || activeBefore.isDirty != dirtyBefore)
                throw new InvalidOperationException("L'etat de la scene active a change pendant la preparation.");
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, $"PASS\nTexture=1120x630\nSpriteRects={sprites.Count}\n" +
                $"PaintableTiles={placed.Count}\nSpriteSize=70x70 pixels\nPixelsPerUnit=70\nWorldSize=1x1\n" +
                $"PaletteCellSize=1x1\nFilter=Point\nCompression=None\nMipmaps=False\nPalette={PalettePath}\n" +
                $"ActiveScenePreserved={activeBefore.name}\nDirtyStatePreserved={dirtyBefore}\n");
            if (select) { Selection.activeObject = palette; EditorGUIUtility.PingObject(palette); }
            Debug.Log("Palette Desert70 prete : 70 pixels par case, 70 PPU, Grid 1x1.");
        }
        catch (Exception exception)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, "FAIL\n" + exception);
            Debug.LogException(exception);
        }
        finally { building = false; }
    }

    internal static void CreatePalette(Dictionary<Vector3Int, Tile> tiles, string palettePath = PalettePath,
        string paletteName = "Desert70", Material material = null)
    {
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(paletteName, typeof(Grid)) { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(root, preview);
            root.hideFlags = HideFlags.None;
            var grid = root.GetComponent<Grid>();
            grid.cellSize = new Vector3(1, 1, 0);
            grid.cellGap = Vector3.zero;
            var layer = new GameObject("Palette", typeof(Tilemap), typeof(TilemapRenderer));
            SceneManager.MoveGameObjectToScene(layer, preview);
            layer.transform.SetParent(root.transform, false);
            var map = layer.GetComponent<Tilemap>();
            if (material != null) layer.GetComponent<TilemapRenderer>().sharedMaterial = material;
            foreach (var pair in tiles) map.SetTile(pair.Key, pair.Value);
            map.CompressBounds();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, palettePath);
            var settings = ScriptableObject.CreateInstance<GridPalette>();
            settings.name = "Palette Settings";
            settings.cellSizing = GridPalette.CellSizing.Manual;
            settings.transparencySortMode = TransparencySortMode.Default;
            settings.transparencySortAxis = Vector3.forward;
            AssetDatabase.AddObjectToAsset(settings, prefab);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }
}
