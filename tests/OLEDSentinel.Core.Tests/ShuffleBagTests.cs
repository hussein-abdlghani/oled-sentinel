using OledSentinel.Core.Animation;
using OledSentinel.Core.Shuffle;

namespace OledSentinel.Core.Tests;

public class ShuffleBagTests
{
    private static readonly string[] All = [.. EffectCatalog.All.Select(e => e.Id)];

    [Fact]
    public void Every_item_appears_once_per_cycle_without_boundary_repeats()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            ShuffleBag bag = new(new Random(seed));
            string? last = null;
            for (int cycle = 0; cycle < 5; cycle++)
            {
                string[] drawn = [.. All.Select(_ => bag.Next(All)!)];
                Assert.Equal(All.Order(), drawn.Order());
                Assert.NotEqual(last, drawn[0]);
                last = drawn[^1];
            }
        }
    }

    [Fact]
    public void Two_items_alternate()
    {
        ShuffleBag bag = new(new Random(1));
        string?[] drawn = [.. Enumerable.Range(0, 40).Select(_ => bag.Next(["a", "b"]))];
        Assert.All(drawn.Zip(drawn.Skip(1)), p => Assert.NotEqual(p.First, p.Second));
    }

    [Fact]
    public void Single_item_repeats_and_empty_set_yields_nothing()
    {
        ShuffleBag bag = new(new Random(1));
        Assert.Equal(["a", "a", "a"], Enumerable.Range(0, 3).Select(_ => bag.Next(["a"])));
        Assert.Null(bag.Next([]));
        Assert.Equal("a", bag.Next(["a"]));
    }

    [Fact]
    public void Same_seed_gives_the_same_order_and_seeds_differ()
    {
        static string Order(int seed)
        {
            ShuffleBag bag = new(new Random(seed));
            return string.Join(",", Enumerable.Range(0, 60).Select(_ => bag.Next(All)));
        }

        Assert.Equal(Order(5), Order(5));
        Assert.NotEqual(Order(5), Order(6));
    }

    [Fact]
    public void Subset_changes_take_effect_within_the_running_cycle()
    {
        for (int seed = 0; seed < 100; seed++)
        {
            ShuffleBag bag = new(new Random(seed));
            string[] first = [.. Enumerable.Range(0, 3).Select(_ => bag.Next(["a", "b", "c", "d", "e"])!)];
            string[] changed = ["a", "b", "c", "f"]; // d and e removed, f added.
            string[] expected = [.. changed.Except(first)];
            string[] rest = [.. expected.Select(_ => bag.Next(changed)!)];
            Assert.Equal(expected.Order(), rest.Order());
        }
    }

    [Fact]
    public void Without_shuffle_the_catalogue_order_is_followed()
    {
        ShuffleBag bag = new(new Random(1));
        Assert.Equal(["a", "b", "c", "a"], Enumerable.Range(0, 4).Select(_ => bag.Next(["a", "b", "c"], shuffle: false)));
    }
}
