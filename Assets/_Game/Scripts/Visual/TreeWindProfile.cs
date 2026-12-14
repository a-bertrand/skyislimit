using UnityEngine;

/// <summary>Direction et rafales communes aux arbres, au sable et à l'érosion des traces.</summary>
[CreateAssetMenu(menuName = "RPG/Vent de l'environnement")]
public sealed class TreeWindProfile : ScriptableObject
{
    [Header("Vent commun")]
    [Tooltip("Direction vers laquelle souffle le vent : X = droite, Y = haut de la carte.")]
    public Vector2 direction = new Vector2(1, .18f);
    [Range(0, 3)] public float strength = 1;
    [Tooltip("Vitesse du sable, en unités Unity par seconde, à force 1.")]
    [Min(0)] public float sandSpeed = 2.2f;
    [Range(0, 2)] public float sandDensity = 1;
    [Tooltip("Érosion supplémentaire des empreintes par seconde à force 1.")]
    [Range(0, .15f)] public float footprintErosion = .035f;
    [Header("Mouvement du feuillage")]
    [Tooltip("Déplacement maximal de base, en pixels de la caméra.")]
    [Range(0, 8)] public float swayPixels = 2.5f;
    [Range(.1f, 3)] public float speed = .9f;
    [Tooltip("Variation lente de la force du vent.")]
    [Range(0, 1)] public float gust = .45f;
    [Tooltip("Petit frémissement superposé au balancement principal.")]
    [Range(0, 1)] public float flutter = .22f;
    [Header("Pixel art")]
    [Min(1)] public int pixelsPerUnit = 32;
    [Tooltip("0 pour un mouvement continu ; 12 pour des poses discrètes.")]
    [Range(0, 30)] public int framesPerSecond = 12;

    public Vector2 Direction => direction.sqrMagnitude > .0001f ? direction.normalized : Vector2.zero;

    // Une seule enveloppe temporelle : aucune phase propre à l'arbre ne change les rafales.
    public float Pressure(float time)
    {
        if(direction.sqrMagnitude < .0001f) return 0;
        float t = time * Mathf.Max(.01f, speed);
        float pulse = .65f * Mathf.Sin(t * .73f) + .35f * Mathf.Sin(t * 1.31f + .8f);
        return Mathf.Max(0, strength) * (1 + Mathf.Clamp01(gust) * pulse);
    }

    public Vector2 Velocity(float time) => Direction * (Mathf.Max(0, sandSpeed) * Pressure(time));
}
