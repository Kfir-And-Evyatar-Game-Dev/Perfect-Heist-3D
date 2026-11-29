using NUnit.Framework;

/// <summary>Unit tests for the guard state machine (GuardBrain).</summary>
public class GuardBrainTests
{
    const float Frame = 0.1f;

    static GuardBrainSettings Settings() => new GuardBrainSettings
    {
        alertRisePerSecond = 1f,
        alertFallPerSecond = 0.5f,
        suspiciousAt = 0.3f,
        loseSightSeconds = 1f,
        lookAroundSeconds = 2f,
    };

    static readonly GuardPerception Nothing = new GuardPerception();
    static readonly GuardPerception Sees = new GuardPerception { seesPlayer = true, sightStrength = 0f };
    static readonly GuardPerception Hears = new GuardPerception { heardNoise = true };
    static readonly GuardPerception Arrived = new GuardPerception { reachedTarget = true };

    static void Run(GuardBrain brain, GuardPerception p, float seconds)
    {
        for (float t = 0f; t < seconds - 0.0001f; t += Frame) brain.Tick(p, Frame);
    }

    [Test]
    public void StaysOnPatrol_WhenNothingHappens()
    {
        var brain = new GuardBrain(Settings());
        Run(brain, Nothing, 10f);
        Assert.AreEqual(GuardState.Patrol, brain.State);
        Assert.AreEqual(0f, brain.Alertness);
    }

    [Test]
    public void Noise_MakesThePatrolSuspicious()
    {
        var brain = new GuardBrain(Settings());
        brain.Tick(Hears, Frame);
        Assert.AreEqual(GuardState.Suspicious, brain.State);
        Assert.IsTrue(brain.StateChanged);
    }

    [Test]
    public void ShortGlimpse_IsSuspicious_LongLook_IsAChase()
    {
        var brain = new GuardBrain(Settings());
        Run(brain, Sees, 0.4f); // alertness 0.4 > 0.3
        Assert.AreEqual(GuardState.Suspicious, brain.State);
        Run(brain, Sees, 0.7f); // reaches 1
        Assert.AreEqual(GuardState.Chase, brain.State);
        Assert.AreEqual(GuardBrain.FullAlert, brain.Alertness);
    }

    [Test]
    public void CloseUp_RaisesAlertnessFaster()
    {
        var far = new GuardBrain(Settings());
        var near = new GuardBrain(Settings());
        far.Tick(new GuardPerception { seesPlayer = true, sightStrength = 0f }, Frame);
        near.Tick(new GuardPerception { seesPlayer = true, sightStrength = 1f }, Frame);
        Assert.Greater(near.Alertness, far.Alertness);
    }

    [Test]
    public void Suspicious_GoesBackToPatrol_AfterLookingAround()
    {
        var brain = new GuardBrain(Settings());
        brain.Tick(Hears, Frame);
        Run(brain, Nothing, 3f); // still walking to the noise: no look-around yet
        Assert.AreEqual(GuardState.Suspicious, brain.State);

        brain.Tick(Arrived, Frame);
        Run(brain, Nothing, 1.8f);
        Assert.AreEqual(GuardState.Suspicious, brain.State, "still looking around");
        Run(brain, Nothing, 0.3f);
        Assert.AreEqual(GuardState.Patrol, brain.State);
    }

    [Test]
    public void Chase_TurnsIntoSearch_WhenSightIsLost()
    {
        var brain = new GuardBrain(Settings());
        Run(brain, Sees, 1.5f);
        Assert.AreEqual(GuardState.Chase, brain.State);

        Run(brain, Nothing, 0.5f);
        Assert.AreEqual(GuardState.Chase, brain.State, "a short break in sight keeps the chase");
        Run(brain, Nothing, 0.6f);
        Assert.AreEqual(GuardState.Search, brain.State);
    }

    [Test]
    public void SeeingAgain_DuringAChase_ResetsTheLoseSightTimer()
    {
        var brain = new GuardBrain(Settings());
        Run(brain, Sees, 1.5f);
        Run(brain, Nothing, 0.8f);
        brain.Tick(Sees, Frame);
        Run(brain, Nothing, 0.8f);
        Assert.AreEqual(GuardState.Chase, brain.State);
    }

    [Test]
    public void Search_FindsThePlayerAgain_AndChases()
    {
        var brain = new GuardBrain(Settings());
        Run(brain, Sees, 1.5f);
        Run(brain, Nothing, 1.2f);
        Assert.AreEqual(GuardState.Search, brain.State);
        Run(brain, Sees, 1f);
        Assert.AreEqual(GuardState.Chase, brain.State);
    }

    [Test]
    public void Search_EndsInPatrol_WithLowAlertness()
    {
        var brain = new GuardBrain(Settings());
        Run(brain, Sees, 1.5f);
        Run(brain, Nothing, 1.2f);
        brain.Tick(Arrived, Frame);
        Run(brain, Nothing, 2.1f);
        Assert.AreEqual(GuardState.Patrol, brain.State);
        Assert.Less(brain.Alertness, Settings().suspiciousAt, "back on patrol it is calm, so it doesn't jump straight back");
    }
}
