using UnityEngine;

/// <summary>Point d'arrivee nomme pour les passages entre scenes.</summary>
[DisallowMultipleComponent]
public sealed class SceneSpawnPoint : MonoBehaviour
{
    [Tooltip("Identifiant recopie dans Arrival Id du portail qui mene ici.")]
    [SerializeField] private string id = "Entree";
    public string Id => id;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, .25f);
        Gizmos.DrawLine(transform.position + Vector3.left * .4f, transform.position + Vector3.right * .4f);
        Gizmos.DrawLine(transform.position + Vector3.down * .4f, transform.position + Vector3.up * .4f);
    }
}
