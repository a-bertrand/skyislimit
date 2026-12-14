using UnityEngine;

/// <summary>Anime uniquement l'image du feuillage. Aucun Transform ni Collider2D n'est déplacé.</summary>
[ExecuteAlways, DisallowMultipleComponent]
public sealed class TreeWind : MonoBehaviour
{
    public SpriteRenderer target;
    public TreeWindProfile profile;
    [Tooltip("Hauteur normalisée de la base immobile du tronc ou de la touffe.")]
    [Range(0, .9f)] public float foliageStart = .48f;
    [Range(0, 2)] public float strengthMultiplier = 1;
    [Tooltip("Décalage supplémentaire ; la position de chaque arbre décale déjà sa phase.")]
    public float phaseOffset;

    private MaterialPropertyBlock block;
    private static readonly int RectId = Shader.PropertyToID("_WindUVRect");
    private static readonly int MotionId = Shader.PropertyToID("_WindMotion");
    private static readonly int ShapeId = Shader.PropertyToID("_WindShape");
    private static readonly int DirectionId = Shader.PropertyToID("_WindDirection");

    public Vector2 WindVelocity => profile != null ? profile.Velocity(Application.isPlaying ? Time.time : 0) : Vector2.zero;

    private void OnEnable() => Apply(Application.isPlaying ? Time.time : 0);
    private void Update() => Apply(Application.isPlaying ? Time.time : 0);
    private void OnDisable()
    {
        if(target == null) return;
        if(block == null) block = new MaterialPropertyBlock();
        target.GetPropertyBlock(block); block.SetVector(MotionId, Vector4.zero); target.SetPropertyBlock(block);
    }

    public void Apply(float clock)
    {
        if(target == null || target.sprite == null) return;
        if(block == null) block = new MaterialPropertyBlock();
        target.GetPropertyBlock(block);
        var sprite = target.sprite; var rect = sprite.textureRect;
        block.SetVector(RectId, new Vector4(rect.x / sprite.texture.width, rect.y / sprite.texture.height,
            rect.width / sprite.texture.width, rect.height / sprite.texture.height));
        if(profile == null) block.SetVector(MotionId, Vector4.zero);
        else
        {
            float time = clock;
            if(profile.framesPerSecond > 0) time = Mathf.Floor(time * profile.framesPerSecond) / profile.framesPerSecond;
            float width = Mathf.Max(.01f, sprite.bounds.size.x * Mathf.Abs(target.transform.lossyScale.x));
            float pixels = width * Mathf.Max(1, profile.pixelsPerUnit);
            float heightPixels = Mathf.Max(.01f, sprite.bounds.size.y * Mathf.Abs(target.transform.lossyScale.y)) * Mathf.Max(1, profile.pixelsPerUnit);
            float phase = phaseOffset + transform.position.x * .73f + transform.position.y * .37f;
            Vector3 localFlow = target.transform.InverseTransformVector(profile.Direction);
            // XY : déplacement en UV par unité de vent. ZW : taille locale du quad d'herbe.
            block.SetVector(DirectionId, new Vector4(localFlow.x * (target.flipX ? -1 : 1) / sprite.bounds.size.x,
                localFlow.y * (target.flipY ? -1 : 1) / sprite.bounds.size.y, sprite.bounds.size.x, sprite.bounds.size.y));
            block.SetVector(MotionId, new Vector4(time * profile.speed, phase,
                profile.swayPixels * strengthMultiplier * profile.Pressure(clock) / Mathf.Max(1, profile.pixelsPerUnit), profile.flutter));
            block.SetVector(ShapeId, new Vector4(foliageStart, profile.gust, pixels, heightPixels));
        }
        target.SetPropertyBlock(block);
    }
}
