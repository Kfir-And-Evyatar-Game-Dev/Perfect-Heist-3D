using UnityEngine;

/// <summary>
/// The guard's eyes and ears. Seeing needs three things: the burglar is inside the view cone
/// (VisionMath), and a raycast from the eyes to the burglar's chest hits nothing on the way
/// (walls, shelves and bushes block the view). Sneaking shortens the view range.
/// Hearing: the burglar's noise radius (PlayerNoise) reaches the guard, through walls too.
/// </summary>
public class GuardSenses : MonoBehaviour
{
    [Tooltip("How far the guard sees a standing burglar (meters).")]
    public float viewRange = 15f;

    [Tooltip("Half the width of the view cone (degrees).")]
    public float viewHalfAngle = 50f;

    [Tooltip("The view range is multiplied by this while the burglar sneaks.")]
    [Range(0f, 1f)] public float sneakRangeFactor = 0.6f;

    [Tooltip("Height of the eyes above the feet.")]
    public float eyeHeight = 1.65f;

    [Tooltip("Layers that block the view (not the characters' own layer).")]
    public LayerMask blocksView = ~(1 << 2);

    public Vector3 Eye => transform.position + Vector3.up * eyeHeight;

    /// <summary>Last place the burglar was seen or heard.</summary>
    public Vector3 LastKnownPosition { get; private set; }

    public float CurrentViewRange(PlayerMover player) =>
        player.Mode == MoveMode.Sneak ? viewRange * sneakRangeFactor : viewRange;

    /// <summary>Looks and listens for the burglar. Fills the "sees" and "heard" parts of the perception.</summary>
    public GuardPerception Sense(PlayerMover player, PlayerNoise noise)
    {
        var p = new GuardPerception();
        if (player == null) return p;

        Vector3 chest = player.Chest;
        float range = CurrentViewRange(player);
        if (VisionMath.InViewCone(Eye, transform.forward, chest, range, viewHalfAngle)
            && !Physics.Linecast(Eye, chest, blocksView, QueryTriggerInteraction.Ignore))
        {
            p.seesPlayer = true;
            p.sightStrength = VisionMath.SightStrength(Eye, chest, range);
            LastKnownPosition = player.transform.position;
        }

        if (noise != null && VisionMath.CanHear(transform.position, player.transform.position, noise.Radius))
        {
            p.heardNoise = true;
            if (!p.seesPlayer) LastKnownPosition = player.transform.position;
        }
        return p;
    }
}
