using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Explicit repair for the terrain sheet; never changes scene objects.</summary>
[InitializeOnLoad]
public static class DesertTerrain70Import
{
    const string Atlas = "Assets/_Game/Art/DesertModular/Atlas70/desert-sol-plateformes-montagnes-70.png";
    const string Request = "Logs/terrain70-import-request.txt";
    const string Report = "output/desert-terrain-70/_work/unity-import.txt";

    static DesertTerrain70Import() => EditorApplication.delayCall += RunRequestedRepair;

    static void RunRequestedRepair()
    {
        if (!File.Exists(Request)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += RunRequestedRepair;
            return;
        }
        File.Delete(Request);
        try { Repair(); }
        catch (Exception e)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report, "FAIL\n" + e);
            Debug.LogException(e);
        }
    }

    [MenuItem("Tools/RPG/Terrain desert/Decouper en 70 x 70")]
    public static void Repair()
    {
        var scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;
        var importer = AssetImporter.GetAtPath(Atlas) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Texture introuvable : " + Atlas);
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width != 1120 || height != 700) throw new InvalidOperationException("Le PNG source doit mesurer 1120 x 700.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 70;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.mipmapEnabled = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteExtrude = 0;
        importer.SetTextureSettings(settings);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects();
        var rects = new List<SpriteRect>();
        for (int row = 0; row < 10; row++)
        for (int col = 0; col < 16; col++)
        {
            var rect = new Rect(col * 70, (9 - row) * 70, 70, 70);
            var existing = previous.FirstOrDefault(p => p.rect == rect);
            rects.Add(new SpriteRect
            {
                name = existing != null ? existing.name : $"Terrain_C{col + 1:00}_L{row + 1:00}",
                spriteID = existing != null ? existing.spriteID : GUID.Generate(),
                rect = rect,
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(.5f, .5f),
                border = Vector4.zero
            });
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
            rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();

        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas);
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().ToArray();
        if (texture.width != width || texture.height != height || sprites.Length != 160)
            throw new InvalidOperationException("Dimensions importees ou nombre de sprites incorrects.");
        var positions = new HashSet<Vector2>();
        foreach (var sprite in sprites)
        {
            if (sprite.rect.size != new Vector2(70, 70) || sprite.pixelsPerUnit != 70
                || sprite.rect.x % 70 != 0 || sprite.rect.y % 70 != 0
                || Mathf.Abs(sprite.bounds.size.x - 1) > .001f || Mathf.Abs(sprite.bounds.size.y - 1) > .001f
                || !positions.Add(sprite.rect.position))
                throw new InvalidOperationException("Decoupage incorrect : " + sprite.name);
        }
        if (SceneManager.GetActiveScene() != scene || scene.isDirty != wasDirty)
            throw new InvalidOperationException("La scene active a change pendant l'import.");
        Directory.CreateDirectory(Path.GetDirectoryName(Report));
        File.WriteAllText(Report, $"PASS\nAsset={Atlas}\nSource={width}x{height}\nImported={texture.width}x{texture.height}\n"
            + $"Sprites={sprites.Length}\nRect=70x70\nOffset=0\nPadding=0\nPPU=70\nWorldSize=1x1\n"
            + $"Scene={scene.name}\nSceneDirtyPreserved={wasDirty}\n");
        Selection.activeObject = texture;
        EditorGUIUtility.PingObject(texture);
        Debug.Log("Terrain desert : 160 sprites de 70 x 70, 70 PPU, verifies apres import.");
    }
}
