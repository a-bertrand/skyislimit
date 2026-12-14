using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DesertProjectChecks
{
    [MenuItem("Tools/RPG/Vérifications/Références du projet")]
    public static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Quitte Play avant le contrôle.");
        var report = new List<string>();
        try
        {
            var expected = new[] {DesertEditor.PreviewPath, DesertEditor.TreeShowcasePath}.OrderBy(p => p);
            var scenes = AssetDatabase.FindAssets("t:SceneAsset",new[]{"Assets/_Game"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".unity")).Distinct().OrderBy(p => p);
            if (!scenes.SequenceEqual(expected)) throw new Exception("Scènes présentes : " + string.Join(", ",scenes) + ". Attendues : " + string.Join(", ",expected));
            if (EditorBuildSettings.scenes.Length != 1 || !EditorBuildSettings.scenes[0].enabled || EditorBuildSettings.scenes[0].path != DesertEditor.PreviewPath)
                throw new Exception("Le build doit démarrer uniquement dans DesertModulaire.");
            report.Add("PASS Désert autonome au démarrage ; démonstration des arbres séparée du build.");
            foreach (string path in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Game/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try { ValidateRoot(root); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            report.Add("PASS Tous les prefabs : composants et références sérialisées valides.");
            var original = SceneManager.GetActiveScene();
            foreach (string path in expected)
            {
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                try
                {
                    foreach (var root in scene.GetRootGameObjects()) ValidateRoot(root);
                    if (path == DesertEditor.PreviewPath)
                    {
                        var level = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WorldLevel>(true)).Single();
                        level.Validate();
                        if (level.GetComponent<DesertPlayground>() == null) throw new Exception("Point d'entrée autonome absent.");
                    }
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene,true); }
                report.Add("PASS " + Path.GetFileName(path) + " : aucun script ni lien manquant.");
            }
            SceneManager.SetActiveScene(original);
            foreach (string path in AssetDatabase.FindAssets("t:Shader",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath))
                if (ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(path))) throw new Exception("Shader en erreur : " + path);
            report.Add("PASS Shaders du vent, du sable et des empreintes compilés.");
            report.Add("SUCCESS");
        }
        catch (Exception e) { report.Add("FAIL " + e); throw; }
        finally { Directory.CreateDirectory("Logs"); File.WriteAllLines("Logs/desert-project-checks.txt",report); }
    }

    static void ValidateRoot(GameObject root)
    {
        string[] retired = {"SandboxWorld", "ExpeditionMission", "EncounterTrigger", "EnvironmentResources", "BattleController", "GameMenu"};
        foreach (var component in root.GetComponentsInChildren<Component>(true))
        {
            if (component == null) throw new Exception(root.name + " : script manquant.");
            if (retired.Contains(component.GetType().Name)) throw new Exception("Ancien gameplay encore attaché : " + component.name);
            var serialized = new SerializedObject(component); var property = serialized.GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null && property.objectReferenceEntityIdValue != default)
                    throw new Exception(component.name + "/" + component.GetType().Name + "/" + property.propertyPath + " : référence cassée.");
            if (component is SpriteRenderer renderer && renderer.sprite == null) throw new Exception(renderer.name + " : sprite absent.");
        }
    }
}
