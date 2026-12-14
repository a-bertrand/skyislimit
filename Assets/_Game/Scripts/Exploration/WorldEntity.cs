using System;
using System.Linq;
using UnityEngine;

/// <summary>Identité et interactions d'un objet placé dans un niveau Unity.</summary>
[DisallowMultipleComponent]
public sealed class WorldEntity : MonoBehaviour
{
    [Tooltip("Type du catalogue : Rock, Archiviste, Scarabee, PlayerSpawn…")]
    public string typeId;
    [SerializeField, HideInInspector] private string persistentId;
    public WorldField[] fields = Array.Empty<WorldField>();
    public string Id => persistentId;
    public string Text(string key, string fallback = "") => fields?.FirstOrDefault(f => f.key == key)?.text ?? fallback;
    public float Number(string key, float fallback) => fields?.FirstOrDefault(f => f.key == key)?.number ?? fallback;
    public void SetIdentity(string type, string id) { typeId = type; persistentId = id; }
    private void Reset() => persistentId = Guid.NewGuid().ToString();
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = typeId == "PlayerSpawn" ? Color.green : Color.cyan;
        Gizmos.DrawWireSphere(transform.position, typeId == "PlayerSpawn" ? .24f : .4f);
    }
}

[Serializable]
public sealed class WorldField
{
    public string key;
    public string text;
    public float number;
}
