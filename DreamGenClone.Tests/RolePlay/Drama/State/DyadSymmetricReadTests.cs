using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.State;

/// <summary>
/// DATA-MODEL 4.2: symmetric dyad dimensions (<c>familiarity</c>, <c>access</c>, <c>friction</c>, <c>stakes</c>) have one
/// value, stored under the ordinal-sorted pair key. Before the fix, <c>StateCelView.RequireDyad</c> returned the exact
/// direction first, so <c>dyad(a, b).familiarity</c> threw <c>DRAMA-CEL-003</c> whenever <c>a</c> sorted after <c>b</c>:
/// the exact entry was the higher-id direction, which holds only the directed dimensions. The state builder writes both
/// marriage directions, so the defect fired on the most familiar dyad in the story.
/// </summary>
public sealed class DyadSymmetricReadTests
{
    [Fact]
    public void Familiarity_ReadsTheSameInBothDirections_WhenTheExactDirectionIsADirectedOnlyStub()
    {
        var state = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            dyads:
            [
                // The ordinal-sorted key carries the symmetric value and the directed ones.
                new DyadRuntime("becky", "ken", "origin.marriage", Dims(("familiarity", 95m), ("access", 80m), ("friction", 12m), ("stakes", 88m), ("trust", 50m))),
                // The reverse direction exists (both marriage directions do) and holds only the directed dimensions.
                new DyadRuntime("ken", "becky", "origin.marriage", Dims(("trust", 35m))),
            ]);
        var view = DramaFixtures.View(state);

        Assert.Equal(95m, view.DyadDimension("becky", "ken", "familiarity"));
        Assert.Equal(95m, view.DyadDimension("ken", "becky", "familiarity"));
        Assert.Equal(80m, view.DyadDimension("becky", "ken", "access"));
        Assert.Equal(80m, view.DyadDimension("ken", "becky", "access"));
        Assert.Equal(12m, view.DyadDimension("becky", "ken", "friction"));
        Assert.Equal(12m, view.DyadDimension("ken", "becky", "friction"));
        Assert.Equal(88m, view.DyadDimension("becky", "ken", "stakes"));
        Assert.Equal(88m, view.DyadDimension("ken", "becky", "stakes"));
    }

    [Fact]
    public void DirectedDimensions_StayDirectional()
    {
        var state = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            dyads:
            [
                new DyadRuntime("becky", "ken", null, Dims(("familiarity", 95m), ("trust", 50m))),
                new DyadRuntime("ken", "becky", null, Dims(("trust", 35m))),
            ]);
        var view = DramaFixtures.View(state);

        // Only symmetric dimensions are collapsed. The exact direction still wins for a directed one (DATA-MODEL 4.2).
        Assert.Equal(50m, view.DyadDimension("becky", "ken", "trust"));
        Assert.Equal(35m, view.DyadDimension("ken", "becky", "trust"));
    }

    private static SortedDictionary<string, decimal> Dims(params (string Dimension, decimal Value)[] values)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var (dimension, value) in values)
        {
            dims[dimension] = value;
        }

        return dims;
    }
}
