using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Retrouve les coordonnées du canevas, indépendamment du pivot de chaque découpe.</summary>
public static class SpriteAssemblyUtility
{
    public static Sprite[] Sprites(Texture2D texture)
    {
        if(texture==null)return Array.Empty<Sprite>();
        string path=AssetDatabase.GetAssetPath(texture);
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null||importer.spriteImportMode!=SpriteImportMode.Multiple)return Array.Empty<Sprite>();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
    }

    public static SpriteAssembly Assemble(SpriteRenderer reference,IEnumerable<Sprite> selected)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Quitte Play pour assembler les sprites.");
        if(reference==null||reference.sprite==null||EditorUtility.IsPersistent(reference))
            throw new InvalidOperationException("Sélectionne un visuel dans une scène ou ouvre son prefab.");
        if(reference.drawMode!=SpriteDrawMode.Simple)throw new InvalidOperationException("Le visuel de référence doit utiliser Draw Mode : Simple.");
        var sprites=selected.Where(s=>s!=null).Distinct().ToArray();
        var texture=reference.sprite.texture;
        if(sprites.Length==0||sprites.Any(s=>s.texture!=texture)||sprites.Any(s=>!Sprites(texture).Contains(s)))
            throw new InvalidOperationException("Choisis des découpes Multiple appartenant à l'image du visuel.");
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Assembler depuis l'image");
        var assembly=reference.GetComponent<SpriteAssembly>();
        if(assembly==null)
        {
            assembly=Undo.AddComponent<SpriteAssembly>(reference.gameObject);
            assembly.reference=reference;assembly.texture=texture;
            assembly.originPixels=reference.sprite.rect.position+reference.sprite.pivot;
            assembly.pixelsPerUnit=reference.sprite.pixelsPerUnit;
            assembly.reflection=new Vector2(reference.flipX?-1:1,reference.flipY?-1:1);
        }
        Undo.RecordObject(assembly,"Configurer l'assemblage");
        var old=assembly.pieces;var pieces=new List<SpriteAssembly.Piece>();
        foreach(var sprite in sprites)
        {
            var piece=old.FirstOrDefault(p=>p.sprite==sprite&&p.renderer!=null);
            if(piece==null)
            {
                var go=new GameObject(sprite.name,typeof(SpriteRenderer));go.transform.SetParent(reference.transform,false);
                Undo.RegisterCreatedObjectUndo(go,"Créer le morceau");
                var renderer=go.GetComponent<SpriteRenderer>();renderer.sprite=sprite;
                renderer.sharedMaterial=reference.sharedMaterial;renderer.color=reference.color;
                renderer.sortingLayerID=reference.sortingLayerID;renderer.sortingOrder=reference.sortingOrder;
                renderer.spriteSortPoint=SpriteSortPoint.Pivot;
                piece=new SpriteAssembly.Piece{sprite=sprite,renderer=renderer};
                IndependentSort(piece,renderer.sortingOrder);
            }
            Position(assembly,piece);pieces.Add(piece);
        }
        foreach(var piece in old.Where(p=>!pieces.Contains(p)&&p.renderer!=null))
            Undo.DestroyObjectImmediate(piece.renderer.gameObject);
        assembly.pieces=pieces.ToArray();Undo.RecordObject(reference,"Masquer le visuel complet");reference.enabled=false;
        foreach(var piece in assembly.pieces)AssetDatabase.SaveAssetIfDirty(piece.canvasSprite);
        Record(assembly);Record(reference);Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(reference.gameObject.scene);return assembly;
    }

    public static void Position(SpriteAssembly assembly,SpriteAssembly.Piece piece)
    {
        if(piece.sprite==null||piece.renderer==null)return;
        Undo.RecordObject(assembly,"Recaler l'assemblage");
        var transform=piece.renderer.transform;Undo.RecordObject(transform,"Recaler le morceau");
        // Un pivot dans le canevas commun évite que PixelPerfect arrondisse chaque origine
        // séparément. Tous les SpriteRenderer restent exactement au même point du monde.
        transform.localPosition=Vector3.zero;
        transform.localRotation=Quaternion.identity;
        transform.localScale=Vector3.one;
        if(assembly.resources==null)
        {
            const string folder="Assets/_Game/Art/Assemblages";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/_Game/Art","Assemblages");
            assembly.resources=ScriptableObject.CreateInstance<LevelVisualResources>();assembly.resources.name=assembly.texture.name+" · assemblage";
            AssetDatabase.CreateAsset(assembly.resources,AssetDatabase.GenerateUniqueAssetPath(folder+"/"+assembly.texture.name+".asset"));
        }
        var original=piece.sprite;Vector2 pivot=assembly.originPixels-original.rect.position;
        var generated=Sprite.Create(assembly.texture,original.rect,new Vector2(pivot.x/original.rect.width,pivot.y/original.rect.height),assembly.pixelsPerUnit,0,SpriteMeshType.FullRect);
        generated.name=original.name+" · canevas";
        // Conserver un éventuel contour visuel personnalisé de la découpe.
        var vertices=original.vertices.Select(v=>(v*original.pixelsPerUnit+original.pivot-pivot)/assembly.pixelsPerUnit).ToArray();
        generated.OverrideGeometry(vertices,original.triangles);
        if(piece.canvasSprite==null)
        {piece.canvasSprite=generated;AssetDatabase.AddObjectToAsset(generated,assembly.resources);}
        else
        {
            Undo.RegisterCompleteObjectUndo(piece.canvasSprite,"Recaler le pivot commun");
            EditorUtility.CopySerialized(generated,piece.canvasSprite);Object.DestroyImmediate(generated);
            EditorUtility.SetDirty(piece.canvasSprite);
        }
        Undo.RecordObject(piece.renderer,"Recaler le sprite");
        piece.renderer.sprite=piece.canvasSprite;piece.renderer.flipX=assembly.reflection.x<0;piece.renderer.flipY=assembly.reflection.y<0;
        Record(transform);Record(piece.renderer);Record(assembly);
    }

    public static void Realign(SpriteAssembly assembly)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Recaler depuis l'image");
        foreach(var piece in assembly.pieces)Position(assembly,piece);
        foreach(var piece in assembly.pieces)if(piece.canvasSprite!=null)AssetDatabase.SaveAssetIfDirty(piece.canvasSprite);
        EditorSceneManager.MarkSceneDirty(assembly.gameObject.scene);
    }

    public static void IndependentSort(SpriteAssembly.Piece piece,int order)
    {
        var group=piece.renderer.GetComponent<SortingGroup>();
        if(group==null)group=Undo.AddComponent<SortingGroup>(piece.renderer.gameObject);
        Undo.RecordObject(group,"Régler le tri du morceau");group.sortAtRoot=true;
        group.sortingLayerID=piece.renderer.sortingLayerID;group.sortingOrder=order;
        Record(group);
    }
    private static void Record(Object target)
    {
        EditorUtility.SetDirty(target);
        if(PrefabUtility.IsPartOfPrefabInstance(target))PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}

public sealed class SpriteAssemblyWindow : EditorWindow
{
    private SpriteRenderer reference;
    private Texture2D texture;
    private Sprite[] sprites=Array.Empty<Sprite>();
    private HashSet<Sprite> selected=new HashSet<Sprite>();
    private Vector2 scroll;
    private string error;
    [MenuItem("Tools/RPG/Sprites/Assembler depuis l'image")]
    public static void Open()
    {
        var window=GetWindow<SpriteAssemblyWindow>("Assembler l'image");window.minSize=new Vector2(440,340);
        var go=Selection.activeGameObject;
        if(go!=null)
        {
            var assembly=go.GetComponentInParent<SpriteAssembly>();
            if(assembly==null)assembly=go.GetComponentInChildren<SpriteAssembly>(true);
            var reference=go.GetComponent<SpriteRenderer>();if(reference==null)reference=go.GetComponentInChildren<SpriteRenderer>(true);
            window.SetReference(assembly!=null?assembly.reference:reference);
        }
    }
    [MenuItem("CONTEXT/SpriteRenderer/Assembler depuis l'image")]
    private static void Context(MenuCommand command)
    {var window=GetWindow<SpriteAssemblyWindow>("Assembler l'image");window.SetReference((SpriteRenderer)command.context);}
    public void SetReference(SpriteRenderer value)
    {
        reference=value;texture=value!=null&&value.sprite!=null?value.sprite.texture:null;
        sprites=SpriteAssemblyUtility.Sprites(texture);
        var assembly=value!=null?value.GetComponent<SpriteAssembly>():null;
        selected=new HashSet<Sprite>(assembly!=null?assembly.pieces.Select(p=>p.sprite):sprites);error=null;
    }
    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Sélectionne le visuel complet déjà placé. Les morceaux retrouvent leur position dans l'image et héritent de son échelle. Les collisions restent en place.",MessageType.Info);
        var next=(SpriteRenderer)EditorGUILayout.ObjectField("Visuel de référence",reference,typeof(SpriteRenderer),true);
        if(next!=reference)SetReference(next);
        using(new EditorGUI.DisabledScope(true))EditorGUILayout.ObjectField("Image commune",texture,typeof(Texture2D),false);
        if(reference==null)return;
        if(sprites.Length==0){EditorGUILayout.HelpBox("Cette image doit être importée en Sprite Mode : Multiple et contenir des découpes enregistrées.",MessageType.Warning);return;}
        scroll=EditorGUILayout.BeginScrollView(scroll);
        foreach(var sprite in sprites)
        {
            EditorGUILayout.BeginHorizontal();bool active=EditorGUILayout.Toggle(selected.Contains(sprite),GUILayout.Width(20));
            if(active)selected.Add(sprite);else selected.Remove(sprite);
            EditorGUILayout.ObjectField(sprite,typeof(Sprite),false);
            EditorGUILayout.LabelField((int)sprite.rect.width+" × "+(int)sprite.rect.height,GUILayout.Width(85));EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.HelpBox("Chaque morceau conserve son SpriteRenderer. Après assemblage, règle son affichage dans le composant Assemblage. Recaler conserve les matériaux, les colliders et les réglages de tri.",MessageType.None);
        if(error!=null)EditorGUILayout.HelpBox(error,MessageType.Error);
        using(new EditorGUI.DisabledScope(selected.Count==0||EditorApplication.isPlayingOrWillChangePlaymode))
            if(GUILayout.Button("Assembler / mettre à jour",GUILayout.Height(32)))
                try{var assembly=SpriteAssemblyUtility.Assemble(reference,selected);Selection.activeGameObject=assembly.gameObject;Close();}
                catch(Exception e){error=e.Message;}
    }
}

[CustomEditor(typeof(SpriteAssembly))]
public sealed class SpriteAssemblyInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var assembly=(SpriteAssembly)target;
        EditorGUILayout.HelpBox("Les positions viennent de l'image source. Pour changer la taille de l'objet complet, règle le Scale de sa racine (Navette).",MessageType.Info);
        using(new EditorGUI.DisabledScope(true))EditorGUILayout.ObjectField("Image",assembly.texture,typeof(Texture2D),false);
        foreach(var piece in assembly.pieces)
        {
            if(piece.renderer==null)continue;
            EditorGUILayout.BeginHorizontal();EditorGUILayout.LabelField(piece.sprite!=null?piece.sprite.name:"Sprite manquant");
            var group=piece.renderer.GetComponent<SortingGroup>();int current=group!=null&&group.sortAtRoot?group.sortingOrder:piece.renderer.sortingOrder;
            int value=EditorGUILayout.IntField(current,GUILayout.Width(55));
            if(value!=current)SpriteAssemblyUtility.IndependentSort(piece,value);
            if(GUILayout.Button("Sélectionner",GUILayout.Width(95)))Selection.activeGameObject=piece.renderer.gameObject;
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.LabelField("Ordre : −50 = sous le personnage ; 0 = tri normal ; 10 = au-dessus.",EditorStyles.wordWrappedMiniLabel);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if(GUILayout.Button("Recaler les morceaux depuis l'image"))SpriteAssemblyUtility.Realign(assembly);
            if(GUILayout.Button("Choisir les découpes…")){var window=GetWindow();window.SetReference(assembly.reference);}
        }
    }
    private static SpriteAssemblyWindow GetWindow()=>EditorWindow.GetWindow<SpriteAssemblyWindow>("Assembler l'image");
}
