using OledSentinel.Core.Idle;

namespace OledSentinel.Core.Tests;

public class IdleTrackerTests
{
    [Fact]
    public void Idle_grows_until_new_input_resets_it()
    {
        IdleTracker t = new();
        Assert.False(t.Observe(1_000, 1_000));
        Assert.Equal(4_000, t.IdleMilliseconds(5_000));
        Assert.False(t.Observe(1_000, 5_000));
        Assert.True(t.Observe(5_500, 6_000));
        Assert.Equal(500, t.IdleMilliseconds(6_000));
    }

    [Fact]
    public void Nothing_observed_means_not_idle() => Assert.Equal(0, new IdleTracker().IdleMilliseconds(long.MaxValue));

    [Fact]
    public void Age_is_correct_across_the_32_bit_wrap()
    {
        IdleTracker t = new();
        long now = (1L << 32) + 500; // Low 32 bits have wrapped to 500.
        t.Observe(uint.MaxValue - 499, now);
        Assert.Equal(1_000, t.IdleMilliseconds(now));
    }

    [Fact]
    public void Idle_longer_than_a_full_tick_period_keeps_growing()
    {
        IdleTracker t = new();
        t.Observe(100, 100);
        long later = 100 + 2 * (1L << 32);
        Assert.False(t.Observe(100, later));
        Assert.Equal(2 * (1L << 32), t.IdleMilliseconds(later));
    }

    [Fact]
    public void Tick_slightly_in_the_future_counts_as_zero_idle()
    {
        IdleTracker t = new();
        t.Observe(1_020, 1_000);
        Assert.Equal(0, t.IdleMilliseconds(1_000));
    }

    [Fact]
    public void Rebase_discards_stale_idle_time()
    {
        IdleTracker t = new();
        t.Observe(0, 0);
        t.Rebase(90_000);
        Assert.Equal(1_000, t.IdleMilliseconds(91_000));
    }
}
