using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class SunsetLightingEditor
{
    const string Output = "output/desert-sunset/";

    [MenuItem("Tools/RPG/Eclairage/Ambiance coucher de soleil du desert")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Quitter Play pour enregistrer l'ambiance.");
        var scene = SceneManager.GetSceneByPath(ScenePortalEditor.DesertPath);
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("Ouvrir la scene Desert avant de regler son ambiance.");
        var light = ScenePortalEditor.Components<Light2D>(scene)
            .Single(item => item.lightType == Light2D.LightType.Global);
        Directory.CreateDirectory(Output);
        string backup = Output + "Desert-avant-coucher-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
        if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Copie de sauvegarde impossible.");
        Capture(scene, Output + "avant.png");

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Ambiance coucher de soleil");
        Undo.RecordObject(light, "Ambiance coucher de soleil");
        light.color = new Color(1f, 208f / 255f, 166f / 255f, 1);
        light.intensity = .68f;
        foreach (var cycle in light.GetComponents<DayNightCycle>())
        {
            Undo.RecordObject(cycle, "Ambiance fixe du desert");
            cycle.enabled = false;
        }
        var sun = ScenePortalEditor.Components<SunShadows2D>(scene).FirstOrDefault();
        if (sun == null)
        {
            var sunObject = new GameObject("Soleil - fin de journee");
            SceneManager.MoveGameObjectToScene(sunObject, scene);
            Undo.RegisterCreatedObjectUndo(sunObject, "Soleil de fin de journee");
            sun = Undo.AddComponent<SunShadows2D>(sunObject);
        }
        const string materialPath = "Assets/_Game/Art/Lighting/SunShadow.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var shader = Shader.Find("SkyIsLimit/2D/Sun Shadow");
            if (shader == null) throw new InvalidOperationException("Shader des ombres solaires introuvable.");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        Undo.RecordObject(sun, "Ombres du soleil couchant");
        sun.shadowMaterial = material;
        sun.shadowDirection = new Vector2(1, -.65f);
        sun.length = 1.35f;
        sun.opacity = .32f;
        sun.enabled = true;
        SunShadowFootprintEditor.Configure(sun);
        sun.RefreshNow();
        Undo.FlushUndoRecordObjects();
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Enregistrement du desert impossible.");
        Capture(scene, Output + "coucher-de-soleil.png");
        File.WriteAllText(Output + "reglages.txt", "Scene=" + scene.path + "\nGlobal Light 2D\nColor=#FFD0A6\nIntensity=0.68\n" +
            "Ombres solaires paralleles au sol. Direction=(1,-0.65), longueur=1.35, opacite=0.32\nOmbres=" + sun.ShadowCount + "\nSauvegarde=" + backup + "\n");
        EditorGUIUtility.PingObject(sun);
        SceneView.RepaintAll();
    }

    internal static void Capture(Scene scene, string filename)
    {
        var cameraObject = new GameObject("Apercu temporaire de l'ambiance") { hideFlags = HideFlags.HideAndDontSave };
        SceneManager.MoveGameObjectToScene(cameraObject, scene);
        var camera = cameraObject.AddComponent<Camera>();
        var source = ScenePortalEditor.Components<Camera>(scene).FirstOrDefault(c => c != camera && c.enabled);
        if (source != null) camera.CopyFrom(source);
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = 9;
        camera.aspect = 16f / 9;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.12f, .08f, .13f);
        camera.rect = new Rect(0, 0, 1, 1);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        var player = ScenePortalEditor.Components<PlayerMovement>(scene).FirstOrDefault();
        Vector3 center = player != null ? player.transform.position : source != null ? source.transform.position : Vector3.zero;
        camera.transform.position = new Vector3(center.x, center.y + 2, -10);
        camera.transform.rotation = Quaternion.identity;
        camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
        var target = new RenderTexture(1280, 720, 24);
        var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            foreach (var sun in ScenePortalEditor.Components<SunShadows2D>(scene)) sun.RefreshNow();
            foreach (var caster in ScenePortalEditor.Components<ShadowCaster2D>(scene))
                if (caster.isActiveAndEnabled) caster.Update();
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            texture.Apply();
            File.WriteAllBytes(filename, texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(cameraObject);
        }
    }
}
