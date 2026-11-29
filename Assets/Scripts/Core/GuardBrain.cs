using System;
using UnityEngine;

/// <summary>The four states of a guard.</summary>
public enum GuardState
{
    /// <summary>Walks the patrol route.</summary>
    Patrol,
    /// <summary>Saw something or heard a noise: walks over to check it, then looks around.</summary>
    Suspicious,
    /// <summary>Saw the burglar clearly: runs after them.</summary>
    Chase,
    /// <summary>Lost sight during a chase: searches where the burglar was last seen.</summary>
    Search,
}

/// <summary>What a guard noticed this frame, filled in by GuardSenses and GuardController.</summary>
public struct GuardPerception
{
    /// <summary>The burglar is inside the view cone and nothing blocks the line of sight.</summary>
    public bool seesPlayer;
    /// <summary>0..1: how clearly the burglar is seen (1 = very close, 0 = at the edge of the view range).</summary>
    public float sightStrength;
    /// <summary>The burglar made a noise within hearing range.</summary>
    public bool heardNoise;
    /// <summary>The guard arrived at the point it was walking to.</summary>
    public bool reachedTarget;
}

/// <summary>Tuning values of the guard state machine.</summary>
[Serializable]
public class GuardBrainSettings
{
    [Tooltip("How fast alertness rises per second while the burglar is seen (doubled when very close).")]
    public float alertRisePerSecond = 1.2f;

    [Tooltip("How fast alertness falls per second while nothing is seen.")]
    public float alertFallPerSecond = 0.25f;

    [Tooltip("Alertness at which the guard becomes suspicious and walks over to check.")]
    [Range(0f, 1f)] public float suspiciousAt = 0.3f;

    [Tooltip("Seconds without seeing the burglar before a chase turns into a search.")]
    public float loseSightSeconds = 2.5f;

    [Tooltip("Seconds the guard looks around after reaching the point it checks.")]
    public float lookAroundSeconds = 4f;
}

/// <summary>
/// The guard's decision logic: a state machine with an "alertness" meter from 0 to 1.
/// It has no Unity objects in it, only numbers, so every transition is unit tested.
///
///   Patrol ──(sees a bit / hears)──► Suspicious ──(reached + looked around)──► Patrol
///      │                                 │
///      └──────(alertness reaches 1)──────┴──► Chase ──(lost sight for a while)──► Search
///                                              ▲                                    │
///                                              └────────(alertness reaches 1)───────┤
///                                                       Patrol ◄─(looked around)────┘
/// </summary>
public class GuardBrain
{
    readonly GuardBrainSettings settings;

    public GuardState State { get; private set; } = GuardState.Patrol;

    /// <summary>0 = calm, 1 = sure it saw the burglar.</summary>
    public float Alertness { get; private set; }

    /// <summary>True for exactly one Tick after the state changed (so the controller can pick a new destination).</summary>
    public bool StateChanged { get; private set; }

    float secondsWithoutSight;
    float secondsLookingAround;

    public GuardBrain(GuardBrainSettings settings)
    {
        this.settings = settings;
    }

    public const float FullAlert = 1f;

    /// <summary>Advances the state machine by one frame and returns the current state.</summary>
    public GuardState Tick(GuardPerception p, float deltaTime)
    {
        GuardState before = State;
        UpdateAlertness(p, deltaTime);

        switch (State)
        {
            case GuardState.Patrol:
                if (Alertness >= FullAlert) Enter(GuardState.Chase);
                else if (p.heardNoise || Alertness >= settings.suspiciousAt) Enter(GuardState.Suspicious);
                break;

            case GuardState.Suspicious:
            case GuardState.Search:
                if (Alertness >= FullAlert) Enter(GuardState.Chase);
                else if (LookedAroundEnough(p, deltaTime)) Enter(GuardState.Patrol);
                break;

            case GuardState.Chase:
                secondsWithoutSight = p.seesPlayer ? 0f : secondsWithoutSight + deltaTime;
                if (secondsWithoutSight >= settings.loseSightSeconds) Enter(GuardState.Search);
                break;
        }

        StateChanged = State != before;
        return State;
    }

    void UpdateAlertness(GuardPerception p, float deltaTime)
    {
        float change = p.seesPlayer
            ? settings.alertRisePerSecond * (1f + Mathf.Clamp01(p.sightStrength)) * deltaTime
            : -settings.alertFallPerSecond * deltaTime;
        if (State == GuardState.Chase && p.seesPlayer) change = Mathf.Max(change, 0f);
        Alertness = Mathf.Clamp01(Alertness + change);
    }

    /// <summary>Counts the look-around time once the guard reached the point it checks.</summary>
    bool LookedAroundEnough(GuardPerception p, float deltaTime)
    {
        if (p.reachedTarget || secondsLookingAround > 0f) secondsLookingAround += deltaTime;
        return secondsLookingAround >= settings.lookAroundSeconds;
    }

    /// <summary>Back on patrol, alertness drops to at most this part of the suspicious level.</summary>
    const float CalmDownFraction = 0.5f;

    void Enter(GuardState next)
    {
        State = next;
        secondsWithoutSight = 0f;
        secondsLookingAround = 0f;
        if (next == GuardState.Chase) Alertness = FullAlert;
        if (next == GuardState.Patrol) Alertness = Mathf.Min(Alertness, settings.suspiciousAt * CalmDownFraction);
    }
}
