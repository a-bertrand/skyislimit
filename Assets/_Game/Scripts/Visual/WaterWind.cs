using UnityEngine;

/// <summary>Fait avancer les rides de l'eau sur la grille de pixels du monde.</summary>
[ExecuteAlways, DisallowMultipleComponent]
public sealed class WaterWind : MonoBehaviour
{
    public Renderer target;
    public TreeWindProfile profile;
    [Tooltip("Intensité locale des rides par rapport au vent partagé.")]
    [Range(0, 2)] public float strengthMultiplier = 1;

    private MaterialPropertyBlock block;
    private static readonly int Motion = Shader.PropertyToID("_WaterMotion");
    private static readonly int PixelsPerUnit = Shader.PropertyToID("_WaterPixelsPerUnit");

    private float Clock => Application.IsPlaying(gameObject) ? Time.time : 0;
    private void Reset() => target = GetComponent<Renderer>();
    private void OnEnable() => Apply(Clock);
    private void Update() => Apply(Clock);

    public void Apply(float clock)
    {
        if (!target) return;
        block ??= new MaterialPropertyBlock();
        target.GetPropertyBlock(block);
        Vector4 motion = Vector4.zero;
        if (profile)
        {
            int fps = profile.framesPerSecond;
            float pose = fps > 0 ? Mathf.Floor(clock * fps) / fps : clock;
            var direction = profile.Direction;
            motion = new Vector4(direction.x, direction.y, pose * profile.speed,
                profile.Pressure(pose) * strengthMultiplier);
        }
        block.SetVector(Motion, motion);
        block.SetFloat(PixelsPerUnit, profile ? Mathf.Max(1, profile.pixelsPerUnit) : 32);
        target.SetPropertyBlock(block);
    }

    private void OnDisable()
    {
        if (!target) return;
        block ??= new MaterialPropertyBlock();
        target.GetPropertyBlock(block);
        block.SetVector(Motion, Vector4.zero);
        target.SetPropertyBlock(block);
    }
}
