using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Standalone level preview: authored scenery, spawn and a simple pause.</summary>
[RequireComponent(typeof(WorldLevel))]
[DefaultExecutionOrder(-100)]
public sealed class DesertPlayground : MonoBehaviour
{
    private bool paused;
    private float resumeScale = 1;

    private void Awake()
    {
        var level = GetComponent<WorldLevel>();
        level.Validate();
        var body = level.player.GetComponent<Rigidbody2D>();
        body.position = level.Spawn.transform.position;
        body.transform.position = body.position;
        Physics2D.SyncTransforms();
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true &&
            Gamepad.current?.startButton.wasPressedThisFrame != true) return;
        if (paused) Resume();
        else { resumeScale = Time.timeScale; Time.timeScale = 0; paused = true; }
    }

    private void Resume() { Time.timeScale = resumeScale; paused = false; }
    private void OnDisable() { if (paused) Resume(); }
    private void OnGUI()
    {
        if (paused) GUI.Box(new Rect(Screen.width / 2f - 150, 24, 300, 48), "PAUSE — Échap / Start pour reprendre");
    }
}
