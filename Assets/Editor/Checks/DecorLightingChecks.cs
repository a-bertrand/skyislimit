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

public static class DecorLightingChecks
{
    [MenuItem("Tools/RPG/Eclairage/Verifier les lumieres et les ombres")]
    public static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Quitter Play pour verifier les objets.");
        var active = SceneManager.GetActiveScene();
        bool dirty = active.isDirty;
        string[] paths = DecorLightingEditor.Paths();
        CaveSandLightingChecks.ValidatePrefabs(DecorLightingEditor.Folder, DecorLightingEditor.Output,
            paths.Length, 8, new Vector2(11, 7));
        var report = new StringBuilder();
        int casterCount = 0;
        foreach (string path in paths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            int shapes = DecorLightingEditor.Footprints(prefab).Count;
            var casters = prefab.GetComponentsInChildren<ShadowCaster2D>(true);
            if (shapes > 0 && casters.Length == 0) throw new Exception("Ombre absente: " + path);
            foreach (var caster in casters)
                if (!caster.castsShadows || caster.shapePath == null || caster.shapePath.Length < 3)
                    throw new Exception("Contour invalide: " + path);
            casterCount += casters.Length;
        }
        report.AppendLine("PASS Prefabs=" + paths.Length + " ShadowShapes=" + casterCount);
        var scene = EditorSceneManager.NewPreviewScene();
        var target = new RenderTexture(900, 600, 24);
        var whiteTexture = new Texture2D(2, 2);
        whiteTexture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        whiteTexture.Apply();
        var floorSprite = Sprite.Create(whiteTexture, new Rect(0, 0, 2, 2), Vector2.one * .5f, 2);
        try
        {
            GameObject Create(string name, params Type[] types)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
                foreach (var type in types) go.AddComponent(type);
                return go;
            }
            var camera = Create("Camera de verification", typeof(Camera)).GetComponent<Camera>();
            camera.enabled = false;
            camera.scene = scene;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
            camera.orthographic = true;
            camera.orthographicSize = 4;
            camera.aspect = 1.5f;
            camera.transform.position = new Vector3(0, 1.4f, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var floor = Create("Sol de verification", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            floor.sprite = floorSprite;
            floor.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
            floor.color = new Color(.55f, .5f, .43f, 1);
            floor.sortingOrder = -1000;
            floor.transform.localScale = Vector3.one * 30;
            var global = Create("Ambiance de verification", typeof(Light2D)).GetComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.intensity = .08f;
            var lamp = Create("Lampe de verification", typeof(Light2D)).GetComponent<Light2D>();
            lamp.lightType = Light2D.LightType.Point;
            lamp.pointLightInnerAngle = 360;
            lamp.pointLightOuterAngle = 360;
            lamp.pointLightInnerRadius = 2;
            lamp.pointLightOuterRadius = 11;
            lamp.intensity = 1;
            lamp.shadowIntensity = 1;
            lamp.shadowsEnabled = true;

            foreach (string name in new[] { "Falaise-Large", "Falaise-01-Front-A", "Arbre-Xeno", "Caisse", "Arche-Rocheuse" })
            {
                string path = paths.Single(p => Path.GetFileNameWithoutExtension(p) == name);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
                try
                {
                    var body = instance.GetComponentsInChildren<SpriteRenderer>().First(r => !DecorLightingEditor.IsContact(r));
                    float scale = Mathf.Min(1, 5 / body.bounds.size.x, 4 / body.bounds.size.y);
                    instance.transform.localScale *= scale;
                    instance.transform.position += new Vector3(-body.bounds.center.x, -body.bounds.min.y, 0);
                    foreach (var wind in instance.GetComponentsInChildren<TreeWind>()) wind.Apply(0);
                    var casters = instance.GetComponentsInChildren<ShadowCaster2D>();
                    foreach (var caster in casters) caster.Update();
                    lamp.transform.position = new Vector3(-3.5f, -1.5f, 0);
                    lamp.shadowsEnabled = false;
                    var none = Render(camera, target);
                    lamp.shadowsEnabled = true;
                    var left = Render(camera, target, name + "-lumiere-gauche.png");
                    int leftPixels = Darkened(none, left, camera, body.bounds, target.width);
                    lamp.transform.position = new Vector3(3.5f, -1.5f, 0);
                    lamp.shadowsEnabled = false;
                    var noneRight = Render(camera, target);
                    lamp.shadowsEnabled = true;
                    var right = Render(camera, target, name + "-lumiere-droite.png");
                    int rightPixels = Darkened(noneRight, right, camera, body.bounds, target.width);
                    if (leftPixels < 40 || rightPixels < 40)
                        throw new Exception(name + " ombre absente dans le rendu: left=" + leftPixels + " right=" + rightPixels);
                    report.AppendLine("PASS " + name + " shadow pixels outside sprite: left=" + leftPixels + " right=" + rightPixels);

                    var tree = instance.GetComponentInChildren<TreeWind>();
                    if (name == "Arbre-Xeno" && tree != null)
                    {
                        lamp.enabled = false;
                        global.intensity = 1;
                        tree.Apply(.2f);
                        var first = Render(camera, target);
                        tree.Apply(1.7f);
                        var second = Render(camera, target);
                        int moved = first.Where((pixel, i) => !pixel.Equals(second[i])).Count();
                        if (moved < 20) throw new Exception("Animation de l'arbre perdue.");
                        report.AppendLine("PASS Tree wind visible: " + moved + " pixels");
                        global.intensity = .08f;
                        lamp.enabled = true;
                    }
                }
                finally { Object.DestroyImmediate(instance); }
            }
            var shader = Shader.Find("SkyIsLimit/2D/Tree Wind");
            if (ShaderUtil.ShaderHasError(shader)) throw new Exception("Erreur du shader des arbres.");
            if (SceneManager.GetActiveScene() != active || active.isDirty != dirty) throw new Exception("Scene utilisateur modifiee.");
            report.AppendLine("PASS Scene state preserved: " + active.name + " dirty=" + dirty);
        }
        catch (Exception e) { report.AppendLine("FAIL " + e); throw; }
        finally
        {
            target.Release();
            Object.DestroyImmediate(target);
            EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(floorSprite);
            Object.DestroyImmediate(whiteTexture);
            File.WriteAllText(DecorLightingEditor.Output + "verification.txt", report.ToString());
        }
    }

    static int Darkened(Color32[] plain, Color32[] shadow, Camera camera, Bounds bounds, int width)
    {
        var min = camera.WorldToViewportPoint(bounds.min);
        var max = camera.WorldToViewportPoint(bounds.max);
        int height = plain.Length / width;
        int count = 0;
        for (int i = 0; i < plain.Length; i++)
        {
            float x = (i % width) / (float)width, y = (i / width) / (float)height;
            if (x >= min.x && x <= max.x && y >= min.y && y <= max.y) continue;
            int a = plain[i].r + plain[i].g + plain[i].b;
            int b = shadow[i].r + shadow[i].g + shadow[i].b;
            if (a - b > 30) count++;
        }
        return count;
    }

    static Color32[] Render(Camera camera, RenderTexture target, string filename = null)
    {
        var previous = RenderTexture.active;
        var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            // Synchronous preview renders do not run the editor's next LateUpdate.
            foreach (var light in camera.scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Light2D>()))
                light.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            if (filename != null) File.WriteAllBytes(DecorLightingEditor.Output + filename, texture.EncodeToPNG());
            return texture.GetPixels32();
        }
        finally { RenderTexture.active = previous; Object.DestroyImmediate(texture); }
    }
}
