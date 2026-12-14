using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class ScenePortalEditor
{
    public const string DesertPath = "Assets/_Game/Scenes/Desert.unity";
    public const string CavePath = "Assets/_Game/Scenes/Desert - Grotte.unity";

    internal static T[] Components<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    [MenuItem("Tools/RPG/Passages/Installer desert et grotte")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Quitter Play avant d'installer les passages.");
        var desert = Open(DesertPath);
        var cave = Open(CavePath);
        var desertPlayer = Components<PlayerMovement>(desert).Single();
        var cavePlayer = Components<PlayerMovement>(cave).Single();
        var entrance = Components<Transform>(desert).Single(item => item.name == "Grotte" && item.GetComponent<Collider2D>() != null);
        var arch = Components<Transform>(cave).Single(item => item.name == "Arche-Rocheuse");
        var desertLight = Components<Light2D>(desert).Single(light => light.lightType == Light2D.LightType.Global);
        var caveLight = Components<Light2D>(cave).Single(light => light.lightType == Light2D.LightType.Global);
        Backup(DesertPath);
        Backup(CavePath);
        bool firstInstallation = Components<ScenePortal>(desert).Length == 0 && Components<ScenePortal>(cave).Length == 0;

        CreatePassage(desert, "TP vers Grotte", entrance.position + Vector3.down * .15f,
            new Vector2(1.15f, .7f), CavePath, "DepuisDesert", "DepuisGrotte", entrance.position + Vector3.down * 1.4f);
        CreatePassage(cave, "TP vers Desert", arch.position + Vector3.up * .35f,
            new Vector2(2.2f, .8f), DesertPath, "DepuisGrotte", "DepuisDesert", arch.position + Vector3.down * 1.8f);

        if (firstInstallation || !Components<UnityEngine.Tilemaps.TilemapRenderer>(desert)
            .Any(renderer => renderer.bounds.Contains(desertPlayer.transform.position)))
        {
            Undo.RecordObject(desertPlayer.transform, "Depart devant la grotte");
            desertPlayer.transform.position = entrance.position + Vector3.down * 1.4f;
        }
        if (firstInstallation)
        {
            Undo.RecordObject(cavePlayer.transform, "Depart dans la grotte");
            cavePlayer.transform.position = arch.position + Vector3.down * 1.8f;
        }

        // The two authored zones each keep their own player and camera.
        SetCameraTarget(desert, desertPlayer);
        SetCameraTarget(cave, cavePlayer);
        Undo.RecordObject(desertLight, "Eclairage du desert");
        desertLight.intensity = 1;
        Undo.RecordObject(caveLight, "Eclairage de la grotte");
        caveLight.intensity = 0;
        foreach (var cycle in caveLight.GetComponents<DayNightCycle>())
        {
            Undo.RecordObject(cycle, "Eclairage fixe de la grotte");
            cycle.enabled = false;
        }
        desertLight.gameObject.SetActive(true);
        desertLight.enabled = true;
        caveLight.gameObject.SetActive(true);
        caveLight.enabled = true;

        var buildScenes = new[] { new EditorBuildSettingsScene(DesertPath, true), new EditorBuildSettingsScene(CavePath, true) }
            .Concat(EditorBuildSettings.scenes.Where(scene => scene.path != DesertPath && scene.path != CavePath)).ToArray();
        EditorBuildSettings.scenes = buildScenes;
        Undo.FlushUndoRecordObjects();
        EditorSceneManager.MarkSceneDirty(desert);
        EditorSceneManager.MarkSceneDirty(cave);
        if (!EditorSceneManager.SaveScene(desert) || !EditorSceneManager.SaveScene(cave))
            throw new IOException("Enregistrement des scenes impossible.");
        SceneManager.SetActiveScene(desert);
        EditorSceneManager.CloseScene(cave, false);
        Selection.activeGameObject = Components<ScenePortal>(desert).Single(portal => portal.name == "TP vers Grotte").gameObject;
        SceneView.lastActiveSceneView?.FrameSelected();
        Inspect();
    }

    static Scene Open(string path)
    {
        var scene = SceneManager.GetSceneByPath(path);
        return scene.IsValid() && scene.isLoaded ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
    }

    [MenuItem("Tools/RPG/Passages/Ouvrir le desert seul")]
    public static void OpenDesert() => DesertEditor.OpenScene(DesertPath);

    [MenuItem("Tools/RPG/Passages/Ouvrir la grotte seule")]
    public static void OpenCave() => DesertEditor.OpenScene(CavePath);

    static void Backup(string path)
    {
        const string folder = "output/scene-portals/_work/";
        Directory.CreateDirectory(folder);
        string backup = folder + Path.GetFileNameWithoutExtension(path) + "-before.unity";
        if (!File.Exists(backup)) File.Copy(path, backup);
    }

    static void SetCameraTarget(Scene scene, PlayerMovement player)
    {
        var follow = Components<CameraFollow>(scene).Single();
        var settings = new SerializedObject(follow);
        settings.FindProperty("target").objectReferenceValue = player.transform;
        settings.ApplyModifiedProperties();
    }

    static void CreatePassage(Scene scene, string name, Vector3 position, Vector2 size,
        string destination, string targetId, string localId, Vector3 arrivalPosition)
    {
        var root = scene.GetRootGameObjects().FirstOrDefault(item => item.name == "Passages");
        if (root == null)
        {
            root = new GameObject("Passages");
            SceneManager.MoveGameObjectToScene(root, scene);
            Undo.RegisterCreatedObjectUndo(root, "Creer les passages");
        }
        var portalObject = root.transform.Find(name);
        if (portalObject == null)
        {
            var created = new GameObject(name, typeof(BoxCollider2D), typeof(ScenePortal));
            created.transform.SetParent(root.transform);
            created.transform.position = position;
            created.GetComponent<BoxCollider2D>().size = size;
            created.GetComponent<BoxCollider2D>().isTrigger = true;
            Undo.RegisterCreatedObjectUndo(created, "Creer un portail");
            portalObject = created.transform;
        }
        var settings = new SerializedObject(portalObject.GetComponent<ScenePortal>());
        settings.FindProperty("destinationScene").stringValue = destination;
        settings.FindProperty("arrivalId").stringValue = targetId;
        settings.ApplyModifiedProperties();
        string arrivalName = "Arrivee - " + localId;
        var arrival = root.transform.Find(arrivalName);
        if (arrival == null)
        {
            var created = new GameObject(arrivalName, typeof(SceneSpawnPoint));
            created.transform.SetParent(root.transform);
            created.transform.position = arrivalPosition;
            Undo.RegisterCreatedObjectUndo(created, "Creer un point d'arrivee");
            arrival = created.transform;
        }
        var arrivalSettings = new SerializedObject(arrival.GetComponent<SceneSpawnPoint>());
        arrivalSettings.FindProperty("id").stringValue = localId;
        arrivalSettings.ApplyModifiedProperties();
    }

    public static void Inspect()
    {
        var report = new StringBuilder();
        report.AppendLine("Playing=" + EditorApplication.isPlaying);
        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            var scene = SceneManager.GetSceneAt(index);
            report.AppendLine($"SCENE {scene.path} loaded={scene.isLoaded} dirty={scene.isDirty}");
            if (!scene.isLoaded) continue;
            foreach (var root in scene.GetRootGameObjects())
            {
                report.AppendLine("ROOT " + root.name + " position=" + root.transform.position);
                foreach (var player in root.GetComponentsInChildren<PlayerMovement>(true))
                {
                    report.AppendLine("PLAYER " + player.name + " position=" + player.transform.position);
                    foreach (var collider in player.GetComponentsInChildren<Collider2D>())
                        report.AppendLine("PLAYER COLLIDER " + collider.GetType().Name + " " + collider.bounds);
                    foreach (var visual in player.GetComponentsInChildren<SpriteRenderer>(true))
                        report.AppendLine("PLAYER VISUAL " + visual.name + " local=" + visual.transform.localPosition + " enabled=" + visual.enabled);
                }
                foreach (var camera in root.GetComponentsInChildren<Camera>(true))
                    report.AppendLine("CAMERA " + camera.name + " enabled=" + camera.enabled + " position=" + camera.transform.position + " size=" + camera.orthographicSize);
                foreach (var light in root.GetComponentsInChildren<Light2D>(true))
                    report.AppendLine("LIGHT " + light.name + " type=" + light.lightType + " intensity=" + light.intensity + " enabled=" + light.isActiveAndEnabled);
                foreach (var portal in root.GetComponentsInChildren<ScenePortal>(true))
                    report.AppendLine("PORTAL " + portal.name + " position=" + portal.transform.position + " destination=" + portal.DestinationScene + " arrival=" + portal.ArrivalId);
                foreach (var point in root.GetComponentsInChildren<SceneSpawnPoint>(true))
                    report.AppendLine("ARRIVAL " + point.Id + " position=" + point.transform.position);
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                    if (renderer is UnityEngine.Tilemaps.TilemapRenderer || renderer.name.ToLowerInvariant().Contains("grotte") || renderer.transform.parent != null && renderer.transform.parent.name.ToLowerInvariant().Contains("grotte"))
                        report.AppendLine("VISUAL " + renderer.name + " parent=" + renderer.transform.parent?.name + " position=" + renderer.transform.position + " bounds=" + renderer.bounds);
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    if (transform.name.ToLowerInvariant().Contains("grotte"))
                    {
                        report.AppendLine("ENTRANCE " + transform.name + " position=" + transform.position + " scale=" + transform.lossyScale);
                        foreach (var collider in transform.GetComponents<Collider2D>())
                            report.AppendLine("ENTRANCE COLLIDER " + collider.GetType().Name + " trigger=" + collider.isTrigger + " bounds=" + collider.bounds);
                    }
            }
        }
        File.WriteAllText("Logs/scene-portals-inspection.txt", report.ToString());
    }
}
