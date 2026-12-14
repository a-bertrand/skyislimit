using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Contrôles en jeu : vrai déplacement, rendu, vent commun, pause et surfaces.</summary>
[InitializeOnLoad]
public static class DesertWeatherChecks
{
    private const string Running="DesertWeatherChecks.Running";
    private const string DirectoryPath="output/desert-weather/";
    private const string Report=DirectoryPath+"verification.txt";
    private static readonly List<string> lines=new List<string>();
    private static readonly Stack<IEnumerator> routines=new Stack<IEnumerator>();
    private static Gamepad driver;
    private static bool previousBackground;
    private static int lastFrame;
    private static double deadline;
    private static string error,profileBefore;

    static DesertWeatherChecks()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Running,false))
            {
                lines.Clear();routines.Clear();error=null;lastFrame=-1;deadline=EditorApplication.timeSinceStartup+120;
                previousBackground=Application.runInBackground;Application.runInBackground=true;EditorApplication.isPaused=false;
                driver=InputSystem.AddDevice<Gamepad>();profileBefore=File.ReadAllText(DesertEditor.WindProfilePath);
                Application.logMessageReceived+=Observe;routines.Push(Run());EditorApplication.update+=Tick;
            }
            if(state==PlayModeStateChange.ExitingPlayMode && SessionState.GetBool(Running,false))
            {lines.Add("FAIL Vérification interrompue.");Finish(false);}
        };
    }
    [MenuItem("Tools/RPG/Vérifications/Vent et empreintes")]
    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Quitter Play avant le contrôle.");
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=DesertEditor.PreviewPath)
            DesertEditor.OpenPreview();
        Directory.CreateDirectory(DirectoryPath);
        File.WriteAllText(Report,"RUNNING\n");SessionState.SetBool(Running,true);EditorApplication.EnterPlaymode();
    }
    private static void Observe(string message,string stack,LogType type)
    {if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)error=message+"\n"+stack;}
    private static void Check(bool value,string message)
    {if(!value)throw new Exception(message);lines.Add("PASS "+message);File.AppendAllText(Report,"PASS "+message+"\n");}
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
        if(driver!=null&&driver.added)InputSystem.RemoveDevice(driver);driver=null;
        Application.runInBackground=previousBackground;Time.timeScale=1;routines.Clear();File.WriteAllLines(Report,lines);
        if(exit)EditorApplication.ExitPlaymode();
    }
    private static IEnumerator Wait(float seconds)
    {float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)yield return null;}
    private static IEnumerator Capture(string key)
    {
        string path=DirectoryPath+key+".png";DateTime before=DateTime.UtcNow;
        ScreenCapture.CaptureScreenshot(path);yield return null;yield return null;
        while(!File.Exists(path)||File.GetLastWriteTimeUtc(path)<before)yield return null;
    }
    private static void Steer(Vector2 value)=>InputSystem.QueueStateEvent(driver,new GamepadState{leftStick=value});
    private static void Position(Rigidbody2D body,Vector2 point)
    {Steer(Vector2.zero);body.linearVelocity=Vector2.zero;body.position=point;body.transform.position=point;Physics2D.SyncTransforms();}
    private static IEnumerator Walk(Rigidbody2D body,float targetX)
    {
        float until=Time.realtimeSinceStartup+5;
        Steer(Vector2.right);
        while(body.position.x<targetX && Time.realtimeSinceStartup<until)yield return null;
        Steer(Vector2.zero);yield return Wait(.15f);
        Check(body.position.x>=targetX-.08f,"Déplacement réel du personnage jusqu'à "+targetX);
    }
    private static float Wear(MeshRenderer renderer)
    {var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);return block.GetFloat("_Wear");}
    private static ParticleSystem.Particle[] Particles(ParticleSystem ps)
    {var buffer=new ParticleSystem.Particle[ps.particleCount];ps.GetParticles(buffer);return buffer;}
    private static float FoliageCenter(string key,Camera camera,Bounds bounds)
    {
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try
        {
            texture.LoadImage(File.ReadAllBytes(DirectoryPath+key+".png"));var pixels=texture.GetPixels32();
            var min=camera.WorldToScreenPoint(new Vector3(bounds.min.x,bounds.min.y+bounds.size.y*.55f,0));
            var max=camera.WorldToScreenPoint(bounds.max);float sum=0;int count=0;
            for(int y=Mathf.Max(0,Mathf.CeilToInt(min.y));y<Mathf.Min(texture.height,Mathf.FloorToInt(max.y));y++)
                for(int x=Mathf.Max(0,Mathf.CeilToInt(min.x));x<Mathf.Min(texture.width,Mathf.FloorToInt(max.x));x++)
                {var c=pixels[y*texture.width+x];if(c.g>c.r+8 && c.b>c.r*.95f && c.g>45){sum+=x;count++;}}
            if(count<30)throw new Exception("Feuillage non identifiable dans la capture "+key);
            return sum/count;
        }
        finally{Object.DestroyImmediate(texture);}
    }
    private static IEnumerator Run()
    {
        yield return Wait(.7f);
        var level=Object.FindAnyObjectByType<WorldLevel>();
        Check(level!=null&&level.GetComponent<DesertPlayground>()!=null&&level.identifier=="Asterion","Désert chargé sans erreur");
        var effects=level.GetComponentInChildren<DesertWindEffects>();var trail=level.GetComponent<FootstepTrail>();
        var trees=level.GetComponentsInChildren<TreeWind>();
        Check(effects!=null&&trail!=null&&trees.Length==5,"Sable, empreintes et cinq arbres présents dans le niveau");
        Check(trees.All(t=>t.profile==effects.profile)&&trail.wind==effects.profile,"Un seul profil partagé entre les trois effets");
        string geometry=string.Join("\n",level.GetComponentsInChildren<ModularObstacle>().Select(o=>DesertEditor.Geometry(o.gameObject)));
        string baseGeometry=DesertEditor.Geometry(AssetDatabase.LoadAssetAtPath<GameObject>(DesertEditor.TreeBasePath));
        Check(EditorUtility.IsPersistent(trail.footprintPrefab)&&trail.footprintPrefab.GetComponent<Collider2D>()==null,"Empreinte réutilisable, persistante et sans collision");
        foreach(var path in new[]{DesertEditor.EffectsArt+"/DriftingSand.shader",DesertEditor.EffectsArt+"/Footprint.shader",DesertEditor.TreeArt+"/TreeWind.shader"})
        {var shader=AssetDatabase.LoadAssetAtPath<Shader>(path);Check(shader!=null&&!ShaderUtil.ShaderHasError(shader),"Shader compilé : "+Path.GetFileName(path));}
        // Muter uniquement une copie en mémoire, jamais le profil de production.
        var original=effects.profile;var profile=Object.Instantiate(original);
        effects.profile=profile;trail.wind=profile;foreach(var tree in trees)tree.profile=profile;
        profile.direction=new Vector2(1,.18f);yield return Wait(.6f);
        foreach(var ps in new[]{effects.grains,effects.wisps})
        {
            var particles=Particles(ps);
            Check(particles.Length>5&&particles.All(p=>Vector2.Dot(((Vector2)p.totalVelocity).normalized,profile.Direction)>.99f),ps.name+" : déplacement réel dans le sens du vent");
        }
        float first=effects.CurrentVelocity.magnitude;yield return Wait(1.2f);
        Check(Mathf.Abs(effects.CurrentVelocity.magnitude-first)>.01f&&trees.All(t=>(t.WindVelocity-effects.CurrentVelocity).sqrMagnitude<.001f),"Rafales variables et synchronisées entre arbres et sable");
        profile.direction=new Vector2(-1,.18f);yield return Wait(.3f);
        Check(Particles(effects.grains).All(p=>p.totalVelocity.x<0)&&effects.CurrentVelocity.x<0,"Inverser le vent inverse le sable déjà en mouvement");
        profile.direction=original.direction;

        var body=level.player.GetComponent<Rigidbody2D>();var start=new Vector2(6,-18.5f);
        Check(level.CanStand(start)&&level.CanStand(new Vector2(11.8f,start.y)),"Couloir de marche libre sur le sable");
        Position(body,start);yield return Wait(.25f);int countBefore=trail.TotalEmitted;
        yield return Walk(body,11.8f);
        Check(trail.TotalEmitted-countBefore>=12,"La marche produit des empreintes selon la distance parcourue");
        var marks=trail.transform.Find("Empreintes temporaires").GetComponentsInChildren<MeshRenderer>().OrderBy(m=>m.transform.position.x).ToArray();
        Check(marks.Length>=12&&marks.All(m=>trail.CanMark(m.transform.position)),"Toutes les traces sont sur un sol autorisé");
        Check(marks.Zip(marks.Skip(1),(a,b)=>(a.transform.position.y-start.y)*(b.transform.position.y-start.y)<0).All(v=>v),"Alternance visible des pieds gauche et droit");
        yield return Capture("empreintes");int stoppedCount=trail.TotalEmitted;yield return Wait(.4f);
        Check(trail.TotalEmitted==stoppedCount,"Aucune empreinte ajoutée à l'arrêt");

        // Une direction opposée doit déplacer réellement les pixels du haut de l'arbre.
        Time.timeScale=0;yield return Wait(.15f);
        yield return Capture("traces-visibles");
        foreach(var mark in marks)mark.enabled=false;
        yield return null;yield return Capture("sans-traces");
        foreach(var mark in marks)mark.enabled=true;
        int tracePixels=marks.Sum(m=>ImageDifference("traces-visibles","sans-traces",m.bounds,level.levelCamera));
        Check(tracePixels>100,"Empreintes effectivement visibles dans le rendu ("+tracePixels+" pixels)");
        var treeInView=trees.OrderBy(t=>Vector2.Distance(t.transform.position,new Vector2(12.2f,-15.7f))).First();
        profile.strength=0;yield return Wait(.1f);yield return Capture("calme");
        profile.strength=1;profile.direction=Vector2.right;yield return Wait(.1f);yield return Capture("vent-droite");
        profile.direction=Vector2.left;yield return Wait(.1f);yield return Capture("vent-gauche");
        float calm=FoliageCenter("calme",level.levelCamera,treeInView.target.bounds);
        float east=FoliageCenter("vent-droite",level.levelCamera,treeInView.target.bounds);
        float west=FoliageCenter("vent-gauche",level.levelCamera,treeInView.target.bounds);
        Check(east>calm+.4f&&west<calm-.4f,"Feuillage rendu dans le sens du vent : calme="+calm.ToString("F2")+", droite="+east.ToString("F2")+", gauche="+west.ToString("F2"));
        profile.direction=original.direction;yield return Wait(.1f);
        var pausedParticles=Particles(effects.grains);float pausedWear=Wear(marks[0]);
        yield return Wait(.4f);var stillParticles=Particles(effects.grains);
        Check(pausedParticles.Length==stillParticles.Length&&pausedParticles.Zip(stillParticles,(a,b)=>a.position==b.position&&a.remainingLifetime==b.remainingLifetime).All(v=>v)&&Wear(marks[0])==pausedWear,"Pause : sable immobile et empreintes conservées");
        Time.timeScale=1;

        var pad=trail.ground.landingPad;Vector2 padStart=Vector2.zero;bool found=false;
        foreach(var cell in pad.cellBounds.allPositionsWithin)
        {
            var point=(Vector2)pad.GetCellCenterWorld(cell);
            if(Enumerable.Range(0,9).All(i=>pad.HasTile(pad.WorldToCell(point+Vector2.right*i*.2f))&&level.CanStand(point+Vector2.right*i*.2f)))
            {padStart=point;found=true;break;}
        }
        Check(found&&!trail.CanMark(padStart),"Dalles identifiées comme surface sans empreintes");
        Position(body,padStart);yield return Wait(.2f);stoppedCount=trail.TotalEmitted;
        yield return Walk(body,padStart.x+1.4f);
        Check(trail.TotalEmitted==stoppedCount,"Marcher sur les dalles ne laisse aucune trace de sable");
        var destination=new Vector2(18,-18.7f);Check(level.CanStand(destination),"Destination de téléportation libre");
        Position(body,destination);yield return Wait(.2f);
        Check(trail.TotalEmitted==stoppedCount,"Téléportation : aucune ligne artificielle d'empreintes");
        profile.strength=2;profile.footprintErosion=.3f;yield return Wait(4);
        Check(trail.ActiveCount==0,"Les traces disparaissent sous l'érosion du vent");
        effects.enabled=false;yield return null;
        Check(effects.grains.particleCount==0&&effects.wisps.particleCount==0,"Désactiver l'effet vide les particules");
        effects.enabled=true;yield return Wait(.4f);
        Check(effects.grains.isPlaying&&effects.grains.particleCount>0,"Réactiver l'effet relance le sable");
        Check(geometry==string.Join("\n",level.GetComponentsInChildren<ModularObstacle>().Select(o=>DesertEditor.Geometry(o.gameObject))),"Animation : positions et colliders des décors inchangés");
        Check(File.ReadAllText(DesertEditor.WindProfilePath)==profileBefore,"Profil enregistré inchangé après les tests");
        Check(DesertEditor.Geometry(AssetDatabase.LoadAssetAtPath<GameObject>(DesertEditor.TreeBasePath))==baseGeometry,"Collision personnalisée du modèle inchangée après les effets");
        effects.profile=original;trail.wind=original;foreach(var tree in trees)tree.profile=original;Object.Destroy(profile);
        yield return CheckCliff(level);
        Check(error==null,"Vérification terminée sans erreur Unity");
    }

    private static int ImageDifference(string first,string second,Bounds bounds,Camera camera)
    {
        var a=new Texture2D(2,2);var b=new Texture2D(2,2);
        try
        {
            a.LoadImage(File.ReadAllBytes(DirectoryPath+first+".png"));b.LoadImage(File.ReadAllBytes(DirectoryPath+second+".png"));
            var ca=a.GetPixels32();var cb=b.GetPixels32();var min=camera.WorldToScreenPoint(bounds.min);var max=camera.WorldToScreenPoint(bounds.max);int count=0;
            for(int y=Mathf.Max(0,Mathf.CeilToInt(min.y));y<Mathf.Min(a.height,Mathf.FloorToInt(max.y));y++)
                for(int x=Mathf.Max(0,Mathf.CeilToInt(min.x));x<Mathf.Min(a.width,Mathf.FloorToInt(max.x));x++)
                    if(!ca[y*a.width+x].Equals(cb[y*a.width+x]))count++;
            return count;
        }
        finally{Object.DestroyImmediate(a);Object.DestroyImmediate(b);}
    }
    private static IEnumerator CheckCliff(WorldLevel level)
    {
        // Même prefab et même joueur, isolés uniquement en mémoire pour comparer les rendus.
        Time.timeScale=0;level.GetComponentInChildren<DesertWindEffects>().enabled=false;level.GetComponent<FootstepTrail>().enabled=false;
        var cliff=level.GetComponentsInChildren<ModularObstacle>().First(o=>o.body.sprite.name=="FalaiseLarge");
        foreach(var obstacle in level.GetComponentsInChildren<ModularObstacle>())if(obstacle!=cliff)obstacle.gameObject.SetActive(false);
        foreach(var entity in level.Entities.ToArray())entity.gameObject.SetActive(false);
        cliff.gameObject.SetActive(true);cliff.transform.position=new Vector3(14,-12,0);cliff.transform.localScale=Vector3.one;
        level.levelCamera.GetComponent<CameraFollow>().enabled=false;level.levelCamera.transform.position=new Vector3(14,-10,-10);
        var anchor=cliff.transform.Find(CliffSortingEditor.AnchorName);
        Check(anchor!=null&&anchor.localPosition.y>.4f,"Falaise : point de tri à l'intérieur de l'emprise au sol");
        var group=level.player.GetComponent<SortingGroup>();var body=level.player.GetComponent<Rigidbody2D>();
        var playerImage=level.player.GetComponentsInChildren<SpriteRenderer>().First(r=>r.enabled&&r.sortingOrder==0&&r.gameObject.activeInHierarchy);
        Vector2 front=(Vector2)cliff.transform.position+new Vector2(2.35f,.05f);
        Position(body,front);yield return null;
        Check(level.CanStand(front),"Joueur devant le côté droit de la falaise, hors collision");
        yield return Capture("falaise-devant");
        group.sortingOrder=20;yield return null;yield return Capture("falaise-reference-devant");group.sortingOrder=0;
        Check(ImageDifference("falaise-devant","falaise-reference-devant",playerImage.bounds,level.levelCamera)==0,"Rendu devant : personnage intégralement visible malgré le bord remontant");
        var children=anchor.Cast<Transform>().ToArray();var positions=children.Select(c=>c.position).ToArray();var saved=anchor.localPosition;
        anchor.localPosition=Vector3.zero;for(int i=0;i<children.Length;i++)children[i].position=positions[i];
        yield return null;yield return Capture("falaise-ancien-tri");
        Check(ImageDifference("falaise-ancien-tri","falaise-devant",playerImage.bounds,level.levelCamera)>100,"Ancien tri reproduit : le corps était masqué à tort");
        anchor.localPosition=saved;for(int i=0;i<children.Length;i++)children[i].position=positions[i];
        Vector2 behind=(Vector2)cliff.transform.position+new Vector2(0,1.8f);Position(body,behind);yield return null;
        Check(level.CanStand(behind),"Joueur derrière la falaise, hors collision");
        yield return Capture("falaise-derriere");group.sortingOrder=20;yield return null;yield return Capture("falaise-reference-derriere");
        Check(ImageDifference("falaise-derriere","falaise-reference-derriere",playerImage.bounds,level.levelCamera)>100,"Rendu derrière : la falaise masque correctement la partie basse du personnage");
        group.sortingOrder=0;Time.timeScale=1;
    }
}
