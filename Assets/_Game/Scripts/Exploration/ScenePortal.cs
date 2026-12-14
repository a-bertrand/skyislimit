using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Charge une zone et place son joueur au point d'arrivee choisi.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class ScenePortal : MonoBehaviour
{
    [Tooltip("Scene de destination ajoutee a la Scene List du build.")]
    [SerializeField] private string destinationScene;
    [Tooltip("Id du SceneSpawnPoint dans la scene de destination.")]
    [SerializeField] private string arrivalId = "Entree";

    public string DestinationScene => destinationScene;
    public string ArrivalId => arrivalId;
    public static bool IsLoading { get; private set; }

    private static string pendingScene;
    private static string pendingArrival;
    private static PlayerMovement departingPlayer;
    private bool waitingForExit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetTransfer()
    {
        SceneManager.sceneLoaded -= Arrive;
        IsLoading = false;
        pendingScene = null;
        pendingArrival = null;
        departingPlayer = null;
    }

    private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerMovement>();
        if (!isActiveAndEnabled || IsLoading || waitingForExit || player == null || !player.isActiveAndEnabled
            || player.gameObject.scene != gameObject.scene) return;
        if (string.IsNullOrWhiteSpace(arrivalId) || string.IsNullOrWhiteSpace(destinationScene)
            || !Application.CanStreamedLevelBeLoaded(destinationScene))
        {
            Debug.LogError("Portail incomplet ou scene absente de la Scene List. " + destinationScene, this);
            return;
        }

        IsLoading = true;
        pendingScene = destinationScene;
        pendingArrival = arrivalId;
        departingPlayer = player;
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        player.enabled = false;
        SceneManager.sceneLoaded += Arrive;
        try
        {
            if (SceneManager.LoadSceneAsync(destinationScene, LoadSceneMode.Single) == null)
                throw new InvalidOperationException("Chargement de scene indisponible.");
        }
        catch (Exception error)
        {
            player.enabled = true;
            ResetTransfer();
            Debug.LogException(error, this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerMovement>() != null) waitingForExit = false;
    }

    private static void Arrive(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != pendingScene && scene.name != pendingScene) return;
        try
        {
            var roots = scene.GetRootGameObjects();
            var arrivals = roots.SelectMany(root => root.GetComponentsInChildren<SceneSpawnPoint>())
                .Where(point => point.Id == pendingArrival).ToArray();
            var players = roots.SelectMany(root => root.GetComponentsInChildren<PlayerMovement>()).ToArray();
            if (arrivals.Length != 1 || players.Length != 1)
                throw new InvalidOperationException("La scene " + scene.name + " doit contenir un joueur et un point d'arrivee unique pour " + pendingArrival + ".");

            var player = players[0];
            var body = player.GetComponent<Rigidbody2D>();
            player.transform.position = arrivals[0].transform.position;
            body.position = player.transform.position;
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            // An arrival inside a trigger must leave it before it can travel again.
            foreach (var portal in roots.SelectMany(root => root.GetComponentsInChildren<ScenePortal>()))
            {
                var trigger = portal.GetComponent<BoxCollider2D>();
                portal.waitingForExit = player.GetComponentsInChildren<Collider2D>()
                    .Any(collider => trigger.bounds.Intersects(collider.bounds));
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
        finally
        {
            if (departingPlayer != null) departingPlayer.enabled = true;
            ResetTransfer();
        }
    }

    private void OnDrawGizmos()
    {
        var trigger = GetComponent<BoxCollider2D>();
        Gizmos.color = new Color(1, .65f, .1f, .8f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(trigger.offset, trigger.size);
    }
}
