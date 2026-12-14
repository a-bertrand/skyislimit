using UnityEngine;

/// <summary>Comparaison visuelle des trois variantes dans la scène de démonstration.</summary>
public sealed class TreeWindShowcase : MonoBehaviour
{
    public TreeWind[] trees;
    private bool running = true;
    private GUIStyle title, label, button;
    private void OnGUI()
    {
        if(title==null)
        {
            var font=Resources.Load<Font>("Fonts/PixelifySans");
            title=new GUIStyle(GUI.skin.label){font=font,fontSize=28,alignment=TextAnchor.MiddleCenter};title.normal.textColor=new Color(1,.9f,.74f);
            label=new GUIStyle(title){fontSize=21};
            button=new GUIStyle(GUI.skin.button){font=font,fontSize=19};
        }
        float scale=Mathf.Min(Screen.width/960f,Screen.height/540f);
        var previous=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*scale)*.5f,(Screen.height-540*scale)*.5f,0),Quaternion.identity,Vector3.one*scale);
        GUI.Label(new Rect(0,35,960,40),"ARBRES XÉNO · VENT DU DÉSERT",title);
        for(int i=0;i<3;i++)GUI.Label(new Rect(120+i*220,360,280,34),new[]{"PARASOL","FOURCHU","ÉLANCÉ"}[i],label);
        if(GUI.Button(new Rect(340,443,280,38),running?"Mettre le vent à l'arrêt":"Relancer le vent",button))
        { running=!running;foreach(var tree in trees)if(tree!=null)tree.enabled=running; }
        GUI.matrix=previous;
    }
}
