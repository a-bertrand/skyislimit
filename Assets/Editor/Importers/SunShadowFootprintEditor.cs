using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class SunShadowFootprintEditor
{
    const string LibraryPath = "Assets/_Game/Art/Lighting/SunShadowFootprints.asset";

    internal static void Configure(SunShadows2D sun)
    {
        const string maskPath = "Assets/_Game/Art/Lighting/SunShadowMask.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(maskPath);
        if (material == null)
        {
            var shader = Shader.Find("SkyIsLimit/2D/Sun Shadow Mask");
            if (shader == null) throw new Exception("Shader du masque solaire absent.");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, maskPath);
        }
        var sprites = new HashSet<Sprite>();
        foreach (string path in DecorLightingEditor.Paths())
        foreach (var obstacle in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<ModularObstacle>(true))
            if (obstacle.kind == ModularObstacle.Kind.Cliff && obstacle.body != null && obstacle.body.sprite != null) sprites.Add(obstacle.body.sprite);
        foreach (var obstacle in ScenePortalEditor.Components<ModularObstacle>(sun.gameObject.scene))
            if (obstacle.kind == ModularObstacle.Kind.Cliff && obstacle.body != null && obstacle.body.sprite != null) sprites.Add(obstacle.body.sprite);

        var profiles = new List<SunShadowFootprints.Profile>();
        foreach (var group in sprites.GroupBy(sprite => sprite.texture))
        {
            var original = group.Key;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(original.width, original.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var readable = new Texture2D(original.width, original.height, TextureFormat.RGBA32, false, true);
            try
            {
                Graphics.Blit(original, target);
                RenderTexture.active = target;
                readable.ReadPixels(new Rect(0, 0, original.width, original.height), 0, 0);
                readable.Apply();
                var pixels = readable.GetPixels32();
                foreach (var sprite in group)
                {
                    var rect = sprite.textureRect;
                    int width = Mathf.RoundToInt(rect.width), height = Mathf.RoundToInt(rect.height);
                    int x0 = Mathf.RoundToInt(rect.x), y0 = Mathf.RoundToInt(rect.y);
                    var bottom = Enumerable.Repeat(-1, width).ToArray();
                    var top = Enumerable.Repeat(-1, width).ToArray();
                    for (int x = 0; x < width; x++)
                    for (int y = 0; y < height; y++)
                    {
                        if (pixels[(y0 + y) * original.width + x0 + x].a < 32) continue;
                        if (bottom[x] < 0) bottom[x] = y;
                        top[x] = y;
                    }
                    profiles.Add(new SunShadowFootprints.Profile { sprite = sprite, height = height, bottom = bottom, top = top });
                }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(readable);
            }
        }
        var library = AssetDatabase.LoadAssetAtPath<SunShadowFootprints>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<SunShadowFootprints>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        library.Replace(profiles.OrderBy(p => p.sprite.name, StringComparer.Ordinal).ToArray());
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssetIfDirty(library);
        Undo.RecordObject(sun, "Contact des ombres solaires");
        sun.cliffFootprints = library;
        sun.maskMaterial = material;
        sun.RefreshNow();
    }

    [MenuItem("Tools/RPG/Eclairage/Recaler et fusionner les ombres solaires")]
    public static void Fix()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Quitter Play pour enregistrer le recalage.");
        var scene = SceneManager.GetSceneByPath(ScenePortalEditor.DesertPath);
        if (!scene.IsValid() || !scene.isLoaded) throw new Exception("Ouvrir Desert.");
        var sun = ScenePortalEditor.Components<SunShadows2D>(scene).Single();
        Directory.CreateDirectory("output/desert-sunset");
        string backup = "output/desert-sunset/Desert-avant-recalage-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
        if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Copie de sauvegarde impossible.");
        Configure(sun);
        Undo.FlushUndoRecordObjects();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Enregistrement impossible.");
        SunsetLightingEditor.Capture(scene, "output/desert-sunset/ombres-recalees.png");
        File.WriteAllText("output/desert-sunset/recalage.txt", "Profiles=" + sun.cliffFootprints.profiles.Length +
            "\nShadows=" + sun.ShadowCount + "\nUnion=Max\nSampling=1 column per sprite pixel\n");
        SceneView.RepaintAll();
    }
}
