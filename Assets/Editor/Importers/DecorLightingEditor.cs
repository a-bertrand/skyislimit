using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>Updates lighting on existing decor without rebuilding scenes or collisions.</summary>
public static class DecorLightingEditor
{
    internal const string Folder = "Assets/_Game/Prefabs/DesertModular";
    internal const string Output = "output/decor-lighting/";
    const string ShadowName = "Ombres 2D - emprise au sol";
    const string LitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

    internal static string[] Paths() => AssetDatabase.FindAssets("t:Prefab", new[] { Folder })
        .Select(AssetDatabase.GUIDToAssetPath)
        .OrderBy(p => PrefabUtility.GetPrefabAssetType(AssetDatabase.LoadAssetAtPath<GameObject>(p)) == PrefabAssetType.Variant ? 1 : 0)
        .ThenBy(p => p, StringComparer.Ordinal).ToArray();

    [MenuItem("Tools/RPG/Eclairage/Inspecter les objets")]
    public static void Inspect()
    {
        var report = new StringBuilder();
        foreach (string path in Paths())
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            report.AppendLine(path + " | " + PrefabUtility.GetPrefabAssetType(root));
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                report.AppendLine("  " + r.name + " | " + r.GetType().Name + " | " + string.Join(",", r.sharedMaterials.Select(m => m == null ? "NULL" : m.shader.name + "@" + AssetDatabase.GetAssetPath(m))));
            foreach (var c in root.GetComponentsInChildren<Collider2D>(true))
                report.AppendLine("  Collision=" + c.name + "/" + c.GetType().Name + " trigger=" + c.isTrigger);
            report.AppendLine("  Casters=" + root.GetComponentsInChildren<ShadowCaster2D>(true).Length);
        }
        foreach (var light in UnityEngine.Object.FindObjectsByType<Light2D>())
            report.AppendLine("SCENE LIGHT " + light.name + " " + light.lightType + " intensity=" + light.intensity + " shadows=" + light.shadowsEnabled + " strength=" + light.shadowIntensity);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "inspection.txt", report.ToString());
    }

    internal static bool IsContact(SpriteRenderer renderer) => renderer.name.StartsWith("Ombre", StringComparison.OrdinalIgnoreCase);

    [MenuItem("Tools/RPG/Eclairage/Mettre a jour les objets")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Quitter Play avant de modifier les prefabs.");
        var active = SceneManager.GetActiveScene();
        bool dirty = active.isDirty;
        var lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
        if (lit == null) throw new InvalidOperationException("Sprite-Lit-Default introuvable.");
        var paths = Paths();
        // Preflight before saving any prefab. Custom shaders are explicitly supported.
        foreach (string path in paths)
        foreach (var renderer in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (IsContact(renderer)) continue;
            var material = renderer.sharedMaterial;
            if (!IsStandardUnlit(material) && !CaveSandLightingChecks.Supports2DLighting(material)
                && !(material != null && material.shader.name == "SkyIsLimit/2D/Grass Wind"))
                throw new InvalidOperationException("Materiau a examiner avant migration: " + path + "/" + renderer.name);
        }
        Directory.CreateDirectory(Output + "before");
        var report = new StringBuilder();
        int changed = 0, materials = 0, shapes = 0;
        foreach (string path in paths)
        {
            string backup = Output + "before/" + path.Substring(Folder.Length + 1);
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            if (!File.Exists(backup)) File.Copy(path, backup);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                string protectedBefore = ProtectedState(root);
                bool modified = false;
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (IsContact(renderer)) continue;
                    if (IsStandardUnlit(renderer.sharedMaterial))
                    {
                        renderer.sharedMaterial = lit;
                        modified = true;
                        materials++;
                    }
                    else if (renderer.sharedMaterial.shader.name == "SkyIsLimit/2D/Grass Wind" && renderer.sharedMaterial.IsKeywordEnabled("_GRASS_UNLIT"))
                    {
                        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/DesertEffects/Herbes-Vent-Eclairees.mat");
                        if (material == null || !CaveSandLightingChecks.Supports2DLighting(material))
                            throw new InvalidOperationException("Materiau de vent eclaire introuvable.");
                        renderer.sharedMaterial = material;
                        modified = true;
                        materials++;
                    }
                }
                if (root.GetComponentsInChildren<ShadowCaster2D>(true).Length == 0)
                {
                    var contours = Footprints(root);
                    if (contours.Count > 0)
                    {
                        var parent = new GameObject(ShadowName);
                        parent.transform.SetParent(root.transform, false);
                        for (int index = 0; index < contours.Count; index++)
                        {
                            var part = new GameObject("Forme " + (index + 1));
                            part.transform.SetParent(parent.transform, false);
                            Configure(part.AddComponent<ShadowCaster2D>(), contours[index]);
                            shapes++;
                        }
                        modified = true;
                    }
                }
                if (ProtectedState(root) != protectedBefore)
                    throw new InvalidOperationException("Les collisions, sprites, animations ou transforms ont change: " + path);
                if (modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changed++;
                }
                report.AppendLine((modified ? "UPDATED " : "OK ") + path + " | shadows=" + root.GetComponentsInChildren<ShadowCaster2D>(true).Length);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        if (SceneManager.GetActiveScene() != active || active.isDirty != dirty)
            throw new InvalidOperationException("Etat de la scene active modifie.");
        report.Insert(0, "PASS\nPrefabs=" + paths.Length + "\nChanged=" + changed + "\nMaterials=" + materials + "\nNewShadowShapes=" + shapes + "\nProtectedGeometry=unchanged\nScene=" + active.name + "\nDirty=" + dirty + "\n");
        File.WriteAllText(Output + "migration.txt", report.ToString());
    }

    static bool IsStandardUnlit(Material material) => material == null || material.shader.name == "Universal Render Pipeline/2D/Sprite-Unlit-Default" || material.shader.name == "Sprites/Default";

    static string ProtectedState(GameObject root)
    {
        var report = new StringBuilder();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == ShadowName || t.parent != null && t.parent.name == ShadowName) continue;
            report.AppendLine(t.GetEntityId() + " " + t.localPosition.ToString("R") + t.localRotation.ToString("R") + t.localScale.ToString("R"));
        }
        foreach (var c in root.GetComponentsInChildren<Collider2D>(true)) report.AppendLine(EditorJsonUtility.ToJson(c));
        foreach (var w in root.GetComponentsInChildren<TreeWind>(true)) report.AppendLine(EditorJsonUtility.ToJson(w));
        foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
            report.AppendLine(r.GetEntityId() + " " + (r.sprite == null ? "NULL" : r.sprite.GetEntityId().ToString()) + " " + r.color + " " + r.flipX + r.flipY + " " + r.sortingLayerID + "/" + r.sortingOrder);
        return report.ToString();
    }

    internal static List<Vector3[]> Footprints(GameObject root)
    {
        var contours = new List<Vector3[]>();
        foreach (var collider in root.GetComponentsInChildren<Collider2D>(true))
        {
            if (!collider.enabled || collider.isTrigger) continue;
            if (collider is PolygonCollider2D polygon)
            {
                for (int i = 0; i < polygon.pathCount; i++) Add(polygon.GetPath(i), collider);
            }
            else if (collider is BoxCollider2D box) Add(Rectangle(box.size), collider);
            else if (collider is CircleCollider2D circle) Add(Ellipse(Vector2.one * circle.radius * 2), collider);
            else if (collider is CapsuleCollider2D capsule) Add(Ellipse(capsule.size), collider);
        }
        // The traversable arch has no physics obstacle. Only its two feet block light.
        if (contours.Count == 0 && root.name.StartsWith("Arche-Rocheuse", StringComparison.Ordinal))
        {
            var renderer = root.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null && renderer.sprite != null)
            {
                var b = renderer.sprite.bounds;
                foreach (float x in new[] { b.min.x + b.size.x * .12f, b.max.x - b.size.x * .12f })
                    contours.Add(Rectangle(new Vector2(b.size.x * .19f, b.size.y * .16f))
                        .Select(p => root.transform.InverseTransformPoint(renderer.transform.TransformPoint(p + new Vector2(x, b.min.y + b.size.y * .09f)))).ToArray());
            }
        }
        return contours;

        void Add(Vector2[] points, Collider2D collider)
        {
            if (points.Length < 3) return;
            contours.Add(points.Select(p => root.transform.InverseTransformPoint(collider.transform.TransformPoint(p + collider.offset))).ToArray());
        }
    }

    static Vector2[] Rectangle(Vector2 size) => new[] { new Vector2(-size.x, -size.y) * .5f, new Vector2(-size.x, size.y) * .5f, new Vector2(size.x, size.y) * .5f, new Vector2(size.x, -size.y) * .5f };
    static Vector2[] Ellipse(Vector2 size) => Enumerable.Range(0, 16).Select(i => { float angle = -i * Mathf.PI * 2 / 16; return new Vector2(Mathf.Cos(angle) * size.x, Mathf.Sin(angle) * size.y) * .5f; }).ToArray();

    static void Configure(ShadowCaster2D caster, Vector3[] points)
    {
        caster.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
        var serialized = new SerializedObject(caster);
        serialized.FindProperty("m_ShadowCastingSource").intValue = 1; // URP Shape Editor, editable in Inspector.
        serialized.FindProperty("m_ShadowShape2DComponent").objectReferenceValue = null;
        serialized.FindProperty("m_ShadowShape2DProvider").managedReferenceValue = null;
        var path = serialized.FindProperty("m_ShapePath");
        path.arraySize = points.Length;
        int hash = 17;
        for (int i = 0; i < points.Length; i++)
        {
            path.GetArrayElementAtIndex(i).vector3Value = points[i];
            unchecked { hash = hash * 31 + points[i].GetHashCode(); }
        }
        serialized.FindProperty("m_ShapePathHash").intValue = hash;
        var layers = serialized.FindProperty("m_ApplyToSortingLayers");
        layers.arraySize = SortingLayer.layers.Length;
        for (int i = 0; i < layers.arraySize; i++) layers.GetArrayElementAtIndex(i).intValue = SortingLayer.layers[i].id;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(caster);
    }
}
