using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-244 (2026-12-08, operator ruling on session `2f921cd8` step 7): the party-end frame is TIMING based. The frame
/// fired at 20:06 - "the last guest leaves" while the party had just begun - because its only gate was the pair's
/// opportunity. The last guest leaves late in the night; the frame now requires `world.clock.hour >= 22` and its
/// interest rises with the hour. The interruption frames (the phone, the approach, the lock) stay opportunity-only:
/// they are not the party's end and may happen at any hour.
/// </summary>
public sealed class FrameWindowTimingTests
{
    [Fact]
    public void TheLastGuestFrame_OpensOnlyLateInTheNight()
    {
        var storylet = Load("frame.window.opens.last-guest");

        Assert.Contains("world.clock.hour >= 22", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("world.clock.hour", storylet.Interest, StringComparison.Ordinal);
    }

    [Fact]
    public void WifeRetire_IsLateNightOnly()
    {
        // D-585: wife.retire ("call it a night") fired at step 4, right after the husband's camera beat, sending the
        // wife to bed mid-scene. It is a night-ending beat and is now gated to the late hours.
        var storylet = Load("wife.retire");
        Assert.Contains("world.clock.hour >= 23", storylet.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheInterruptionFrames_AreNotTimeGated()
    {
        foreach (var id in new[]
                 {
                     "frame.window.shrinks.phone",
                     "frame.window.shrinks.approach",
                     "frame.window.ends.lock",
                 })
        {
            Assert.DoesNotContain("world.clock.hour", Load(id).Preconditions, StringComparison.Ordinal);
        }
    }

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
