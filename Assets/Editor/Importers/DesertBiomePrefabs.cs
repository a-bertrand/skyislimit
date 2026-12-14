using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Whole decoration sprites and placeable prefabs sharing the desert atlas.</summary>
public static class DesertBiomePrefabs
{
    public const string Folder = "Assets/_Game/Prefabs/DesertModular/Complet70";
    const string ResourcesPath = "Assets/_Game/Art/DesertModular/Complet70/Decors.asset";
    const string ReportPath = "output/desert-complet-70/_work/prefabs-validation.txt";

    internal sealed class Decoration
    {
        public string Name;
        public RectInt Cells;
        public bool Solid;
        public bool Tree;
        public bool Cliff;
    }

    static List<Decoration> Decorations()
    {
        var result = new List<Decoration>();
        string[] trees = { "Parasol", "Fourchu", "Incline", "Jeune", "Ancien" };
        string[] rocks = { "Stratifie", "Haut", "Fendu", "Dalles", "Petit", "Plat", "Groupe", "Allonge" };
        string[] plants = { "Herbe-Doree", "Herbe-Bleue", "Buisson-Sec", "Succulente" };
        for (int index = 0; index < 5; index++)
            result.Add(new Decoration { Name = "Arbre-" + trees[index], Cells = new RectInt(index * 4, 14, 4, 5), Solid = true, Tree = true });
        for (int index = 0; index < 8; index++)
        {
            int cells = index < 4 ? 3 : 2;
            result.Add(new Decoration { Name = "Rocher-" + rocks[index], Solid = true,
                Cells = new RectInt(20 + index % 4 * 3, index < 4 ? 14 : 17, cells, cells) });
        }
        for (int index = 0; index < 4; index++)
            result.Add(new Decoration { Name = plants[index], Cells = new RectInt(24 + index * 2, 20, 2, 2) });
        return result;
    }

    static Sprite WholeSprite(Texture2D atlas, Color32[] pixels, Decoration item, out float footprintWidth)
    {
        int left = item.Cells.x * 70, bottom = atlas.height - item.Cells.yMax * 70;
        int right = left + item.Cells.width * 70, top = bottom + item.Cells.height * 70;
        int minX = right, minY = top, maxX = left, maxY = bottom;
        for (int y = bottom; y < top; y++)
        for (int x = left; x < right; x++)
        {
            if (pixels[y * atlas.width + x].a < 160) continue;
            minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
            minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
        }
        if (minX > maxX) throw new InvalidOperationException("Decor vide pour " + item.Name);
        int footLeft = maxX, footRight = minX;
        int footHeight = Math.Min(18, Math.Max(6, (maxY - minY) / 10));
        for (int y = minY; y <= Math.Min(maxY, minY + footHeight); y++)
        for (int x = minX; x <= maxX; x++)
        {
            if (pixels[y * atlas.width + x].a < 160) continue;
            footLeft = Math.Min(footLeft, x); footRight = Math.Max(footRight, x);
        }
        var rect = new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        var pivot = new Vector2(((footLeft + footRight) * .5f - minX) / rect.width,
            Mathf.Min(8, rect.height * .1f) / rect.height);
        footprintWidth = (footRight - footLeft + 1) / 70f;
        var sprite = Sprite.Create(atlas, rect, pivot, 70, 0, SpriteMeshType.FullRect);
        sprite.name = item.Name;
        return sprite;
    }

    [MenuItem("Tools/RPG/Palette desert 70/Creer les prefabs du desert complet")]
    public static void Prepare()
    {
        DesertAtlas70Importer.ValidateCompleteBiome();
        PrepareDecorations(DesertAtlas70Importer.CompleteBiomePath, Folder, ResourcesPath, ReportPath, Decorations());
    }

    internal static void PrepareDecorations(string atlasPath, string folder, string resourcesPath,
        string reportPath, List<Decoration> decorations, Material material = null)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Quitter Play pour preparer les prefabs.");
        var active = SceneManager.GetActiveScene();
        bool dirty = active.isDirty;
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
        var resources = AssetDatabase.LoadAssetAtPath<LevelVisualResources>(resourcesPath);
        if (resources == null)
        {
            resources = ScriptableObject.CreateInstance<LevelVisualResources>();
            resources.name = "Decors " + Path.GetFileName(folder);
            AssetDatabase.CreateAsset(resources, resourcesPath);
        }
        var existing = AssetDatabase.LoadAllAssetsAtPath(resourcesPath).OfType<Sprite>().ToDictionary(sprite => sprite.name);
        if (material == null)
        {
            var reference = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/DesertModular/Rocher-Bas.prefab");
            material = reference.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
        }
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        var preview = EditorSceneManager.NewPreviewScene();
        var report = new StringBuilder("PASS\n");
        int created = 0;
        try
        {
            if (!ImageConversion.LoadImage(source, File.ReadAllBytes(atlasPath)))
                throw new IOException("PNG des decors illisible.");
            var pixels = source.GetPixels32();
            foreach (var item in decorations)
            {
                var generated = WholeSprite(atlas, pixels, item, out float footprintWidth);
                if (!existing.TryGetValue(item.Name, out var sprite))
                {
                    sprite = generated;
                    AssetDatabase.AddObjectToAsset(sprite, resources);
                }
                else
                {
                    EditorUtility.CopySerialized(generated, sprite);
                    Object.DestroyImmediate(generated);
                    EditorUtility.SetDirty(sprite);
                }
                AssetDatabase.SaveAssetIfDirty(sprite);
                string path = folder + "/" + item.Name + ".prefab";
                if (!File.Exists(path))
                {
                    var root = new GameObject(item.Name);
                    SceneManager.MoveGameObjectToScene(root, preview);
                    var visualObject = item.Cliff ? new GameObject("Visuel") : root;
                    if (item.Cliff) visualObject.transform.SetParent(root.transform, false);
                    var renderer = visualObject.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.sharedMaterial = material;
                    renderer.spriteSortPoint = SpriteSortPoint.Pivot;
                    renderer.sortingLayerName = "Default";
                    renderer.sortingOrder = 0;
                    if (item.Solid)
                    {
                        var obstacle = root.AddComponent<ModularObstacle>();
                        obstacle.kind = item.Cliff ? ModularObstacle.Kind.Cliff : item.Tree ? ModularObstacle.Kind.Tree : ModularObstacle.Kind.Boulder;
                        obstacle.body = renderer;
                        if (item.Cliff)
                        {
                            CreateCliffCollision(root, sprite, pixels, atlas.width);
                            CliffSortingEditor.Recenter(obstacle);
                        }
                        else
                        {
                            var collider = root.AddComponent<CapsuleCollider2D>();
                            collider.direction = CapsuleDirection2D.Horizontal;
                            float width = Mathf.Max(.15f, footprintWidth * .8f);
                            collider.size = new Vector2(width, Mathf.Clamp(width * .28f, .12f, .4f));
                            collider.offset = new Vector2(0, .04f);
                        }
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    Object.DestroyImmediate(root);
                    created++;
                }
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var visual = prefab.GetComponentInChildren<SpriteRenderer>();
                if (visual == null || visual.sprite != sprite || !EditorUtility.IsPersistent(sprite)
                    || visual.sprite.texture != atlas || visual.spriteSortPoint != SpriteSortPoint.Pivot
                    || visual.sharedMaterial == null || visual.sharedMaterial.shader == null)
                    throw new InvalidOperationException("Prefab invalide pour " + item.Name);
                if (item.Solid && prefab.GetComponent<Collider2D>() == null)
                    throw new InvalidOperationException("Collision au pied absente pour " + item.Name);
                report.AppendLine(item.Name + "=PASS");
            }
            AssetDatabase.SaveAssetIfDirty(resources);
            if (SceneManager.GetActiveScene() != active || active.isDirty != dirty)
                throw new InvalidOperationException("Etat de la scene active modifie.");
            report.AppendLine($"WholeSprites={decorations.Count}\nPrefabs={decorations.Count}\nSolidDecorations={decorations.Count(item => item.Solid)}\nWalkThroughDecorations={decorations.Count(item => !item.Solid)}\nPixelsPerUnit=70");
            report.AppendLine("Created=" + created + "\nActiveScene=" + active.name + "\nDirtyStatePreserved=" + dirty);
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, report.ToString());
        }
        finally
        {
            Object.DestroyImmediate(source);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    static void CreateCliffCollision(GameObject root, Sprite sprite, Color32[] pixels, int textureWidth)
    {
        const int samples = 16;
        var rect = sprite.rect;
        var points = new Vector2[samples * 2];
        float depth = Mathf.Clamp(rect.height / 70f * .2f, .3f, .9f);
        for (int index = 0; index < samples; index++)
        {
            int x = Mathf.RoundToInt(Mathf.Lerp(rect.width * .06f, rect.width * .94f, index / (samples - 1f)));
            int bottom = 0;
            while (bottom < rect.height - 1 && pixels[((int)rect.y + bottom) * textureWidth + (int)rect.x + x].a < 160) bottom++;
            var foot = (new Vector2(x, bottom + 4) - sprite.pivot) / sprite.pixelsPerUnit;
            points[index] = foot;
            points[points.Length - 1 - index] = foot + Vector2.up * depth;
        }
        root.AddComponent<PolygonCollider2D>().SetPath(0, points);
    }
}
