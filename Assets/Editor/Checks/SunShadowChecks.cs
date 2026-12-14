using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Checks that the authored sunset is visible as soon as Play starts.</summary>
[InitializeOnLoad]
public static class SunShadowChecks
{
    const string Running = "SunShadowChecks.Running";
    const string Output = "output/desert-sunset/";
    static double deadline;
    static int firstFrame;
    static bool previousBackground;

    static SunShadowChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Running, false))
            {
                previousBackground = Application.runInBackground;
                Application.runInBackground = true;
                firstFrame = Time.frameCount;
                deadline = EditorApplication.timeSinceStartup + 30;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.ExitingPlayMode && SessionState.GetBool(Running, false))
                Finish("FAIL Verification interrompue.");
        };
    }

    [MenuItem("Tools/RPG/Eclairage/Verifier les ombres au lancement")]
    public static void Start()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Quitter Play avant ce controle.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePortalEditor.DesertPath || scene.isDirty)
            throw new InvalidOperationException("Ouvrir et enregistrer Desert avant ce controle.");
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "verification-play.txt", "RUNNING\n");
        SessionState.SetBool(Running, true);
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        if (Time.frameCount <= firstFrame)
        {
            if (EditorApplication.timeSinceStartup > deadline) Finish("FAIL Aucun frame de jeu.");
            return;
        }
        try
        {
            var scene = SceneManager.GetActiveScene();
            var sun = ScenePortalEditor.Components<SunShadows2D>(scene).Single();
            int count = sun.ShadowCount;
            if (count < 5) throw new Exception("Ombres absentes au lancement: " + count);
            // Do not call RefreshNow before the assertion: OnEnable/LateUpdate must initialize them.
            SunsetLightingEditor.Capture(scene, Output + "jeu-avec-ombres.png");
            sun.enabled = false;
            SunsetLightingEditor.Capture(scene, Output + "jeu-sans-ombres.png");
            sun.enabled = true;
            var a = new Texture2D(2, 2);
            var b = new Texture2D(2, 2);
            int darker = 0, lighter = 0;
            try
            {
                a.LoadImage(File.ReadAllBytes(Output + "jeu-avec-ombres.png"));
                b.LoadImage(File.ReadAllBytes(Output + "jeu-sans-ombres.png"));
                var ca = a.GetPixels32();
                var cb = b.GetPixels32();
                for (int i = 0; i < ca.Length; i++)
                {
                    int difference = cb[i].r + cb[i].g + cb[i].b - ca[i].r - ca[i].g - ca[i].b;
                    if (difference > 12) darker++;
                    if (difference < -12) lighter++;
                }
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
            if (darker < 1000 || lighter > 50) throw new Exception("Ombres non visibles: darker=" + darker + " lighter=" + lighter);
            Finish("PASS\nShadowCount=" + count + "\nVisibleAtStartup=True\nShadowPixels=" + darker +
                "\nUnexpectedBrightening=" + lighter + "\nSunDirection=" + sun.shadowDirection + "\n");
        }
        catch (Exception e) { Finish("FAIL " + e); }
    }

    static void Finish(string report)
    {
        EditorApplication.update -= Tick;
        SessionState.SetBool(Running, false);
        Application.runInBackground = previousBackground;
        File.WriteAllText(Output + "verification-play.txt", report);
        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
    }
}
