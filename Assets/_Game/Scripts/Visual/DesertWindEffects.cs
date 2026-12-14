using UnityEngine;

/// <summary>Sable transporté par le même profil et la même horloge que le feuillage.</summary>
[DisallowMultipleComponent]
public sealed class DesertWindEffects : MonoBehaviour
{
    public TreeWindProfile profile;
    public ParticleSystem grains;
    public ParticleSystem wisps;
    [Min(0)] public float grainRate = 28;
    [Min(0)] public float wispRate = 7;
    public Vector2 CurrentVelocity { get; private set; }

    private void OnEnable()
    {
        UpdateWind();
        if(grains != null) grains.Play();
        if(wisps != null) wisps.Play();
    }
    private void Update() => UpdateWind();
    private void UpdateWind()
    {
        CurrentVelocity = profile != null ? profile.Velocity(Time.time) : Vector2.zero;
        float amount = profile != null ? profile.Pressure(Time.time) * profile.sandDensity : 0;
        Apply(grains, grainRate * amount); Apply(wisps, wispRate * amount);
    }
    private void Apply(ParticleSystem particles, float rate)
    {
        if(particles == null) return;
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = CurrentVelocity.x; velocity.y = CurrentVelocity.y; velocity.z = 0;
        var emission = particles.emission; emission.rateOverTime = rate;
    }
    private void OnDisable()
    {
        if(grains != null) grains.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if(wisps != null) wisps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
