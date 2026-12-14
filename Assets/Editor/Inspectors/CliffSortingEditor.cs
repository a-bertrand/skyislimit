using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Place le tri dans l'emprise au sol, en conservant les positions visibles et les colliders.</summary>
public static class CliffSortingEditor
{
    public const string AnchorName="Point de tri · emprise au sol";
    [MenuItem("CONTEXT/ModularObstacle/Recentrer le point de tri au sol")]
    private static void RecenterContext(MenuCommand command)
    {
        var obstacle=(ModularObstacle)command.context;
        Undo.RegisterFullObjectHierarchyUndo(obstacle.gameObject,"Recentrer le tri au sol");Recenter(obstacle);
        EditorUtility.SetDirty(obstacle.gameObject);EditorSceneManager.MarkSceneDirty(obstacle.gameObject.scene);
    }
    [MenuItem("CONTEXT/ModularObstacle/Recentrer le point de tri au sol",true)]
    private static bool CanRecenter(MenuCommand command)
    {
        var obstacle=command.context as ModularObstacle;
        return obstacle!=null&&obstacle.kind==ModularObstacle.Kind.Cliff&&obstacle.gameObject.scene.IsValid()&&obstacle.transform.Find(AnchorName)!=null;
    }
    public static void Recenter(ModularObstacle obstacle)
    {
        var root=obstacle.transform;
        var points=obstacle.GetComponents<PolygonCollider2D>().Where(c=>!c.isTrigger)
            .SelectMany(c=>Enumerable.Range(0,c.pathCount).SelectMany(i=>c.GetPath(i).Select(p=>p+c.offset))).ToArray();
        if(points.Length==0)throw new Exception("Le décor nécessite une emprise PolygonCollider2D.");
        float center=(points.Min(p=>p.y)+points.Max(p=>p.y))*.5f;
        var old=root.GetComponent<SortingGroup>();var anchor=root.Find(AnchorName);
        if(anchor==null)
        {
            anchor=new GameObject(AnchorName,typeof(SortingGroup)).transform;anchor.SetParent(root,false);
            var group=anchor.GetComponent<SortingGroup>();
            if(old!=null){group.sortingLayerID=old.sortingLayerID;group.sortingOrder=old.sortingOrder;}
            foreach(var renderer in root.GetComponentsInChildren<Renderer>())
                if(renderer.transform.parent==root)renderer.transform.SetParent(anchor,true);
        }
        // Le point de tri bouge ; les images restent exactement à leur place.
        var children=anchor.Cast<Transform>().ToArray();var positions=children.Select(c=>c.position).ToArray();
        anchor.localPosition=new Vector3(0,center,0);
        for(int i=0;i<children.Length;i++)children[i].position=positions[i];
        if(old!=null)Object.DestroyImmediate(old);
    }
}
