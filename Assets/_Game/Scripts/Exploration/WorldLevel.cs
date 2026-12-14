using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Niveau composé d'objets Unity ; leurs Transform et Collider2D sont la source de vérité.</summary>
[DisallowMultipleComponent]
public sealed class WorldLevel : MonoBehaviour
{
    public string identifier;
    [SerializeField, HideInInspector] private string persistentId;
    public Rect bounds;
    [Tooltip("Un milieu irrespirable consomme la batterie de la combinaison, puis l'oxygène de secours.")]
    public bool breathable = true;
    public PlayerMovement player;
    public Camera levelCamera;
    public Rect Bounds => bounds;
    public string Id => persistentId;
    public IEnumerable<WorldEntity> Entities => GetComponentsInChildren<WorldEntity>(true);
    public WorldEntity Spawn => Entities.Single(e => e.typeId == "PlayerSpawn");
    public Vector3 Position(WorldEntity entity) => entity.transform.position;
    public string EncounterId(WorldEntity entity) => persistentId + "/" + entity.Id;
    public void SetIdentity(string name, string id) { identifier = name; persistentId = id; }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(persistentId)) throw new InvalidOperationException("Identité du niveau absente.");
        if (bounds.width <= 0 || bounds.height <= 0) throw new InvalidOperationException(identifier + " : limites invalides.");
        if (player == null || levelCamera == null) throw new InvalidOperationException(identifier + " : joueur ou caméra absent.");
        var ids = new HashSet<string>();
        foreach (var entity in Entities)
            if (string.IsNullOrWhiteSpace(entity.Id) || !ids.Add(entity.Id)) throw new InvalidOperationException(identifier + " : identifiant d'objet absent ou dupliqué sur " + entity.name);
        if (Entities.Count(e => e.typeId == "PlayerSpawn") != 1) throw new InvalidOperationException(identifier + " : exactement un PlayerSpawn est requis.");
    }

    public bool CanStand(Vector2 point, float radius = .25f)
    {
        if (!bounds.Contains(point - Vector2.one * radius) || !bounds.Contains(point + Vector2.one * radius)) return false;
        return !Physics2D.OverlapCircleAll(point, radius).Any(c => !c.isTrigger && c.enabled &&
            c.transform.IsChildOf(transform) && (player == null || !c.transform.IsChildOf(player.transform)));
    }

    public Vector3 ArrivalPosition(string entityType)
    {
        var entrance = Entities.FirstOrDefault(e => e.typeId == entityType);
        if (entrance != null)
            foreach (float distance in new[] { 1.25f, 1.75f, 2.25f })
                foreach (var direction in new[] { Vector3.down, Vector3.right, Vector3.left, Vector3.up })
                {
                    var point = entrance.transform.position + direction * distance;
                    if (CanStand(point)) return point;
                }
        return Spawn.transform.position;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(bounds.center, bounds.size);
    }
}
