using UnityEngine;

/// <summary>
/// How far away the guards can hear the burglar, depending on how they move:
/// running is loud, walking is quiet, sneaking is almost silent, standing still is silent.
/// </summary>
[RequireComponent(typeof(PlayerMover))]
public class PlayerNoise : MonoBehaviour
{
    [Tooltip("Hearing distance (meters) while running.")]
    public float runRadius = 10f;
    [Tooltip("Hearing distance (meters) while walking.")]
    public float walkRadius = 4f;
    [Tooltip("Hearing distance (meters) while sneaking.")]
    public float sneakRadius = 1.2f;

    PlayerMover mover;

    void Awake() => mover = GetComponent<PlayerMover>();

    /// <summary>The current hearing distance (0 when standing still).</summary>
    public float Radius => mover.Mode switch
    {
        MoveMode.Run => runRadius,
        MoveMode.Walk => walkRadius,
        MoveMode.Sneak => sneakRadius,
        _ => 0f,
    };
}
