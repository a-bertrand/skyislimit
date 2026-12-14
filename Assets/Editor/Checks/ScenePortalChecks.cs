using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Marche dans les declencheurs reels et controle l'aller-retour complet.</summary>
[InitializeOnLoad]
public static class ScenePortalChecks
{
    const string Running = "ScenePortalChecks.Running";
    const string Report = "Logs/scene-portal-checks.txt";
    static readonly List<string> results = new List<string>();
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static Gamepad driver;
    static double deadline;
    static int lastFrame;
    static bool previousBackground;
    static string runtimeError;

    static ScenePortalChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                results.Clear();
                routines.Clear();
                runtimeError = null;
                lastFrame = -1;
                deadline = EditorApplication.timeSinceStartup + 90;
                previousBackground = Application.runInBackground;
                Application.runInBackground = true;
                EditorApplication.isPaused = false;
                driver = InputSystem.AddDevice<Gamepad>();
                routines.Push(Run());
                Application.logMessageReceived += Observe;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                results.Add("FAIL Verification interrompue.");
                Finish(false);
            }
        };
    }

    [MenuItem("Tools/RPG/Passages/Verifier l'aller-retour en Play")]
    public static void Start()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Quitter Play avant la verification.");
        for (int index = 0; index < SceneManager.sceneCount; index++)
            if (SceneManager.GetSceneAt(index).isDirty)
                throw new InvalidOperationException("Enregistrer les scenes avant la verification.");
        EditorSceneManager.OpenScene(ScenePortalEditor.DesertPath, OpenSceneMode.Single);
        File.WriteAllText(Report, "RUNNING\n");
        SessionState.SetBool(Running, true);
        EditorApplication.EnterPlaymode();
    }

    static void Observe(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            runtimeError = message + "\n" + stack;
    }

    static void Tick()
    {
        try
        {
            if (runtimeError != null) throw new Exception(runtimeError);
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Verification trop longue.");
            EditorApplication.QueuePlayerLoopUpdate();
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (routines.Count == 0) { Finish(true); return; }
            var current = routines.Peek();
            if (!current.MoveNext()) routines.Pop();
            else if (current.Current is IEnumerator nested) routines.Push(nested);
        }
        catch (Exception error)
        {
            results.Add("FAIL " + error);
            Finish(true);
        }
    }

    static void Finish(bool exitPlay)
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Observe;
        if (driver != null && driver.added) InputSystem.RemoveDevice(driver);
        driver = null;
        routines.Clear();
        Application.runInBackground = previousBackground;
        SessionState.SetBool(Running, false);
        File.WriteAllLines(Report, results);
        if (exitPlay) EditorApplication.ExitPlaymode();
    }

    static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        results.Add("PASS " + description);
        File.AppendAllText(Report, "PASS " + description + "\n");
    }

    static void Steer(Vector2 direction) => InputSystem.QueueStateEvent(driver, new GamepadState { leftStick = direction });

    static IEnumerator WalkThrough(string destination)
    {
        var scene = SceneManager.GetActiveScene();
        var portal = ScenePortalEditor.Components<ScenePortal>(scene).Single();
        var player = ScenePortalEditor.Components<PlayerMovement>(scene).Single();
        float end = Time.realtimeSinceStartup + 5;
        while (SceneManager.GetActiveScene().path != destination && Time.realtimeSinceStartup < end)
        {
            if (player != null) Steer(((Vector2)(portal.transform.position - player.transform.position)).normalized);
            yield return null;
        }
        Steer(Vector2.zero);
        if (player != null)
        {
            results.Add("Movement end player=" + player.transform.position + " portal=" + portal.transform.position + " velocity=" + player.GetComponent<Rigidbody2D>().linearVelocity);
            foreach (var collider in Physics2D.OverlapCircleAll(player.transform.position, .6f))
                results.Add("Nearby collider=" + collider.name + " type=" + collider.GetType().Name + " trigger=" + collider.isTrigger + " bounds=" + collider.bounds);
        }
        Check(SceneManager.GetActiveScene().path == destination, "Marche dans le portail vers " + Path.GetFileNameWithoutExtension(destination));
        yield return null;
        yield return null;
    }

    static void CheckZone(string expectedPath, string arrivalId, float expectedIntensity)
    {
        var scene = SceneManager.GetActiveScene();
        var players = Object.FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
        var lights = Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None)
            .Where(light => light.isActiveAndEnabled && light.lightType == Light2D.LightType.Global).ToArray();
        Check(scene.path == expectedPath && SceneManager.sceneCount == 1, "Une seule zone chargee dans " + scene.name);
        Check(players.Length == 1, "Un seul joueur dans " + scene.name);
        Check(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(camera => camera.enabled && camera.cameraType == CameraType.Game) == 1,
            "Une seule camera de jeu dans " + scene.name);
        Check(lights.Length == 1 && Mathf.Approximately(lights[0].intensity, expectedIntensity), "Eclairage global " + expectedIntensity + " dans " + scene.name);
        var player = players[0];
        var bodyRenderer = (SpriteRenderer)new SerializedObject(player.GetComponent<CharacterAnimator>()).FindProperty("body").objectReferenceValue;
        Check(Vector2.Distance(bodyRenderer.transform.position, player.transform.position) < 1, "Visuel aligne avec le collider du joueur dans " + scene.name);
        var arrival = ScenePortalEditor.Components<SceneSpawnPoint>(scene).Single(point => point.Id == arrivalId);
        Check(Vector2.Distance(player.transform.position, arrival.transform.position) < .3f, "Arrivee au point " + arrivalId);
        var cameraFollow = ScenePortalEditor.Components<CameraFollow>(scene).Single();
        Check(new SerializedObject(cameraFollow).FindProperty("target").objectReferenceValue == player.transform, "Camera liee au joueur de " + scene.name);
        var bodyCollider = player.GetComponent<Collider2D>();
        var overlaps = new List<Collider2D>();
        bodyCollider.Overlap(new ContactFilter2D { useTriggers = false }, overlaps);
        Check(overlaps.All(collider => collider.attachedRigidbody == bodyCollider.attachedRigidbody), "Point d'arrivee libre de collision dans " + scene.name);
    }

    static IEnumerator Wait(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }

    static IEnumerator Capture(string filename)
    {
        Directory.CreateDirectory("output/scene-portals");
        ScreenCapture.CaptureScreenshot("output/scene-portals/" + filename);
        yield return null;
        yield return null;
    }

    static IEnumerator Run()
    {
        yield return Wait(.2f);
        CheckZone(ScenePortalEditor.DesertPath, "DepuisGrotte", 1);
        yield return Capture("desert.png");
        yield return WalkThrough(ScenePortalEditor.CavePath);
        CheckZone(ScenePortalEditor.CavePath, "DepuisDesert", 0);
        yield return Wait(.75f);
        Check(SceneManager.GetActiveScene().path == ScenePortalEditor.CavePath, "Aucun retour automatique depuis l'arrivee dans la grotte");
        yield return Capture("grotte.png");
        yield return WalkThrough(ScenePortalEditor.DesertPath);
        CheckZone(ScenePortalEditor.DesertPath, "DepuisGrotte", 1);
        yield return Wait(.75f);
        Check(SceneManager.GetActiveScene().path == ScenePortalEditor.DesertPath, "Aucun retour automatique depuis l'arrivee dans le desert");
        yield return WalkThrough(ScenePortalEditor.CavePath);
        CheckZone(ScenePortalEditor.CavePath, "DepuisDesert", 0);
        yield return WalkThrough(ScenePortalEditor.DesertPath);
        CheckZone(ScenePortalEditor.DesertPath, "DepuisGrotte", 1);
        Check(!ScenePortal.IsLoading, "Deux allers-retours successifs termines");
    }
}
