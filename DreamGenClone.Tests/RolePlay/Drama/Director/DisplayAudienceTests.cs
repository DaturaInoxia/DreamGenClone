using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Slice 1: explicit display nudity is bounded by the display's own audience rule, not the encounter exposure policy.
/// The other man and the wife's husband may see it; any other visible bystander blocks it.
/// </summary>
public sealed class DisplayAudienceTests
{
    private const string WifeId = "becky";
    private const string OtherId = "dean";
    private const string HusbandId = "ken";
    private const string GuestId = "guest";

    [Fact]
    public void WifeAndOtherAlone_IsSafe()
    {
        var state = State();
        Assert.True(DisplayAudience.Safe(state, WifeId, OtherId));
    }

    [Fact]
    public void TheHusbandMaySee_HeIsTheDisplayAudience()
    {
        var state = State(husband: true);
        Assert.True(DisplayAudience.Safe(state, WifeId, OtherId));
    }

    [Fact]
    public void AVisiblyPresentUninvolvedPerson_BlocksExplicitNudity_EvenWithTheHusbandThere()
    {
        var state = State(husband: true, guest: true);
        Assert.False(DisplayAudience.Safe(state, WifeId, OtherId));
    }

    [Fact]
    public void AConcealedBystander_IsNotAVisibleAudience()
    {
        var state = State(guest: true);
        state.AddFact("concealed", Args(("agent", GuestId), ("cover", "curtain")), clockMinute: 100);
        Assert.True(DisplayAudience.Safe(state, WifeId, OtherId));
    }

    [Fact]
    public void TheOtherManMustBeInTheWifeSRoom()
    {
        var state = State();
        state.SetPresence(OtherId, "kitchen");
        Assert.False(DisplayAudience.Safe(state, WifeId, OtherId));
    }

    private static FakeCelState State(bool husband = false, bool guest = false)
    {
        var state = new FakeCelState();
        state.SetPresence(WifeId, DramaFixtures.LivingRoom);
        state.SetPresence(OtherId, DramaFixtures.LivingRoom);
        state.SetSpouse(WifeId, HusbandId);
        if (husband)
        {
            state.SetPresence(HusbandId, DramaFixtures.LivingRoom);
        }

        if (guest)
        {
            state.SetPresence(GuestId, DramaFixtures.LivingRoom);
        }

        return state;
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return values;
    }
}
