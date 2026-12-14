using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class SunShadowContactChecks
{
    [MenuItem("Tools/RPG/Eclairage/Verifier contacts et superpositions")]
    public static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Quitter Play avant la verification.");
        var active = SceneManager.GetActiveScene();
        bool dirty = active.isDirty;
        var scene = EditorSceneManager.NewPreviewScene();
        var report = new StringBuilder();
        var white = new Texture2D(2, 4, TextureFormat.RGBA32, false);
        white.SetPixels(Enumerable.Repeat(Color.white, 8).ToArray());
        white.Apply();
        var sprite = Sprite.Create(white, new Rect(0, 0, 2, 4), new Vector2(.5f, 0), 2);
        try
        {
            GameObject Create(string name)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
                return go;
            }
            SpriteRenderer Player(string name)
            {
                var go = Create(name);
                go.SetActive(false);
                go.transform.position = new Vector3(10000, 10000, 0);
                go.AddComponent<PlayerMovement>().enabled = false;
                go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                go.SetActive(true);
                return renderer;
            }
            var player = Player("Personnage test");
            var sun = Create("Soleil test").AddComponent<SunShadows2D>();
            sun.shadowMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Lighting/SunShadow.mat");
            sun.maskMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Lighting/SunShadowMask.mat");
            sun.cliffFootprints = AssetDatabase.LoadAssetAtPath<SunShadowFootprints>("Assets/_Game/Art/Lighting/SunShadowFootprints.asset");
            Physics2D.SyncTransforms();
            sun.RefreshNow();
            var single = Read(sun.ShadowMask);
            int visible = single.Count(p => p.r > 2);
            Require(visible > 100, "Ombre de reference visible");
            var duplicate = Player("Superposition test");
            sun.RefreshNow();
            var doubled = Read(sun.ShadowMask);
            Require(single.Length == doubled.Length && single.SequenceEqual(doubled), "Deux ombres superposees ne sont pas plus sombres qu'une seule");
            duplicate.gameObject.SetActive(false);

            var obstacle = Create("Obstacle de test").AddComponent<BoxCollider2D>();
            obstacle.transform.position = player.transform.position + (Vector3)sun.shadowDirection.normalized * .8f;
            obstacle.size = Vector2.one * .35f;
            Physics2D.SyncTransforms();
            sun.RefreshNow();
            var blocked = Read(sun.ShadowMask);
            int blockedPixels = blocked.Count(p => p.r > 2);
            Require(blockedPixels > 10 && blockedPixels < visible * .6f, "Ombre du personnage arretee a l'obstacle: " + blockedPixels + "/" + visible + " pixels");
            obstacle.enabled = false;
            Physics2D.SyncTransforms();
            sun.RefreshNow();
            Require(single.SequenceEqual(Read(sun.ShadowMask)), "Ombre restauree lorsque l'obstacle est retire");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/DesertModular/Exterieur70/Falaise-Large.prefab");
            var cliff = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            cliff.transform.position = new Vector3(10005, 10003, 0);
            cliff.transform.localScale = new Vector3(1.4f, .8f, 1);
            cliff.transform.rotation = Quaternion.Euler(0, 0, 17);
            var body = cliff.GetComponent<ModularObstacle>().body;
            var profile = sun.cliffFootprints.Find(body.sprite);
            Require(profile != null, "Profil de contact de la falaise present");
            foreach (bool flip in new[] { false, true })
            {
                body.flipX = flip;
                sun.RefreshNow();
                var mesh = sun.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "Ombre solaire - " + body.name).sharedMesh;
                var vertices = mesh.vertices;
                float maxError = 0;
                int tested = 0;
                var b = body.sprite.bounds;
                for (int column = 0; column < profile.bottom.Length; column++)
                {
                    int row = profile.bottom[column];
                    if (row < 0) continue;
                    int index = (column + 1) * 4;
                    Vector3 contact = sun.transform.TransformPoint(Vector3.Lerp(vertices[index], vertices[index + 3], .5f / (profile.height - row)));
                    float x = flip ? b.max.x - (column + .5f) * b.size.x / profile.bottom.Length : b.min.x + (column + .5f) * b.size.x / profile.bottom.Length;
                    var expected = body.transform.TransformPoint(new Vector3(x, b.min.y + (row + .5f) * b.size.y / profile.height, 0));
                    maxError = Mathf.Max(maxError, Vector3.Distance(expected, contact));
                    tested++;
                }
                Require(tested > 100 && maxError < .003f, "Contact falaise flip=" + flip + " colonnes=" + tested + " ecartMax=" + maxError);
            }
            Require(SceneManager.GetActiveScene() == active && active.isDirty == dirty, "Scene de travail conservee");

            void Require(bool condition, string message)
            {
                report.AppendLine((condition ? "PASS " : "FAIL ") + message);
                if (!condition) throw new Exception(message);
            }
        }
        catch (Exception e) { report.AppendLine("FAIL " + e); throw; }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(white);
            Directory.CreateDirectory("output/desert-sunset");
            File.WriteAllText("output/desert-sunset/verification-contact-union.txt", report.ToString());
        }
    }

    static Color32[] Read(RenderTexture source)
    {
        var previous = RenderTexture.active;
        var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, true);
        try
        {
            RenderTexture.active = source;
            texture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            texture.Apply();
            return texture.GetPixels32();
        }
        finally { RenderTexture.active = previous; Object.DestroyImmediate(texture); }
    }
}
