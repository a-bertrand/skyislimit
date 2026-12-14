using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Local editor command bridge, restricted to the desert tools and checks.</summary>
[InitializeOnLoad]
public static class DesertAutomation
{
    private const string Request = "Logs/desert-command.txt";
    private static double nextPoll;
    static DesertAutomation() => EditorApplication.update += Poll;
    private static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        nextPoll = EditorApplication.timeSinceStartup + 1;
        if (!File.Exists(Request)) return;
        string command = File.ReadAllText(Request).Trim();
        if (command.Length == 0) return;
        File.WriteAllText(Request, "");
        try
        {
            switch (command)
            {
                case "status": break;
                case "desert-sunset": SunsetLightingEditor.Apply(); break;
                case "sun-shadow-fix": SunShadowFootprintEditor.Fix(); break;
                case "sun-shadow-test": SunShadowChecks.Start(); break;
                case "sun-shadow-contact-checks": SunShadowContactChecks.Validate(); break;
                case "decor-lighting-inspect": DecorLightingEditor.Inspect(); break;
                case "decor-lighting-prepare": DecorLightingEditor.Prepare(); break;
                case "decor-lighting-checks": DecorLightingChecks.Validate(); break;
                case "refresh": AssetDatabase.Refresh(); break;
                case "open": DesertEditor.OpenPreview(); break;
                case "validate": DesertProjectChecks.Validate(); break;
                case "terrain-test": DesertModularChecks.Start(); break;
                case "weather-test": DesertWeatherChecks.Start(); break;
                case "trees-test": TreeWindChecks.Start(); break;
                case "sprites-checks": SpriteAssemblyChecks.Validate(); break;
                case "sprites-test": SpriteAssemblyChecks.Start(); break;
                case "atlas70": DesertAtlas70Editor.PrepareMenu(); break;
                case "biome70-checks": DesertAtlas70Importer.ValidateCompleteBiome(); break;
                case "biome70-prefabs": DesertBiomePrefabs.Prepare(); break;
                case "cave70-checks": CaveSand70Editor.Validate(); break;
                case "cave70-prefabs": CaveSand70Editor.Prepare(); break;
                case "cave70-lighting": CaveSand70Editor.FixLighting(); break;
                case "cave70-lighting-checks": CaveSandLightingChecks.Validate(); break;
                case "exterior70-prepare": DesertExterior70Editor.Prepare(); break;
                case "exterior70-checks": DesertExterior70Editor.Validate(); break;
                case "exterior70-lighting": DesertExterior70Editor.CheckLighting(); break;
                case "portals-inspect": ScenePortalEditor.Inspect(); break;
                case "portals-install": ScenePortalEditor.Install(); break;
                case "portals-test": ScenePortalChecks.Start(); break;
                case "stop": if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode(); break;
                default: throw new InvalidOperationException("Commande inconnue : " + command);
            }
            File.WriteAllText("Logs/desert-automation.txt", "OK " + command + "\nScene=" + SceneManager.GetActiveScene().name + "\nDirty=" + SceneManager.GetActiveScene().isDirty + "\nPlaying=" + EditorApplication.isPlaying);
        }
        catch (Exception e) { File.WriteAllText("Logs/desert-automation.txt", "FAIL " + command + "\n" + e); Debug.LogException(e); }
    }
}
