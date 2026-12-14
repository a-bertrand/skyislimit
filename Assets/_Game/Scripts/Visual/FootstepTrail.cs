using UnityEngine;

/// <summary>Empreintes alternées, déposées selon la distance réellement parcourue sur le sable.</summary>
[DisallowMultipleComponent]
public sealed class FootstepTrail : MonoBehaviour
{
    public Rigidbody2D walker;
    public ModularDesert ground;
    public WorldLevel level;
    public TreeWindProfile wind;
    public GameObject footprintPrefab;
    [Min(.15f)] public float stride = .38f;
    [Min(0)] public float footSeparation = .18f;
    [Min(1)] public float lifetime = 30;
    [Range(16, 256)] public int capacity = 128;
    public int TotalEmitted { get; private set; }
    public int ActiveCount { get; private set; }

    private sealed class Mark
    {
        public Transform transform;
        public MeshRenderer renderer;
        public float age, erosion;
        public bool active;
    }
    private Mark[] marks;
    private int cursor;
    private Transform container;
    private MaterialPropertyBlock block;
    private bool tracking, left;
    private Vector2 previous;
    private float distance;
    private static readonly int AgeId = Shader.PropertyToID("_Wear");
    private static readonly int FlowId = Shader.PropertyToID("_Flow");

    private void Awake()
    {
        marks = new Mark[Mathf.Max(1,capacity)];block = new MaterialPropertyBlock();
        container = new GameObject("Empreintes temporaires").transform;
        container.SetParent(transform, false);
    }

    public bool CanMark(Vector2 point)
    {
        if(ground == null || ground.sand == null || ground.landingPad == null) return false;
        if(ground.landingPad.HasTile(ground.landingPad.WorldToCell(point))) return false;
        bool soil = ground.sand.HasTile(ground.sand.WorldToCell(point)) ||
            ground.trail != null && ground.trail.HasTile(ground.trail.WorldToCell(point));
        return soil && (level == null || level.CanStand(point,.035f));
    }

    private void LateUpdate()
    {
        if(Time.deltaTime <= 0 || marks == null) return;
        AgeMarks();
        if(walker == null) return;
        Vector2 position = walker.position;
        if(!tracking)
        { previous = position; tracking = true; distance = 0; return; }
        Vector2 delta = position - previous;
        float length = delta.magnitude;
        // Retour de combat ou déplacement dans l'éditeur : aucune ligne de fausses traces.
        if(length > 1.25f) { previous = position; distance = 0; return; }
        if(length > .0001f)
        {
            Vector2 heading = delta / length;
            float walked = 0;
            while(distance + length - walked >= stride)
            {
                walked += Mathf.Max(.001f,stride - distance);
                left = !left;
                Vector2 side = new Vector2(-heading.y,heading.x) * (footSeparation * (left ? .5f : -.5f));
                Vector2 stamp = previous + heading * walked + side;
                if(CanMark(stamp) && CanMark(stamp+heading*.12f) && CanMark(stamp-heading*.12f)) Emit(stamp,heading,left);
                distance = 0;
            }
            distance += length - walked;
        }
        previous = position;
    }

    private void Emit(Vector2 position,Vector2 heading,bool leftFoot)
    {
        if(footprintPrefab == null) return;
        var mark = marks[cursor];
        if(mark == null)
        {
            var instance = Instantiate(footprintPrefab,container);
            mark = new Mark { transform=instance.transform,renderer=instance.GetComponent<MeshRenderer>() };
            marks[cursor] = mark;
        }
        cursor = (cursor+1)%marks.Length;
        mark.age=0;mark.erosion=0;mark.active=true;mark.transform.gameObject.SetActive(true);
        mark.transform.position = position;
        mark.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(heading.y,heading.x)*Mathf.Rad2Deg-90);
        mark.transform.localScale = new Vector3(leftFoot?1:-1,1,1);
        Apply(mark);TotalEmitted++;
    }

    private void AgeMarks()
    {
        ActiveCount=0;
        float abrasion = wind != null ? wind.Pressure(Time.time) * wind.footprintErosion : 0;
        foreach(var mark in marks)
        {
            if(mark == null || !mark.active) continue;
            mark.age += Time.deltaTime;mark.erosion += abrasion * Time.deltaTime;
            if(mark.age/Mathf.Max(1,lifetime)+mark.erosion >= 1)
            { mark.active=false;mark.transform.gameObject.SetActive(false);continue; }
            ActiveCount++;Apply(mark);
        }
    }
    private void Apply(Mark mark)
    {
        block.Clear();block.SetFloat(AgeId,Mathf.Clamp01(mark.age/Mathf.Max(1,lifetime)+mark.erosion));
        Vector3 flow = wind != null && wind.Pressure(Time.time) > .001f ? mark.transform.InverseTransformVector(wind.Direction) : Vector3.zero;
        block.SetVector(FlowId,new Vector4(flow.x,flow.y,0,0));mark.renderer.SetPropertyBlock(block);
    }
    private void OnDisable()
    {
        tracking=false;distance=0;
        if(marks==null)return;
        foreach(var mark in marks)if(mark!=null){mark.active=false;mark.transform.gameObject.SetActive(false);}
        ActiveCount=0;
    }
}
