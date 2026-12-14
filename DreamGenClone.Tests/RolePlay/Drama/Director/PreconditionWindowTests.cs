using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// 2026-12-02 (the b27823f8 read): a private act is judged where it takes the pair, not where they stand. The window arm
/// asks for the privacy the act's own relocation creates; judged against the origin room it refused the act in exactly
/// the state the move exists for. These proofs pin the arm's shape and the strip that lets the destination satisfy it;
/// the selector-level behaviour is the step path's, and the acceptance is a night.
/// </summary>
public sealed class PreconditionWindowTests
{
    [Fact]
    public void TheBareGrind_CarriesTheArm_AndLosesItForADestinationEvaluation()
    {
        var payload = Load("act.grind.bare");

        Assert.True(PreconditionWindow.HasArm(payload.Preconditions));
        var stripped = PreconditionWindow.WithoutArm(payload.Preconditions);

        Assert.DoesNotContain("slipped-away", stripped, StringComparison.Ordinal);
        Assert.DoesNotContain("'cover'", stripped, StringComparison.Ordinal);
        // The rest of the gate survives the strip and is still a readable expression.
        Assert.NotNull(CelParser.Parse(stripped));
        Assert.Contains("boundary-asserted", stripped, StringComparison.Ordinal);
    }

    [Fact]
    public void AnActWithoutTheArm_IsUnchanged()
    {
        var payload = Load("act.grind.through-cloth");

        Assert.False(PreconditionWindow.HasArm(payload.Preconditions));
        Assert.Equal(payload.Preconditions, PreconditionWindow.WithoutArm(payload.Preconditions));
    }

    [Fact]
    public void EveryPrivateAct_CarriesTheArmItsRelocationNeeds()
    {
        // The invariant the strip relies on: a private-relocating act has the arm, and the strip removes exactly it.
        foreach (var id in new[] { "act.grind.bare", "act.grind.her", "act.manual.her", "act.oral.her" })
        {
            var payload = Load(id);
            Assert.True(PreconditionWindow.HasArm(payload.Preconditions), $"{id} should carry the window arm");
            Assert.DoesNotContain(
                "privacy >= 50",
                PreconditionWindow.WithoutArm(payload.Preconditions),
                StringComparison.Ordinal);
        }
    }

    private static Storylet Load(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
