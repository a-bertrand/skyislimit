using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class CaveSand70Editor
{
    public const string AtlasPath = "Assets/_Game/Art/DesertModular/Grotte70/grotte-sable-70.png";
    public const string PrefabFolder = "Assets/_Game/Prefabs/DesertModular/Grotte70";
    const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

    static Material LitMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
        if (material == null || material.shader.name != "Universal Render Pipeline/2D/Sprite-Lit-Default")
            throw new InvalidOperationException("Le materiau Sprite-Lit-Default URP est introuvable.");
        return material;
    }

    [MenuItem("Tools/RPG/Grotte sable 70/Verifier la planche")]
    public static void Validate()
    {
        DesertAtlas70Importer.ValidateAtlas(AtlasPath, 24, 28, "output/grotte-sable-70/_work/unity-validation.txt");
    }

    [MenuItem("Tools/RPG/Grotte sable 70/Creer les prefabs")]
    public static void Prepare()
    {
        AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
        Validate();
        string[] names = { "Fleches-de-Gres", "Pilier-Stratifie", "Rochers-Groupes", "Dalle-Inclinee",
            "Eboulis", "Colonne-Brisee", "Dune-Basse", "Arche-Rocheuse" };
        var decorations = new List<DesertBiomePrefabs.Decoration>();
        for (int index = 0; index < names.Length; index++)
            decorations.Add(new DesertBiomePrefabs.Decoration {
                Name = names[index], Cells = new RectInt(index * 3, 15, 3, 4), Solid = index < 4 || index == 5
            });
        DesertBiomePrefabs.PrepareDecorations(AtlasPath, PrefabFolder,
            "Assets/_Game/Art/DesertModular/Grotte70/Decors.asset",
            "output/grotte-sable-70/_work/prefabs-validation.txt", decorations, LitMaterial());
        FixLighting();
    }

    [MenuItem("Tools/RPG/Grotte sable 70/Corriger les materiaux des prefabs")]
    public static void FixLighting()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Quitter Play pour corriger les prefabs.");
        var material = LitMaterial();
        var report = new StringBuilder();
        int changed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool dirty = false;
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    var previous = renderer.sharedMaterial;
                    if (previous != null && previous.shader.name == "Universal Render Pipeline/2D/Sprite-Unlit-Default")
                    {
                        renderer.sharedMaterial = material;
                        dirty = true;
                        changed++;
                    }
                    report.AppendLine(root.name + "/" + renderer.name + "=" + renderer.sharedMaterial?.shader.name);
                }
                if (dirty) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        string reportPath = "output/grotte-sable-70/_work/lighting-validation.txt";
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
        File.WriteAllText(reportPath, "ChangedRenderers=" + changed + "\n" + report);
    }
}
