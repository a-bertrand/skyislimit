using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class SpriteAssemblyChecks
{
    private const string Folder="output/sprite-assembly/";
    private const string Key="SpriteAssemblyChecks.Running";
    private static readonly List<string> lines=new List<string>();
    private static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();
    private static int lastFrame;
    private static double deadline;
    private static bool background;
    private static string error;
    static SpriteAssemblyChecks()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))
            {
                lines.Clear();stack.Clear();error=null;lastFrame=-1;deadline=EditorApplication.timeSinceStartup+60;
                background=Application.runInBackground;Application.runInBackground=true;EditorApplication.isPaused=false;
                stack.Push(Run());Application.logMessageReceived+=Observe;EditorApplication.update+=Tick;
            }
            if(state==PlayModeStateChange.ExitingPlayMode&&SessionState.GetBool(Key,false))Finish(false,"Interruption");
        };
    }
    private static void Check(bool ok,string label)
    {if(!ok)throw new Exception(label);lines.Add("PASS "+label);}
    [MenuItem("Tools/RPG/Vérifications/Assemblage des sprites")]
    public static void Validate()
    {
        Directory.CreateDirectory(Folder);lines.Clear();var preview=EditorSceneManager.NewPreviewScene();
        var root=new GameObject("Référence de test",typeof(SpriteRenderer));SceneManager.MoveGameObjectToScene(root,preview);
        string generatedPath=null;
        try
        {
            var source=root.GetComponent<SpriteRenderer>();source.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/StationV2/station-shuttle.asset");
            source.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
            root.transform.position=new Vector3(3,-7,0);root.transform.localScale=new Vector3(.1281768f,.1281768f,1);
            var all=SpriteAssemblyUtility.Sprites(source.sprite.texture);var sprites=DesertEditor.ShipPieceNames.Select(n=>all.Single(s=>s.name==n)).ToArray();
            string meta=File.ReadAllText(DesertEditor.ShipImagePath+".meta");
            var assembly=SpriteAssemblyUtility.Assemble(source,sprites);
            generatedPath=AssetDatabase.GetAssetPath(assembly.resources);
            Check(assembly.pieces.Length==3&&!source.enabled,"Trois morceaux créés ; image complète conservée mais masquée");
            Check(assembly.pieces.All(p=>p.renderer.transform.localScale==Vector3.one),"Une seule échelle commune, sans compensation sur les morceaux");
            Check(assembly.pieces.All(p=>p.renderer.transform.localPosition==Vector3.zero),"Origine commune : tous les morceaux restent à zéro pour le rendu pixel art");
            VerifyCoordinates(assembly);
            root.transform.localScale=new Vector3(2,1.3f,1);root.transform.rotation=Quaternion.Euler(0,0,31);VerifyCoordinates(assembly);
            Check(true,"Les coordonnées restent exactes après rotation et changement de taille du parent");
            var first=assembly.pieces[0];SpriteAssemblyUtility.IndependentSort(first,-50);
            var renderers=assembly.pieces.Select(p=>p.renderer).ToArray();
            SpriteAssemblyUtility.Assemble(source,sprites);
            Check(renderers.SequenceEqual(assembly.pieces.Select(p=>p.renderer))&&first.renderer.GetComponent<SortingGroup>().sortingOrder==-50,"Mise à jour sans doublon et sans écraser le tri personnalisé");
            first.renderer.transform.localPosition+=Vector3.right*10;Vector3 manual=first.renderer.transform.localPosition;
            SpriteAssemblyUtility.Realign(assembly);Undo.FlushUndoRecordObjects();Undo.PerformUndo();
            Check(first.renderer.transform.localPosition==manual,"Annuler restitue le placement manuel avant recalage");
            Undo.PerformRedo();VerifyCoordinates(assembly);Check(true,"Rétablir restaure le recalage exact");
            assembly.reflection=new Vector2(-1,1);SpriteAssemblyUtility.Realign(assembly);VerifyCoordinates(assembly);
            Check(assembly.pieces.All(p=>p.renderer.flipX),"Retournement horizontal conservé pour l'ensemble");
            Check(File.ReadAllText(DesertEditor.ShipImagePath+".meta")==meta,"Découpes, pivots et image source non modifiés");
        }
        catch(Exception e){lines.Add("FAIL "+e);throw;}
        finally{Object.DestroyImmediate(root);EditorSceneManager.ClosePreviewScene(preview);if(generatedPath!=null)AssetDatabase.DeleteAsset(generatedPath);File.WriteAllLines(Folder+"verification-editeur.txt",lines);}
    }
    public static void InspectGeometry()
    {
        var assembly=Object.FindAnyObjectByType<SpriteAssembly>();
        var report=new List<string>();
        foreach(var renderer in new[]{assembly.reference}.Concat(assembly.pieces.Select(p=>p.renderer)))
        {
            var sprite=renderer.sprite;var vertices=sprite.vertices;var uv=sprite.uv;
            report.Add(renderer.name+" rect="+sprite.rect+" pivot="+sprite.pivot+" ppu="+sprite.pixelsPerUnit+" texture="+sprite.texture.width+"x"+sprite.texture.height+" bounds="+renderer.bounds);
            for(int i=0;i<Math.Min(vertices.Length,8);i++)
            {
                Vector2 pixel=Vector2.Scale(uv[i],new Vector2(sprite.texture.width,sprite.texture.height));
                report.Add("v="+vertices[i].ToString("F6")+" uvPixels="+pixel.ToString("F6")+" error="+(vertices[i]-(pixel-sprite.rect.position-sprite.pivot)/sprite.pixelsPerUnit).ToString("F6"));
            }
        }
        File.WriteAllLines(Folder+"geometrie.txt",report);
    }
    private static void VerifyCoordinates(SpriteAssembly assembly)
    {
        foreach(var piece in assembly.pieces)
        {
            var sprite=piece.renderer.sprite;
            foreach(var point in new[]{sprite.rect.min,sprite.rect.max,sprite.rect.center})
            {
                Vector2 local=Vector2.Scale((point-sprite.rect.position-sprite.pivot)/sprite.pixelsPerUnit,assembly.reflection);
                Vector3 actual=piece.renderer.transform.TransformPoint(local);
                Vector3 expected=assembly.transform.TransformPoint(Vector2.Scale((point-assembly.originPixels)/assembly.pixelsPerUnit,assembly.reflection));
                if((actual-expected).sqrMagnitude>.0000001f)throw new Exception("Coordonnées incorrectes : "+sprite.name);
            }
        }
    }
    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Quitter Play avant le contrôle.");
        Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"verification-jeu.txt","RUNNING\n");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    private static void Observe(string message,string trace,LogType type)
    {if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)error=message+"\n"+trace;}
    private static void Tick()
    {
        try
        {
            if(error!=null)throw new Exception(error);
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Délai dépassé");
            EditorApplication.QueuePlayerLoopUpdate();if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
            if(stack.Count==0){Finish(true,null);return;}
            var current=stack.Peek();if(!current.MoveNext()){stack.Pop();return;}
            if(current.Current is IEnumerator nested)stack.Push(nested);
        }
        catch(Exception e){Finish(true,e.ToString());}
    }
    private static void Finish(bool exit,string failure)
    {
        Application.logMessageReceived-=Observe;EditorApplication.update-=Tick;SessionState.SetBool(Key,false);
        if(failure!=null)lines.Add("FAIL "+failure);Time.timeScale=1;Application.runInBackground=background;
        File.WriteAllLines(Folder+"verification-jeu.txt",lines);stack.Clear();if(exit)EditorApplication.ExitPlaymode();
    }
    private static IEnumerator Wait(float seconds)
    {float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)yield return null;}
    private static IEnumerator Capture(string name)
    {
        string path=Folder+name+".png";var start=DateTime.UtcNow;ScreenCapture.CaptureScreenshot(path);yield return null;yield return null;
        while(!File.Exists(path)||File.GetLastWriteTimeUtc(path)<start)yield return null;
    }
    private static IEnumerator Run()
    {
        yield return Wait(1);
        var level=Object.FindAnyObjectByType<WorldLevel>();var assembly=level.GetComponentInChildren<SpriteAssembly>();
        Check(assembly!=null&&assembly.pieces.Length==3,"Assemblage chargé dans le désert en Play");VerifyCoordinates(assembly);
        Check(assembly.pieces.All(p=>p.renderer.enabled&&EditorUtility.IsPersistent(p.renderer.sprite)&&p.renderer.sharedMaterial==assembly.reference.sharedMaterial),"Sprites persistants et matériau commun conservés");
        Check(assembly.reference.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.enabled)==3,"Aucun essai manuel ou visuel complet affiché en double");
        Check(assembly.pieces.All(p=>p.renderer.GetComponent<SortingGroup>().sortAtRoot),"Chaque morceau peut être trié indépendamment du groupe de la navette");
        yield return Capture("vaisseau-assemble");
        level.levelCamera.GetComponent<CameraFollow>().enabled=false;
        Time.timeScale=0;level.GetComponentInChildren<DesertWindEffects>().enabled=false;
        foreach(var r in level.player.GetComponentsInChildren<Renderer>())r.enabled=false;
        yield return Wait(.2f);yield return Capture("assemblage-seul");
        foreach(var piece in assembly.pieces)piece.renderer.enabled=false;
        assembly.reference.enabled=true;yield return null;yield return Capture("image-reference");
        assembly.reference.enabled=false;foreach(var piece in assembly.pieces)piece.renderer.enabled=true;
        var ship=assembly.GetComponentInParent<WorldEntity>();string collisions=DesertEditor.ColliderState(ship.gameObject);
        var scale=ship.transform.localScale;ship.transform.localScale=scale*1.25f;VerifyCoordinates(assembly);
        Check(true,"Agrandir la racine garde les trois parties assemblées");
        ship.transform.localScale=scale;
        Check(DesertEditor.ColliderState(ship.gameObject)==collisions,"Colliders conservés après le test d'échelle");
        Check(error==null,"Rendu du vaisseau terminé sans erreur Unity");
    }
}
