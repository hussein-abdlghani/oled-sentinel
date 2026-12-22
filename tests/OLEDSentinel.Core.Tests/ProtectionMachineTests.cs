using OledSentinel.Core.Protection;

namespace OledSentinel.Core.Tests;

public class ProtectionMachineTests
{
    private const long Minute = 60_000;
    private static readonly ProtectionPolicy Policy = new(true, TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(20));

    /// <summary>Drives the machine with one tick per second, like the app does.</summary>
    private sealed class Driver(ProtectionPolicy policy)
    {
        public ProtectionMachine Machine { get; } = new(policy);
        public long Now { get; private set; } = 1_000_000;
        public uint? Input { get; set; } = 1_000_000;
        public ProtectionSnapshot Last { get; private set; }

        public ProtectionSnapshot Tick(long advance = 0)
        {
            Now += advance;
            return Last = Machine.Tick(Now, Input);
        }

        public ProtectionSnapshot Run(long milliseconds)
        {
            Tick();
            for (long t = 0; t < milliseconds; t += 1_000)
            {
                Tick(1_000);
            }

            return Last;
        }

        public void Touch() => Input = (uint)Now;
    }

    [Fact]
    public void Activates_exactly_at_the_threshold()
    {
        Driver d = new(Policy);
        Assert.Equal(ProtectionState.Monitoring, d.Run(3 * Minute - 1_000).State);
        Assert.Equal(ProtectionState.Monitoring, d.Tick(999).State);
        Assert.Equal(ProtectionState.Animated, d.Tick(1).State);
        Assert.Equal(ProtectionState.Animated, d.Tick(1_000).State);
    }

    [Fact]
    public void Walks_through_all_stages_by_total_idle_time()
    {
        Driver d = new(Policy);
        Assert.Equal(new(ProtectionState.Animated, 1), d.Run(10 * Minute - 1_000));
        Assert.Equal(new(ProtectionState.Dimmed, 1), d.Tick(1_000));
        float previous = 1;
        while (d.Tick(1_000).State == ProtectionState.Dimmed)
        {
            Assert.True(d.Last.Level < previous, "Dimming must be monotonic.");
            previous = d.Last.Level;
        }

        Assert.Equal(new(ProtectionState.Blackout, 0), d.Last);
        Assert.True(previous < 0.15f, "The last dimmed frame should be almost black.");
        Assert.True(d.Last.OverlayVisible);
        Assert.False(d.Last.Rendering);
        Assert.Equal(20 * Minute, d.Now - 1_000_000);
    }

    [Theory]
    [InlineData(3, ProtectionState.Animated)]
    [InlineData(12, ProtectionState.Dimmed)]
    [InlineData(25, ProtectionState.Blackout)]
    public void Input_dismisses_from_every_visible_stage_and_the_cycle_repeats(int minutes, ProtectionState expected)
    {
        Driver d = new(Policy);
        for (int cycle = 0; cycle < 3; cycle++)
        {
            Assert.Equal(expected, d.Run(minutes * Minute).State);
            d.Touch();
            Assert.Equal(ProtectionState.Monitoring, d.Tick(50).State);
        }
    }

    [Fact]
    public void Activation_works_across_tick_wraparound()
    {
        ProtectionMachine m = new(Policy);
        long wrap = 1L << 32;
        uint input = unchecked((uint)(wrap - Minute));
        ProtectionSnapshot s = default;
        for (long now = wrap - Minute; now <= wrap + 2 * Minute; now += 1_000)
        {
            s = m.Tick(now, input);
        }

        Assert.Equal(ProtectionState.Animated, s.State);
    }

    [Fact]
    public void Failed_input_reads_never_activate()
    {
        Driver d = new(Policy) { Input = null };
        Assert.Equal(ProtectionState.Monitoring, d.Run(30 * Minute).State);
    }

    [Fact]
    public void Repeated_failed_reads_release_a_visible_overlay_but_one_failure_does_not()
    {
        Driver d = new(Policy);
        d.Run(4 * Minute);
        d.Input = null;
        Assert.True(d.Tick(50).OverlayVisible);
        d.Tick(50);
        Assert.Equal(ProtectionState.Monitoring, d.Tick(50).State);
    }

    [Fact]
    public void Time_jump_restarts_the_idle_period()
    {
        Driver d = new(Policy);
        d.Run(Minute);
        Assert.Equal(ProtectionState.Monitoring, d.Tick(8 * 60 * Minute).State);
        Assert.Equal(ProtectionState.Monitoring, d.Run(3 * Minute - 2_000).State);
        Assert.Equal(ProtectionState.Animated, d.Run(2_000).State);
    }

    [Fact]
    public void Disabled_never_activates()
    {
        Driver d = new(Policy with { Enabled = false });
        Assert.Equal(ProtectionState.Disabled, d.Run(30 * Minute).State);
    }

    [Fact]
    public void Pause_hides_the_overlay_and_expires_into_a_fresh_idle_period()
    {
        Driver d = new(Policy);
        d.Run(4 * Minute);
        d.Machine.Pause(d.Now, TimeSpan.FromMinutes(15));
        Assert.Equal(ProtectionState.Paused, d.Tick().State);
        Assert.Equal(ProtectionState.Paused, d.Run(15 * Minute - 1_000).State);
        Assert.Equal(ProtectionState.Monitoring, d.Tick(1_000).State);
        Assert.Equal(ProtectionState.Animated, d.Run(3 * Minute).State);
    }

    [Fact]
    public void Indefinite_pause_lasts_until_resumed()
    {
        Driver d = new(Policy);
        d.Machine.Pause(d.Now);
        Assert.Equal(ProtectionState.Paused, d.Run(300 * Minute).State);
        d.Machine.Resume(d.Now);
        Assert.Equal(ProtectionState.Monitoring, d.Tick().State);
    }

    [Fact]
    public void Manual_activation_survives_its_own_click_then_yields_to_real_input()
    {
        Driver d = new(Policy);
        d.Tick();
        d.Touch();
        Assert.True(d.Machine.ActivateNow(d.Now));
        Assert.Equal(ProtectionState.Animated, d.Tick().State);
        d.Tick(100);
        d.Touch(); // Mouse button release and hand settling.
        Assert.Equal(ProtectionState.Animated, d.Tick(100).State);
        Assert.Equal(ProtectionState.Animated, d.Run(5_000).State);
        d.Touch();
        Assert.Equal(ProtectionState.Monitoring, d.Tick(50).State);
        Assert.False(d.Machine.IsManual);
    }

    [Fact]
    public void Manual_activation_progresses_from_the_start_of_the_animated_stage()
    {
        Driver d = new(Policy);
        d.Machine.ActivateNow(d.Now);
        Assert.Equal(ProtectionState.Animated, d.Run(7 * Minute - 1_000).State);
        Assert.Equal(ProtectionState.Dimmed, d.Tick(1_000).State);
        Assert.Equal(ProtectionState.Blackout, d.Run(10 * Minute).State);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Manual_activation_works_while_paused_or_disabled_and_returns_there(bool paused)
    {
        Driver d = new(Policy with { Enabled = paused });
        if (paused)
        {
            d.Machine.Pause(d.Now);
        }

        ProtectionState before = d.Tick().State;
        d.Machine.ActivateNow(d.Now);
        Assert.Equal(ProtectionState.Animated, d.Tick(1_000).State);
        d.Touch();
        Assert.Equal(before, d.Tick(50).State);
    }

    [Theory]
    [InlineData(BlockReason.SessionUnavailable)]
    [InlineData(BlockReason.Sleeping)]
    [InlineData(BlockReason.NoTargetDisplay)]
    public void Blocks_hide_everything_and_release_into_a_fresh_idle_period(BlockReason reason)
    {
        Driver d = new(Policy);
        d.Run(4 * Minute);
        d.Machine.SetBlocked(reason, true, d.Now);
        Assert.False(d.Machine.ActivateNow(d.Now));
        Assert.Equal(new(ProtectionState.Suspended, 0), d.Run(30 * Minute));
        d.Machine.SetBlocked(reason, false, d.Now);
        Assert.Equal(ProtectionState.Monitoring, d.Tick(50).State);
        Assert.Equal(ProtectionState.Animated, d.Run(3 * Minute).State);
    }

    [Fact]
    public void Every_block_must_clear_before_monitoring_resumes()
    {
        Driver d = new(Policy);
        d.Machine.SetBlocked(BlockReason.SessionUnavailable, true, d.Now);
        d.Machine.SetBlocked(BlockReason.Sleeping, true, d.Now);
        d.Machine.SetBlocked(BlockReason.Sleeping, false, d.Now);
        Assert.Equal(ProtectionState.Suspended, d.Tick().State);
        d.Machine.SetBlocked(BlockReason.SessionUnavailable, false, d.Now);
        Assert.Equal(ProtectionState.Monitoring, d.Tick().State);
    }

    [Fact]
    public void Dismiss_after_a_fault_returns_to_monitoring()
    {
        Driver d = new(Policy);
        d.Run(4 * Minute);
        d.Machine.Dismiss(d.Now);
        Assert.Equal(ProtectionState.Monitoring, d.Tick().State);
    }

    [Fact]
    public void Without_animations_the_overlay_is_plain_black()
    {
        Driver d = new(Policy with { HasAnimations = false });
        Assert.Equal(new(ProtectionState.Blackout, 0), d.Run(3 * Minute));
    }

    [Fact]
    public void Policy_changes_apply_to_the_next_tick()
    {
        Driver d = new(Policy);
        d.Run(2 * Minute);
        d.Machine.UpdatePolicy(Policy with { ActivateAfter = TimeSpan.FromMinutes(1) });
        Assert.Equal(ProtectionState.Animated, d.Tick(1_000).State);
    }

    [Fact]
    public void Only_animated_and_dimmed_states_render()
    {
        foreach (ProtectionState state in Enum.GetValues<ProtectionState>())
        {
            Assert.Equal(state is ProtectionState.Animated or ProtectionState.Dimmed, new ProtectionSnapshot(state, 1).Rendering);
        }
    }
}
