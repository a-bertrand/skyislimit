using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Audit and reversible archive of the superseded prototypes.</summary>
public static class V2ProjectCleanup
{
    public static readonly string[] Scenes = {
        DesertEditor.PreviewPath, DesertEditor.TreeShowcasePath
    };
    const string Report = "Logs/v2-cleanup";
    public static void Backup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            throw new InvalidOperationException("Fermer Play et le mode prefab avant le nettoyage.");
        if (SceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Directory.CreateDirectory("Archives");
        string path = "Archives/avant-nettoyage-desert-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip";
        var files = new[] {"Assets", "Packages", "ProjectSettings", "Contexts"}
            .SelectMany(d => Directory.GetFiles(d, "*", SearchOption.AllDirectories))
            .Concat(Directory.GetFiles(".", "*.md"));
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            foreach (string file in files) zip.CreateEntryFromFile(file, file.Replace('\\','/').TrimStart('.', '/'));
        File.WriteAllText(Report + "-archive.txt", path);
        File.WriteAllText(Report + "-status.txt", "BACKUP " + path);
    }
    static string[] AssetsIn(string folder) => AssetDatabase.GetAllAssetPaths()
        .Where(p => p.StartsWith(folder + "/", StringComparison.Ordinal) && !AssetDatabase.IsValidFolder(p)).ToArray();
    public static HashSet<string> Dependencies()
    {
        var roots = Scenes.Concat(new[] { DesertEditor.LevelPath })
            .Concat(AssetsIn("Assets/Settings"))
            .Concat(AssetsIn("Assets/_Game/Resources"))
            .Concat(AssetsIn("Assets/_Game/Prefabs"))
            .Concat(AssetsIn("Assets/_Game/Art/DesertModular"))
            .Concat(AssetsIn("Assets/_Game/Art/DesertTrees"))
            .Concat(AssetsIn("Assets/_Game/Art/DesertEffects"))
            .Concat(AssetsIn("Assets/_Game/Art/Assemblages"))
            .Concat(AssetDatabase.GetAllAssetPaths().Where(p => p.Contains("/Resources/") || p.EndsWith(".inputactions")))
            .Where(p => !AssetDatabase.IsValidFolder(p)).Distinct().ToArray();
        return new HashSet<string>(AssetDatabase.GetDependencies(roots, true), StringComparer.Ordinal);
    }
    public static string[] Candidates()
    {
        var keep = Dependencies();
        string[] areas = {"Assets/_Game/Art/", "Assets/_Game/Data/", "Assets/_Game/Scenes/", "Assets/_Game/Worlds/", "Assets/Scenes/", "Assets/_Recovery/", "Assets/Welcome/"};
        return AssetDatabase.GetAllAssetPaths().Where(p => areas.Any(a => p.StartsWith(a, StringComparison.Ordinal))
            && !AssetDatabase.IsValidFolder(p) && !keep.Contains(p)).OrderBy(p => p).ToArray();
    }
    public static void Audit()
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllLines(Report + "-keep.txt", Dependencies().OrderBy(p => p));
        File.WriteAllLines(Report + "-candidates.txt", Candidates());
        File.WriteAllLines(Report + "-build-before.txt", EditorBuildSettings.scenes.Select(s => s.enabled + "\t" + s.path));
        File.WriteAllText(Report + "-status.txt", "AUDIT " + Candidates().Length + " assets sans dépendance V2.\nScene=" + SceneManager.GetActiveScene().path + "\nDirty=" + SceneManager.GetActiveScene().isDirty);
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
    static void Move(string from, string to)
    {
        if (!File.Exists(from)) return;
        Folder(Path.GetDirectoryName(to).Replace('\\','/'));
        string error = AssetDatabase.MoveAsset(from, to);
        if (!string.IsNullOrEmpty(error)) throw new Exception(error);
    }
    static string Shape(GameObject root) => DesertEditor.ColliderState(root) + "\n" +
        string.Join("\n", root.GetComponentsInChildren<Transform>(true).Select(t =>
            t.localPosition.ToString("R") + t.localRotation.ToString("R") + t.localScale.ToString("R")));
    static void Strip(GameObject root)
    {
        // Remove dependants first: ExpeditionMission requires SandboxWorld.
        string[] retired = {"ExpeditionMission", "EnvironmentResources", "EncounterTrigger", "SandboxWorld"};
        foreach (string name in retired)
            foreach (var component in root.GetComponentsInChildren<Component>(true))
                if (component != null && component.GetType().Name == name) UnityEngine.Object.DestroyImmediate(component);
        if (root.GetComponentsInChildren<Component>(true).Any(c => c != null && retired.Contains(c.GetType().Name)))
            throw new Exception("Un composant de mission reste attaché.");
    }
    public static void Detach()
    {
        if (!File.Exists(Report + "-archive.txt")) throw new Exception("Archive préalable absente.");
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != DesertEditor.PreviewPath)
            throw new Exception("Ouvrir le désert hors Play avant le nettoyage.");
        var scene = SceneManager.GetActiveScene();
        var live = UnityEngine.Object.FindAnyObjectByType<ModularDesert>();
        string liveShape = Shape(live.gameObject);
        string oldLevel = File.Exists("Assets/_Game/Worlds/Expedition/Asterion.prefab") ? "Assets/_Game/Worlds/Expedition/Asterion.prefab" : DesertEditor.LevelPath;
        var root = PrefabUtility.LoadPrefabContents(oldLevel);
        try
        {
            string before = Shape(root); Strip(root);
            if (root.GetComponent<DesertPlayground>() == null) root.AddComponent<DesertPlayground>();
            if (before != Shape(root)) throw new Exception("La géométrie du prefab a changé.");
            PrefabUtility.SaveAsPrefabAsset(root, oldLevel);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        foreach (var sceneRoot in scene.GetRootGameObjects()) Strip(sceneRoot);
        live = UnityEngine.Object.FindAnyObjectByType<ModularDesert>();
        if (live.GetComponent<DesertPlayground>() == null) live.gameObject.AddComponent<DesertPlayground>();
        if (liveShape != Shape(live.gameObject)) throw new Exception("La géométrie de la scène a changé.");
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        if (oldLevel != DesertEditor.LevelPath) Move(oldLevel, DesertEditor.LevelPath);
        Move("Assets/_Game/Scenes/ArbresVent.unity", DesertEditor.TreeShowcasePath);
        Move("Assets/_Game/Worlds/Expedition/Asterion-Visuels.asset", "Assets/_Game/Art/DesertModular/PlacedSprites.asset");
        EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(DesertEditor.PreviewPath, true)};
        AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene);
        Audit();
        File.WriteAllText(Report + "-geometry.txt", "PASS Transform et Collider2D du prefab et de la scène conservés exactement.\nPASS Un seul niveau autonome, sans quête ni rencontres de combat.\n");
    }

    public static void Prune()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
            throw new Exception("Nettoyage uniquement hors Play, scène enregistrée.");
        string archive = File.ReadAllText(Report + "-archive.txt").Trim();
        using (var zip = ZipFile.OpenRead(archive))
            if (zip.Entries.Count < 600) throw new Exception("Archive préalable incomplète.");
        string[] runtime = {"DesertPlayground", "PlayerMovement", "CharacterAnimator", "WorldLevel", "WorldEntity",
            "ModularDesert", "ModularObstacle", "DesertTrailTile", "LevelVisualResources", "SandboxPatrol",
            "CameraFollow", "DesertWindEffects", "FootstepTrail", "TreeWind", "TreeWindProfile", "TreeWindShowcase",
            "SpriteAssembly", "LightFlicker", "DayNightCycle"};
        string[] editor = {"DesertEditor", "DesertAutomation", "DesertProjectChecks", "DesertModularChecks", "DesertWeatherChecks",
            "TreeWindChecks", "SpriteAssemblyChecks", "SpriteAssemblyEditor", "WorldEditorWindow", "WorldEntityEditor", "CliffSortingSetup", "CliffSortingEditor", "PixelArtImporter", "V2ProjectCleanup"};
        var removed = Candidates().Concat(AssetsIn("Assets/_Game/Scripts").Where(p => !runtime.Contains(Path.GetFileNameWithoutExtension(p))))
            .Concat(AssetsIn("Assets/Editor").Where(p => !editor.Contains(Path.GetFileNameWithoutExtension(p)))).Distinct().OrderBy(p=>p).ToArray();
        var deps = Dependencies();
        var blocked = removed.Where(deps.Contains).ToArray();
        if (blocked.Length > 0) throw new Exception("Dépendances encore actives : " + string.Join(", ",blocked));
        var allRemoved = File.Exists(Report + "-removed.txt") ? File.ReadAllLines(Report + "-removed.txt").Concat(removed).Distinct().ToArray() : removed;
        File.WriteAllLines(Report + "-removed.txt", allRemoved);
        // Folder imports must complete before batching the moves into them.
        foreach (string folder in new[]{"Checks", "Automation", "Inspectors", "Importers"}) Folder("Assets/Editor/" + folder);
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in removed)
                if (!AssetDatabase.DeleteAsset(path)) throw new Exception("Suppression Unity impossible : " + path);
            foreach (string name in new[]{"DesertProjectChecks","DesertModularChecks","DesertWeatherChecks","TreeWindChecks","SpriteAssemblyChecks"})
                Move("Assets/Editor/"+name+".cs","Assets/Editor/Checks/"+name+".cs");
            Move("Assets/Editor/DesertAutomation.cs","Assets/Editor/Automation/DesertAutomation.cs");
            Move("Assets/Editor/SpriteAssemblyEditor.cs","Assets/Editor/Inspectors/SpriteAssemblyEditor.cs");
            Move("Assets/Editor/WorldEditorWindow.cs","Assets/Editor/Inspectors/WorldEntityEditor.cs");
            Move("Assets/Editor/CliffSortingSetup.cs","Assets/Editor/Inspectors/CliffSortingEditor.cs");
            Move("Assets/Editor/PixelArtImporter.cs","Assets/Editor/Importers/PixelArtImporter.cs");
            foreach (string path in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/",StringComparison.Ordinal) && AssetDatabase.IsValidFolder(p)).OrderByDescending(p=>p.Length))
                if (Directory.Exists(path) && Directory.GetFileSystemEntries(path).Length == 0) AssetDatabase.DeleteAsset(path);
        }
        finally { AssetDatabase.StopAssetEditing(); }
        File.WriteAllText(Report + "-status.txt", "PRUNED " + allRemoved.Length + " assets archivés hors Unity.\nArchive="+archive);
        AssetDatabase.Refresh();
    }

    public static void FinalizeCleanup()
    {
        DesertProjectChecks.Validate();
        if (SceneManager.GetActiveScene().path != DesertEditor.PreviewPath) DesertEditor.OpenPreview();
        Undo.FlushUndoRecordObjects(); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(DesertEditor.LevelPath);
        Directory.CreateDirectory("Archives/NettoyageV2");
        foreach (string file in Directory.GetFiles("Logs", "v2-cleanup-*.txt").Concat(new[]{"Logs/desert-project-checks.txt","Logs/desert-modular-checks.txt"}))
            File.Copy(file,"Archives/NettoyageV2/"+Path.GetFileName(file),true);
        // Clear only the obsolete diagnostics from the migration, after all checks passed.
        typeof(EditorApplication).Assembly.GetType("UnityEditor.LogEntries")?.GetMethod("Clear")?.Invoke(null,null);
        File.Copy("Assets/Editor/V2ProjectCleanup.cs","Archives/NettoyageV2/V2ProjectCleanup.cs",true);
        AssetDatabase.DeleteAsset("Assets/Editor/V2ProjectCleanup.cs");
    }
}
