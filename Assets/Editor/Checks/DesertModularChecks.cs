using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

/// <summary>Vérifie les assets persistants, la peinture du chemin et la collision réelle du tronc.</summary>
[InitializeOnLoad]
public static class DesertModularChecks
{
    private const string Running = "DesertModularChecks.Running";
    private const string Report = "Logs/desert-modular-checks.txt";
    private static readonly List<string> results = new List<string>();
    private static IEnumerator routine;
    private static Gamepad driver;
    private static bool previousBackground;
    private static int lastFrame;
    private static double deadline;
    private static string runtimeError;

    static DesertModularChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if(state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Running,false))
            {
                results.Clear(); runtimeError=null; lastFrame=-1;
                deadline=EditorApplication.timeSinceStartup+90;
                previousBackground=Application.runInBackground; Application.runInBackground=true;
                EditorApplication.isPaused=false; driver=InputSystem.AddDevice<Gamepad>();
                routine=Run(); EditorApplication.update+=Tick; Application.logMessageReceived+=Observe;
            }
            if(state == PlayModeStateChange.ExitingPlayMode && SessionState.GetBool(Running,false))
            { results.Add("FAIL Test interrompu."); Finish(false); }
        };
    }

    [MenuItem("Tools/RPG/Vérifications/Terrain et collisions")]
    public static void Start()
    {
        DesertEditor.OpenPreview();
        File.WriteAllText(Report,"RUNNING\n");
        SessionState.SetBool(Running,true); EditorApplication.EnterPlaymode();
    }

    private static void Observe(string message,string stack,LogType type)
    { if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) runtimeError=message+"\n"+stack; }
    private static void Check(bool value,string message)
    { if(!value) throw new Exception(message); results.Add("PASS "+message); File.AppendAllText(Report,"PASS "+message+"\n"); }
    private static void Tick()
    {
        try
        {
            if(runtimeError!=null) throw new Exception(runtimeError);
            if(EditorApplication.timeSinceStartup>deadline) throw new Exception("Délai dépassé.");
            EditorApplication.QueuePlayerLoopUpdate();
            if(Time.frameCount==lastFrame)return;
            lastFrame=Time.frameCount;
            if(!routine.MoveNext()) Finish(true);
        }
        catch(Exception e) { results.Add("FAIL "+e); Finish(true); Debug.LogException(e); }
    }
    private static void Finish(bool exit)
    {
        EditorApplication.update-=Tick; Application.logMessageReceived-=Observe;
        if(driver!=null && driver.added) InputSystem.RemoveDevice(driver);
        driver=null; routine=null; SessionState.SetBool(Running,false);
        Application.runInBackground=previousBackground;
        File.WriteAllLines(Report,results);
        if(exit) EditorApplication.ExitPlaymode();
    }
    private static void Steer(Vector2 value) => InputSystem.QueueStateEvent(driver,new GamepadState { leftStick=value });
    private static void Position(Rigidbody2D body,Vector2 point)
    { Steer(Vector2.zero); body.linearVelocity=Vector2.zero;body.position=point;body.transform.position=point;Physics2D.SyncTransforms(); }

    private static IEnumerator Run()
    {
        yield return null; yield return null;
        var level=Object.FindAnyObjectByType<WorldLevel>();
        Check(level!=null && level.GetComponent<DesertPlayground>()!=null && level.identifier=="Asterion","Scène de test : désert natif chargé");
        
         var modular=level.GetComponent<ModularDesert>();
        Check(modular!=null && modular.sand.GetUsedTilesCount()>0 && modular.trail.GetUsedTilesCount()>0 && modular.landingPad.GetUsedTilesCount()>0,"Trois Tilemaps enregistrées : sable, chemin, dalles");
        Check(!level.GetComponentsInChildren<SpriteRenderer>(true).Any(s=>s.sprite!=null && s.sprite.texture.name=="desert-backdrop"),"Aucune illustration de désert utilisée comme fond");
        Check(level.Entities.Count(e=>e.typeId=="Scarabee")==3 && level.Entities.Select(e=>e.Id).Distinct().Count()==level.Entities.Count(),"Trois créatures et identités uniques conservées");
        Check(level.GetComponentsInChildren<ModularObstacle>().All(o=>o.GetComponents<Collider2D>().Length>0 && EditorUtility.IsPersistent(o.body.sprite)),"Chaque décor possède sa collision et un sprite persistant");
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(DesertEditor.LevelPath);
        Check(source.GetComponentsInChildren<ModularObstacle>().All(o=>PrefabUtility.GetCorrespondingObjectFromSource(o)!=null),"Décors enregistrés comme instances de prefabs réutilisables");
        foreach(string name in new[]{"ground-atlas","cliff-atlas","prop-atlas","trail-patch","beacon"})
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(DesertEditor.Art+"/"+name+".png");
            Check(importer.filterMode==FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression==TextureImporterCompression.Uncompressed,name+" : import Point sans mipmaps ni compression");
        }
        var pixels=level.levelCamera.GetComponent<PixelPerfectCamera>();
        Check(pixels.enabled && pixels.assetsPPU==32 && pixels.refResolutionX==640 && pixels.refResolutionY==360,"Caméra sur la grille 640×360 à 32 PPU");
        Check(!level.levelCamera.GetUniversalAdditionalCameraData().renderPostProcessing,"Post-traitement désactivé sur le désert");

        // Peindre une cellule puis l'effacer doit recalculer le bord de la cellule voisine.
        var tile=AssetDatabase.LoadAssetAtPath<DesertTrailTile>(DesertEditor.Art+"/Tiles/Chemin.asset");
        var cell=new Vector3Int(3,-3,0); var right=cell+Vector3Int.right;
        Check(!modular.trail.HasTile(cell) && !modular.trail.HasTile(right),"Emplacement de peinture temporaire libre");
        modular.trail.SetTile(cell,tile); modular.trail.SetTile(right,tile); modular.trail.RefreshAllTiles();
        yield return null;
        Check(modular.trail.GetSprite(right)==tile.patches[2],"Peinture : bord droit raccordé automatiquement");
        modular.trail.SetTile(cell,null); modular.trail.RefreshAllTiles(); yield return null;
        Check(modular.trail.GetSprite(right)==tile.patches[0],"Effacement : voisin actualisé automatiquement");
        modular.trail.SetTile(right,null);

        var body=level.player.GetComponent<Rigidbody2D>();
        Check(level.CanStand(body.position),"Point de départ libre");
        float until=Time.unscaledTime+.8f;while(Time.unscaledTime<until)yield return null;
        ScreenCapture.CaptureScreenshot("Logs/desert-modular-landing.png");yield return null;yield return null;

        var tree=level.GetComponentsInChildren<ModularObstacle>().Where(o=>o.kind==ModularObstacle.Kind.Tree)
            .OrderBy(o=>Vector2.Distance(o.transform.position,new Vector2(20.2f,-17.5f))).First();
        var collider=tree.GetComponent<PolygonCollider2D>();
        var playerCollider=level.player.GetComponent<Collider2D>();
        var trunk=collider.bounds;var playerSize=playerCollider.bounds.extents;
        Check(collider.pathCount>0&&!collider.isTrigger,"Arbre : contour personnalisé solide présent");
        Vector2 approach=new Vector2(trunk.center.x,trunk.min.y-playerSize.y-.4f);
        Check(level.CanStand(approach),"Approche libre sous le contour actuel du tronc");
        Position(body,approach); Steer(Vector2.up);
        until=Time.unscaledTime+1.1f;while(Time.unscaledTime<until)yield return null;
        Steer(Vector2.zero);yield return null;
        float contact=Physics2D.Distance(playerCollider,collider).distance;
        Check(contact<.08f&&body.position.y<trunk.max.y,"Marche contre le contour actuel : arrêt au contact du tronc");
        Check(contact>=-.025f,"Aucune pénétration du collider du tronc");
        until=Time.unscaledTime+.5f;while(Time.unscaledTime<until)yield return null;
        ScreenCapture.CaptureScreenshot("Logs/desert-modular-trunk.png");yield return null;yield return null;

        Vector2 behind=default;
        float farSide=trunk.max.x+playerSize.x+.4f;
        bool corridor=false;
        // The level is editable: avoid a nearby rock instead of assuming old coordinates.
        for(int row=0;row<16&&!corridor;row++)
        {
            var start=new Vector2(trunk.min.x-playerSize.x-.4f,trunk.max.y+Mathf.Max(.25f,playerSize.y)+.3f+row*.15f);
            corridor=Enumerable.Range(0,21).All(i=>level.CanStand(Vector2.Lerp(start,new Vector2(farSide,start.y),i/20f)));
            if(corridor)behind=start;
        }
        Check(corridor,"Passage libre repéré derrière l'arbre parmi les décors actuels");
        Position(body,behind);Steer(Vector2.right);
        until=Time.unscaledTime+3;while(body.position.x<farSide&&Time.unscaledTime<until)yield return null;
        Steer(Vector2.zero);yield return null;
        Check(body.position.x>=farSide,"Traversée derrière le feuillage avec la physique du joueur");
        Position(body,new Vector2(trunk.center.x,behind.y));
        until=Time.unscaledTime+.6f;while(Time.unscaledTime<until)yield return null;
        ScreenCapture.CaptureScreenshot("Logs/desert-modular-canopy.png");yield return null;yield return null;

        Vector3 original=tree.transform.position;
        Vector2 blockedPoint=collider.ClosestPoint(trunk.center);
        Check(!level.CanStand(blockedPoint),"Empreinte du tronc bloquante");
        tree.transform.position+=Vector3.right*3; Physics2D.SyncTransforms();
        Check(level.CanStand(blockedPoint) && !level.CanStand(blockedPoint+Vector2.right*3),"Déplacer l'arbre déplace sa collision, sans rectangle invisible restant");
        tree.transform.position=original;Physics2D.SyncTransforms();

        var entrance=level.Entities.First(e=>e.typeId=="EntreeGrotte");
        Position(body,entrance.transform.position+Vector3.down*1.1f);
        Check(level.CanStand(body.position),"Entrée de grotte libre entre ses piliers");
        until=Time.unscaledTime+.6f;while(Time.unscaledTime<until)yield return null;
        ScreenCapture.CaptureScreenshot("Logs/desert-modular-cave.png");yield return null;yield return null;
        Check(runtimeError==null,"Validation du kit, des tuiles et des collisions terminée sans erreur Unity");
    }
}
