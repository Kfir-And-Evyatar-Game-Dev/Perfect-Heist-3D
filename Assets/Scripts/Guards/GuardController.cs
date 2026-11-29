using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Runs one guard: each frame it asks <see cref="GuardSenses"/> what the guard noticed, feeds
/// that into the <see cref="GuardBrain"/> state machine, and moves the guard with a NavMeshAgent
/// (the NavMesh finds the path around walls, up the stairs and along the hill path):
/// Patrol walks the route and pauses at each point, Suspicious and Search walk to the last
/// known position and look around, Chase runs after the burglar and catches them up close.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(GuardSenses))]
public class GuardController : MonoBehaviour
{
    public PlayerMover player;
    public PlayerNoise playerNoise;

    public GuardBrainSettings brainSettings = new GuardBrainSettings();

    [Header("Speeds (meters per second)")]
    public float patrolSpeed = 1.8f;
    public float suspiciousSpeed = 2.4f;
    public float searchSpeed = 3.6f;
    public float chaseSpeed = 5.2f;

    [Header("Behavior")]
    [Tooltip("Seconds the guard waits at each patrol point.")]
    public float pauseAtPoint = 1.5f;
    [Tooltip("How fast the guard turns while looking around (degrees per second).")]
    public float lookAroundTurnSpeed = 100f;
    [Tooltip("The burglar is caught when a chasing guard gets this close (meters).")]
    public float catchDistance = 1.3f;
    [Tooltip("How far from a target point (meters) still counts as having reached it.")]
    public float arriveDistance = 0.6f;

    public GuardState State => brain?.State ?? GuardState.Patrol;
    public float Alertness => brain?.Alertness ?? 0f;

    /// <summary>Raised when the guard catches the burglar.</summary>
    public event System.Action<GuardController> CaughtPlayer;

    readonly List<Vector3> route = new List<Vector3>();
    int routeIndex;
    float pauseLeft;
    bool active;
    GuardBrain brain;
    NavMeshAgent agent;
    GuardSenses senses;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        senses = GetComponent<GuardSenses>();
        brain = new GuardBrain(brainSettings);
        agent.enabled = false; // turned on after the NavMesh is baked
    }

    /// <summary>Sets the patrol route (called by the level randomizer).</summary>
    public void SetRoute(IEnumerable<Vector3> points)
    {
        route.Clear();
        route.AddRange(points);
        routeIndex = 0;
    }

    /// <summary>Puts the guard on the NavMesh at its first patrol point and starts it.</summary>
    const float SnapToNavMeshDistance = 3f;

    public void Activate()
    {
        Vector3 start = route.Count > 0 ? route[0] : transform.position;
        if (NavMesh.SamplePosition(start, out NavMeshHit hit, SnapToNavMeshDistance, NavMesh.AllAreas)) start = hit.position;
        transform.position = start;
        agent.enabled = true;
        agent.Warp(start);
        active = true;
        GoToNextPoint();
    }

    /// <summary>Stops the guard (the heist is over).</summary>
    public void Freeze()
    {
        active = false;
        if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
    }

    void Update()
    {
        if (!active || !agent.isOnNavMesh) return;

        GuardPerception p = senses.Sense(player, playerNoise);
        p.reachedTarget = Arrived();
        GuardState state = brain.Tick(p, Time.deltaTime);
        if (brain.StateChanged) OnEnter(state);

        switch (state)
        {
            case GuardState.Patrol: UpdatePatrol(); break;
            case GuardState.Suspicious:
            case GuardState.Search: UpdateInvestigate(p); break;
            case GuardState.Chase: UpdateChase(); break;
        }
    }

    void OnEnter(GuardState state)
    {
        agent.isStopped = false;
        switch (state)
        {
            case GuardState.Patrol: agent.speed = patrolSpeed; GoToNextPoint(); break;
            case GuardState.Suspicious: agent.speed = suspiciousSpeed; agent.SetDestination(senses.LastKnownPosition); break;
            case GuardState.Search: agent.speed = searchSpeed; agent.SetDestination(senses.LastKnownPosition); break;
            case GuardState.Chase: agent.speed = chaseSpeed; break;
        }
    }

    void UpdatePatrol()
    {
        if (route.Count == 0 || !Arrived()) return;
        pauseLeft -= Time.deltaTime;
        if (pauseLeft <= 0f) GoToNextPoint();
    }

    void GoToNextPoint()
    {
        if (route.Count == 0) return;
        agent.speed = patrolSpeed;
        agent.SetDestination(route[routeIndex]);
        routeIndex = (routeIndex + 1) % route.Count;
        pauseLeft = pauseAtPoint;
    }

    void UpdateInvestigate(GuardPerception p)
    {
        // A new noise or glimpse moves the point the guard checks.
        if (p.seesPlayer || p.heardNoise) agent.SetDestination(senses.LastKnownPosition);
        else if (Arrived()) transform.Rotate(0f, lookAroundTurnSpeed * Time.deltaTime, 0f);
    }

    void UpdateChase()
    {
        agent.SetDestination(player.transform.position);
        float distance = Vector3.Distance(transform.position, player.transform.position);
        if (distance <= catchDistance) CaughtPlayer?.Invoke(this);
    }

    bool Arrived() => !agent.pathPending && agent.remainingDistance <= arriveDistance;
}
