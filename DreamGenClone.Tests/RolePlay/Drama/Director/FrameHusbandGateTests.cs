using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-328 (operator 2026-12-13: *"a concealed husband should not do this … for the current fix it should be 1"*). Session
/// `064fd41b` beat 11 fired `frame.window.shrinks.phone` while the husband was concealed in the den's wall cavity watching
/// the pair: the beat's own must-include is *"a message from her husband: he is in the house … a reason he will come to
/// her"*, so the engine staged him texting that he was on his way to the room he was already in — and the beat's
/// `opportunity` shrink then promoted the finish. The phone frame now refuses a concealed husband; the vatage/frame
/// families that premise on a husband who is elsewhere must not fire while he is the man behind the wall.
/// </summary>
public sealed class FrameHusbandGateTests
{
    [Fact]
    public void ThePhoneFrame_RefusesAConcealedHusband()
    {
        var storylet = Load("frame.window.shrinks.phone");

        // The frame's own premise: a message FROM the husband about coming to her.
        Assert.Contains("a message from her husband", storylet.Contract.MustInclude[0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not hidden(husband)", storylet.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePairOnlyWindowFrames_AreNotGatedOnTheHusband()
    {
        // Only the husband-premise frame is gated. The guest/party frames premise on the room, not on him, so a concealed
        // husband does not make them absurd and the gate must not leak into them.
        foreach (var id in new[] { "frame.window.opens.last-guest", "frame.window.ends.lock" })
        {
            var storylet = Load(id);
            Assert.DoesNotContain("not hidden(husband)", storylet.Preconditions, StringComparison.Ordinal);
        }
    }

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }
}
