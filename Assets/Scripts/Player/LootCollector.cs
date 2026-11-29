using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the burglar take loot: finds the nearest loot within reach and takes it when E is pressed.
/// Keeps the total value carried and whether the diamond was taken.
/// </summary>
public class LootCollector : MonoBehaviour
{
    [Tooltip("How close (meters) the burglar must be to take something.")]
    public float reach = 1.8f;

    public int CarriedValue { get; private set; }
    public int ItemsTaken { get; private set; }
    public bool HasDiamond { get; private set; }

    /// <summary>The loot that E would take right now (null when nothing is in reach).</summary>
    public Loot InReach { get; private set; }

    /// <summary>When false (menus, caught), nothing can be taken.</summary>
    public bool InputEnabled { get; set; } = true;

    public event System.Action<Loot> Taken;

    void Update()
    {
        InReach = InputEnabled ? Nearest() : null;
        if (InReach != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Take(InReach);
    }

    Loot Nearest()
    {
        Loot best = null;
        float bestDistance = reach;
        foreach (Loot loot in Loot.All)
        {
            float d = Vector3.Distance(transform.position + Vector3.up, loot.transform.position);
            if (d <= bestDistance) { best = loot; bestDistance = d; }
        }
        return best;
    }

    void Take(Loot loot)
    {
        CarriedValue += loot.value;
        ItemsTaken++;
        if (loot.isDiamond) HasDiamond = true;
        loot.Take();
        Taken?.Invoke(loot);
    }
}
