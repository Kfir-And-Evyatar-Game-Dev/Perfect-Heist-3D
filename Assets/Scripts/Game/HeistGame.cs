using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>The stages of one heist.</summary>
public enum HeistStage { Briefing, Playing, Escaped, Caught }

/// <summary>
/// Runs the heist from start to end: the briefing screen, playing, and the two endings
/// (escaped in the van with the diamond, or caught by a guard). It turns the burglar's
/// controls and the mouse lock on and off, and restarts the level with the same or a new seed.
/// </summary>
public class HeistGame : MonoBehaviour
{
    public PlayerMover player;
    public ThirdPersonCamera playerCamera;
    public LootCollector collector;
    public LevelRandomizer randomizer;

    [Tooltip("The getaway van: bring the diamond here to win.")]
    public Transform van;

    [Tooltip("How close to the van (meters) counts as escaping.")]
    public float escapeRadius = 4.5f;

    public HeistStage Stage { get; private set; } = HeistStage.Briefing;
    public float ElapsedSeconds { get; private set; }

    /// <summary>Raised whenever the stage changes (the HUD listens).</summary>
    public event System.Action<HeistStage> StageChanged;

    /// <summary>Restarting skips the briefing (it was already read).</summary>
    static bool skipBriefing;

    readonly List<GuardController> guards = new List<GuardController>();

    void Start()
    {
        guards.AddRange(FindObjectsByType<GuardController>(FindObjectsSortMode.None));
        foreach (GuardController g in guards) g.CaughtPlayer += OnCaught;

        if (skipBriefing) StartHeist();
        else SetStage(HeistStage.Briefing);
    }

    public void StartHeist()
    {
        ElapsedSeconds = 0f;
        SetStage(HeistStage.Playing);
    }

    void Update()
    {
        if (Stage != HeistStage.Playing) return;
        ElapsedSeconds += Time.deltaTime;

        // In the browser, Esc frees the mouse; a click takes it back.
        if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            LockCursor(true);
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            LockCursor(false);

        if (collector.HasDiamond && Vector3.Distance(player.transform.position, van.position) <= escapeRadius)
            SetStage(HeistStage.Escaped);
    }

    void OnCaught(GuardController guard)
    {
        if (Stage == HeistStage.Playing) SetStage(HeistStage.Caught);
    }

    void SetStage(HeistStage stage)
    {
        Stage = stage;
        bool playing = stage == HeistStage.Playing;
        player.InputEnabled = playing;
        collector.InputEnabled = playing;
        playerCamera.InputEnabled = playing;
        LockCursor(playing);
        if (stage == HeistStage.Escaped || stage == HeistStage.Caught)
            foreach (GuardController g in guards) g.Freeze();
        StageChanged?.Invoke(stage);
    }

    static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    /// <summary>Plays again. With newLayout the randomizer uses a new seed, otherwise the same one.</summary>
    public void Restart(bool newLayout)
    {
        LevelRandomizer.NextSeed = newLayout ? LevelRandomizer.NewSeed() : randomizer.Seed;
        skipBriefing = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>From the briefing: build a different layout before starting.</summary>
    public void ShowAnotherLayout()
    {
        LevelRandomizer.NextSeed = LevelRandomizer.NewSeed();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Number of guards currently chasing or searching (for the HUD).</summary>
    public int GuardsAlerted()
    {
        int n = 0;
        foreach (GuardController g in guards) if (g.State == GuardState.Chase || g.State == GuardState.Search) n++;
        return n;
    }
}
