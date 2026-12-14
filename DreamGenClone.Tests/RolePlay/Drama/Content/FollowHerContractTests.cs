using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-286 (2026-12-09, session `a3290526` step 22): the follow's contract was written for a house chase — "Staged: she
/// has left and he follows ... the way through the house" — while the beat's own state is `move_to(other, wife)`: the
/// wife is already in the place the beat is set in, and he comes TO HER. The writer staged her leaving the garden and
/// him following her inside, the verifier refused it on the Staged clause and on the arrival clause, and a background
/// guest (Marcus) carried the beat's attention. The fix makes the contract place-agnostic, direction-explicit and
/// non-hard: no "Staged:" prefix (the verifier promotes a missed "Staged:" clause to the HARD Staging class), no "through
/// the house", and the follow must END where she is.
/// </summary>
public sealed class FollowHerContractTests
{
    [Fact]
    public void TheFollowContract_IsPlaceAgnostic_AndNotAHardStagedClause()
    {
        var payload = Load("om.follow-her");
        var clause = Assert.Single(payload.Contract.MustInclude);

        // A narrative instruction may not borrow the staging's hard-class prefix; the verifier promotes a missed "Staged:"
        // clause to [Staging] and refuses the beat.
        Assert.DoesNotContain("Staged:", clause, StringComparison.Ordinal);

        // The old wording assumed a house; the beat plays in the place she is already in.
        Assert.DoesNotContain("through the house", clause, StringComparison.OrdinalIgnoreCase);

        // The direction the state enforces: he goes to HER, and the follow ends where she is.
        Assert.Contains("where she is now", clause, StringComparison.Ordinal);
        Assert.Contains("ends where she is", clause, StringComparison.Ordinal);

        // She does not leave the beat's place and make him follow her elsewhere.
        Assert.Contains(payload.Contract.MustNot, item => item.Contains("leaving the place", StringComparison.Ordinal));

        // A background guest may not carry the beat's move or take her attention.
        Assert.Contains(payload.Contract.MustNot, item => item.Contains("background guest", StringComparison.Ordinal));
    }

    [Fact]
    public void TheFollowStillMovesHimToHer_AndRecordsTheFollow()
    {
        var payload = Load("om.follow-her");
        Assert.Contains(payload.Effects, effect => effect.Contains("move_to('other', 'wife')", StringComparison.Ordinal));
        Assert.Contains(payload.Effects, effect => effect.Contains("fact('following'", StringComparison.Ordinal));
        Assert.Contains("not together(other, wife)", payload.Preconditions, StringComparison.Ordinal);
    }

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
