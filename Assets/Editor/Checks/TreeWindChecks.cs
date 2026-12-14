using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class TreeWindChecks
{
    private const string Running="TreeWindChecks.Running";
    private static string Report => SessionState.GetBool("TreeWindChecks.Desert",false)
        ? "output/tree-wind/verification-desert.txt" : "output/tree-wind/verification-animation.txt";
    private static readonly List<string> lines=new List<string>();
    private static readonly Stack<IEnumerator> routines=new Stack<IEnumerator>();
    private static int lastFrame;
    private static bool previousBackground;
    private static double deadline;
    private static string error;
    static TreeWindChecks()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Running,false))
            {
                lines.Clear();routines.Clear();error=null;lastFrame=-1;deadline=EditorApplication.timeSinceStartup+90;
                previousBackground=Application.runInBackground;Application.runInBackground=true;EditorApplication.isPaused=false;
                Application.logMessageReceived+=Observe;routines.Push(SessionState.GetBool("TreeWindChecks.Desert",false)?RunDesert():Run());EditorApplication.update+=Tick;
            }
            if(state==PlayModeStateChange.ExitingPlayMode && SessionState.GetBool(Running,false))
            { lines.Add("FAIL Vérification interrompue.");Finish(false); }
        };
    }
    [MenuItem("Tools/RPG/Vérifications/Animation des arbres")]
    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty) throw new Exception("Enregistre la scène et quitte Play avant le contrôle.");
        StageUtility.GoToMainStage();EditorSceneManager.OpenScene(DesertEditor.TreeShowcasePath);
        SessionState.SetBool("TreeWindChecks.Desert",false);
        File.WriteAllText(Report,"RUNNING\n");SessionState.SetBool(Running,true);EditorApplication.EnterPlaymode();
    }
    public static void CheckDesert()
    {
        DesertEditor.OpenPreview();SessionState.SetBool("TreeWindChecks.Desert",true);
        File.WriteAllText(Report,"RUNNING\n");
        SessionState.SetBool(Running,true);EditorApplication.EnterPlaymode();
    }
    private static void Observe(string message,string stack,LogType type)
    { if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)error=message+"\n"+stack; }
    private static void Check(bool value,string message)
    { if(!value)throw new Exception(message);lines.Add("PASS "+message);File.AppendAllText(Report,"PASS "+message+"\n"); }
    private static void Tick()
    {
        try
        {
            if(error!=null)throw new Exception(error);
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Délai de vérification dépassé.");
            EditorApplication.QueuePlayerLoopUpdate();if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
            if(routines.Count==0){Finish(true);return;}
            var current=routines.Peek();if(!current.MoveNext()){routines.Pop();return;}
            if(current.Current is IEnumerator nested)routines.Push(nested);
        }
        catch(Exception e){lines.Add("FAIL "+e);Finish(true);Debug.LogException(e);}
    }
    private static void Finish(bool exit)
    {
        Application.logMessageReceived-=Observe;EditorApplication.update-=Tick;SessionState.SetBool(Running,false);
        Application.runInBackground=previousBackground;Time.timeScale=1;routines.Clear();File.WriteAllLines(Report,lines);
        if(exit)EditorApplication.ExitPlaymode();
    }
    private static IEnumerator Wait(float seconds)
    {float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)yield return null;}
    private static IEnumerator Capture(string key)
    {
        string path="output/tree-wind/"+key+".png";DateTime before=DateTime.UtcNow;
        ScreenCapture.CaptureScreenshot(path);yield return null;yield return null;
        while(!File.Exists(path)||File.GetLastWriteTimeUtc(path)<before)yield return null;
    }
    private static Texture2D Read(string key)
    {
        var image=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!image.LoadImage(File.ReadAllBytes("output/tree-wind/"+key+".png")))throw new Exception("Capture illisible.");
        return image;
    }
    private static int Differences(Texture2D a,Texture2D b,Rect area)
    {
        var ca=a.GetPixels32();var cb=b.GetPixels32();int changed=0;
        for(int y=Mathf.Max(0,Mathf.CeilToInt(area.yMin));y<Mathf.Min(a.height,Mathf.FloorToInt(area.yMax));y++)
            for(int x=Mathf.Max(0,Mathf.CeilToInt(area.xMin));x<Mathf.Min(a.width,Mathf.FloorToInt(area.xMax));x++)
                if(!ca[y*a.width+x].Equals(cb[y*b.width+x]))changed++;
        return changed;
    }
    private static Rect ScreenRect(Camera camera,Vector3 min,Vector3 max)
    {var a=camera.WorldToScreenPoint(min);var b=camera.WorldToScreenPoint(max);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}

    private static IEnumerator Run()
    {
        yield return null;yield return null;
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(DesertEditor.TreeArt+"/TreeWind.shader");
        Check(shader!=null&&!ShaderUtil.ShaderHasError(shader),"Shader de vent compilé sans erreur");
        string original=DesertEditor.Geometry(AssetDatabase.LoadAssetAtPath<GameObject>(DesertEditor.TreeBasePath));
        for(int i=0;i<3;i++)
        {
            var variant=AssetDatabase.LoadAssetAtPath<GameObject>(DesertEditor.TreeVariantPath(i));
            Check(PrefabUtility.GetPrefabAssetType(variant)==PrefabAssetType.Variant,"Arbre "+DesertEditor.TreeNames[i]+" : vrai Prefab Variant");
            Check(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(variant))==DesertEditor.TreeBasePath,"Arbre "+DesertEditor.TreeNames[i]+" : hérite du modèle Xeno commun");
            Check(DesertEditor.Geometry(variant)==original,"Arbre "+DesertEditor.TreeNames[i]+" : collision héritée intacte");
        }
        var level=AssetDatabase.LoadAssetAtPath<GameObject>(DesertEditor.LevelPath);
        var levelTrees=level.GetComponentsInChildren<TreeWind>(true);
        Check(levelTrees.Length==5 && levelTrees.Select(t=>t.target.sprite).Distinct().Count()==3,"Les cinq arbres du désert utilisent les trois variantes");
        var showcase=Object.FindAnyObjectByType<TreeWindShowcase>();var trees=showcase.trees;
        Check(trees.Length==3&&trees.Select(t=>t.profile).Distinct().Count()==1,"Les trois arbres partagent le même profil de vent");
        Check(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c=>c.enabled)==1,"Une caméra active dans la démonstration");
        var camera=Camera.main;var shapes=trees.Select(t=>DesertEditor.Geometry(t.gameObject)).ToArray();
        yield return Wait(.7f);yield return Capture("vent-a");yield return Wait(1.3f);yield return Capture("vent-b");
        var a=Read("vent-a");var b=Read("vent-b");
        try
        {
            for(int i=0;i<trees.Length;i++)
            {
                var bounds=trees[i].target.bounds;
                var canopy=ScreenRect(camera,new Vector3(bounds.min.x,trees[i].transform.position.y+bounds.size.y*.55f,0),bounds.max);
                var trunk=ScreenRect(camera,new Vector3(bounds.min.x,trees[i].transform.position.y+.05f,0),new Vector3(bounds.max.x,trees[i].transform.position.y+.7f,0));
                int moving=Differences(a,b,canopy),root=Differences(a,b,trunk);
                Check(moving>20,DesertEditor.TreeNames[i]+" : mouvement du feuillage visible dans le rendu ("+moving+" pixels)");
                Check(root==0,DesertEditor.TreeNames[i]+" : base du tronc visuellement immobile");
                Check(DesertEditor.Geometry(trees[i].gameObject)==shapes[i],DesertEditor.TreeNames[i]+" : Transform et collision immobiles pendant l'animation");
            }
        }
        finally {Object.DestroyImmediate(a);Object.DestroyImmediate(b);}
        Time.timeScale=0;yield return Wait(.2f);yield return Capture("pause-a");yield return Wait(.5f);yield return Capture("pause-b");
        a=Read("pause-a");b=Read("pause-b");
        Check(Differences(a,b,new Rect(0,0,a.width,a.height))==0,"Le vent se fige avec la pause du jeu");Object.DestroyImmediate(a);Object.DestroyImmediate(b);
        Time.timeScale=1;
        foreach(var tree in trees)tree.enabled=false;
        yield return null;
        foreach(var tree in trees)
        {
            var block=new MaterialPropertyBlock();tree.target.GetPropertyBlock(block);
            Check(block.GetVector("_WindMotion").z==0,"Désactiver le composant arrête le vent sans matériau dupliqué");
            tree.enabled=true;
        }
        Check(error==null,"Animation, héritage des variantes et collisions vérifiés sans erreur Unity");
    }

    private static IEnumerator RunDesert()
    {
        yield return Wait(.6f);
        var level=Object.FindAnyObjectByType<WorldLevel>();
        Check(level!=null&&level.GetComponent<DesertPlayground>()!=null&&level.identifier=="Asterion","Désert jouable chargé sans erreur");
        var trees=level.GetComponentsInChildren<TreeWind>();
        Check(trees.Length==5&&trees.Select(t=>t.target.sprite).Distinct().Count()==3,"Trois variantes visibles sur les cinq arbres du désert en Play");
        Check(trees.All(t=>t.enabled&&t.profile!=null&&t.target.sharedMaterial.shader.name=="SkyIsLimit/2D/Tree Wind"),"Vent actif sur tous les arbres du niveau");
        Check(level.CanStand(level.player.transform.position),"Arrivée du joueur hors collision");
        yield return Capture("desert");
        Check(error==null,"Intégration dans le désert terminée sans erreur Unity");
    }
}
