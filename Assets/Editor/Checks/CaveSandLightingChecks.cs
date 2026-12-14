using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CaveSandLightingChecks
{
    const string Output = "output/grotte-sable-70/_work/";

    [MenuItem("Tools/RPG/Grotte sable 70/Verifier la reaction a la lumiere")]
    public static void Validate() => ValidatePrefabs(CaveSand70Editor.PrefabFolder, Output, 8, 4, new Vector2(3, 3.3f));

    internal static bool Supports2DLighting(Material material) =>
        material != null && (material.shader.name == "Universal Render Pipeline/2D/Sprite-Lit-Default"
            || material.shader.name == "SkyIsLimit/2D/Tree Wind"
            || material.shader.name == "SkyIsLimit/2D/Water Wind"
            || (material.shader.name == "SkyIsLimit/2D/Grass Wind" && !material.IsKeywordEnabled("_GRASS_UNLIT")));

    internal static void ValidatePrefabs(string folder, string output, int expected, int columns, Vector2 spacing)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Quitter Play pour verifier les prefabs.");
        var active = SceneManager.GetActiveScene();
        bool wasDirty = active.isDirty;
        var scene = EditorSceneManager.NewPreviewScene();
        int rows = Mathf.CeilToInt(expected / (float)columns);
        var target = new RenderTexture(expected == 8 ? 840 : 1760, expected == 8 ? 560 : 800, 24);
        var report = new StringBuilder();
        try
        {
            var cameraObject = new GameObject("Verification eclairage", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.GetComponent<Camera>();
            camera.enabled = false;
            camera.scene = scene;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
            camera.orthographic = true;
            camera.orthographicSize = expected == 8 ? 4 : Mathf.Max(rows * spacing.y * .5f, columns * spacing.x * target.height / target.width * .5f);
            camera.aspect = target.width / (float)target.height;
            camera.transform.position = new Vector3((columns - 1) * spacing.x * .5f, (rows - 1) * spacing.y * .5f + 1.15f, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var lightObject = new GameObject("Lumiere de verification");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            var light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = Color.white;
            string[] paths = AssetDatabase.FindAssets("t:Prefab", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path).ToArray();
            if (paths.Length != expected) throw new InvalidOperationException(expected + " prefabs attendus.");
            for (int index = 0; index < paths.Length; index++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[index]);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.position = new Vector3(index % columns * spacing.x, (rows - 1 - index / columns) * spacing.y + .2f, 0);
                if (expected > 8)
                {
                    var bounds = instance.GetComponentInChildren<Renderer>().bounds;
                    instance.transform.position += Vector3.right * (index % columns * spacing.x - bounds.center.x);
                }
                foreach (var renderer in instance.GetComponentsInChildren<SpriteRenderer>())
                    if (!DecorLightingEditor.IsContact(renderer) && !Supports2DLighting(renderer.sharedMaterial))
                        throw new InvalidOperationException("Materiau non eclaire sur " + prefab.name);
            }
            light.intensity = 0;
            Color32[] dark = Render(camera, target, output + "prefabs-lumiere-eteinte.png");
            light.intensity = 1;
            Color32[] lit = Render(camera, target, output + "prefabs-lumiere-allumee.png");
            int visible = 0;
            long darkBrightness = 0, litBrightness = 0;
            for (int index = 0; index < lit.Length; index++)
            {
                int brightness = lit[index].r + lit[index].g + lit[index].b;
                if (brightness < 30) continue;
                visible++;
                litBrightness += brightness;
                darkBrightness += dark[index].r + dark[index].g + dark[index].b;
            }
            double ratio = darkBrightness / (double)Math.Max(1, litBrightness);
            report.AppendLine("Prefabs=" + expected + "\nVisiblePixels=" + visible + "\nDarkToLitRatio=" + ratio);
            if (visible < 1000 || ratio > .05)
                throw new InvalidOperationException("Les prefabs doivent devenir sombres lorsque la lumiere vaut zero.");
            if (SceneManager.GetActiveScene() != active || active.isDirty != wasDirty)
                throw new InvalidOperationException("Etat de la scene active modifie.");
            report.Insert(0, "PASS\n");
        }
        catch (Exception error)
        {
            report.AppendLine("FAIL " + error);
            throw;
        }
        finally
        {
            target.Release();
            Object.DestroyImmediate(target);
            EditorSceneManager.ClosePreviewScene(scene);
            Directory.CreateDirectory(output);
            File.WriteAllText(output + "lighting-render-validation.txt", report.ToString());
        }
    }

    static Color32[] Render(Camera camera, RenderTexture target, string filename)
    {
        var previous = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(filename));
            File.WriteAllBytes(filename, image.EncodeToPNG());
            return image.GetPixels32();
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
        }
    }
}
