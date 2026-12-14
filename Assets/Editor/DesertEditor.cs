using System;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Entry points for the authored desert. Never regenerates the level.</summary>
public static class DesertEditor
{
    public const string PreviewPath = "Assets/_Game/Scenes/DesertModulaire.unity";
    public const string LevelPath = "Assets/_Game/Prefabs/Levels/Asterion.prefab";
    public const string Art = "Assets/_Game/Art/DesertModular";
    public const string Kit = "Assets/_Game/Prefabs/DesertModular";
    public const string TreeArt = "Assets/_Game/Art/DesertTrees";
    public const string TreeBasePath = Kit + "/Arbre-Xeno.prefab";
    public const string WindProfilePath = TreeArt + "/Vent-Desert.asset";
    public const string TreeShowcasePath = "Assets/_Game/Scenes/Tests/ArbresVent.unity";
    public const string EffectsArt = "Assets/_Game/Art/DesertEffects";
    public const string ShipImagePath = "Assets/_Game/Art/StationV2/station-shuttle.png";
    public static readonly string[] ShipPieceNames = {"rampe", "vaisseau bas", "vaisseau haut"};
    public static readonly string[] TreeNames = {"Parasol", "Fourchu", "Elance"};
    public static string TreeVariantPath(int i) => Kit + "/Arbre-Xeno-" + TreeNames[i] + ".prefab";

    [MenuItem("Tools/RPG/Ouvrir le désert", false, 0)]
    public static void OpenPreview() => OpenScene(PreviewPath);
    [MenuItem("Tools/RPG/Éditer le niveau", false, 1)]
    public static void EditLevel() => AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<GameObject>(LevelPath));
    [MenuItem("Tools/RPG/Objets/Ouvrir les prefabs")]
    public static void OpenKit() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(Kit);
    [MenuItem("Tools/RPG/Objets/Ouvrir les trois arbres")]
    public static void OpenTrees() => Selection.objects = TreeNames.Select((_,i) => AssetDatabase.LoadAssetAtPath<GameObject>(TreeVariantPath(i))).ToArray();
    [MenuItem("Tools/RPG/Vent/Régler le vent commun")]
    public static void OpenWind() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<TreeWindProfile>(WindProfilePath);
    [MenuItem("Tools/RPG/Vent/Ouvrir la démonstration")]
    public static void OpenShowcase() => OpenScene(TreeShowcasePath);
    public static void OpenScene(string path)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Quitte Play avant de changer de scène.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        StageUtility.GoToMainStage();
        EditorSceneManager.OpenScene(path);
    }

    public static string ColliderState(GameObject root) => string.Join("\n", root.GetComponentsInChildren<Collider2D>(true).Select(EditorJsonUtility.ToJson));
    public static string Geometry(GameObject root)
    {
        string V(Vector3 v) => v.x.ToString("R", CultureInfo.InvariantCulture) + "," + v.y.ToString("R", CultureInfo.InvariantCulture) + "," + v.z.ToString("R", CultureInfo.InvariantCulture);
        return V(root.transform.localPosition)+"|"+V(root.transform.localEulerAngles)+"|"+V(root.transform.localScale)+"|"+
            string.Join("|",root.GetComponentsInChildren<Collider2D>(true).Select(c=>c.GetType().Name+":"+c.enabled+":"+c.isTrigger+":"+V(c.offset)+":"+
                (c is PolygonCollider2D p ? string.Join(";",Enumerable.Range(0,p.pathCount).Select(i=>string.Join("/",p.GetPath(i).Select(v=>V(v))))) :
                 c is BoxCollider2D b ? V(b.size) : c is CircleCollider2D circle ? circle.radius.ToString("R",CultureInfo.InvariantCulture) : c.GetShapeHash().ToString())));
    }
}
