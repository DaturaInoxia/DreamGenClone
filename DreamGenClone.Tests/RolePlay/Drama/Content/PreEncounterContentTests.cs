using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-443 slice 2 (2026-12-18): gaze and hand-brush are pre-encounter `content:flirt` beats, not ladder acts; the wife
/// has mirrored pre-encounter flirt / proposition / follow / lead beats.
/// </summary>
public sealed class PreEncounterContentTests
{
    [Theory]
    [InlineData("act.gaze")]
    [InlineData("act.hand-brush")]
    public void GazeAndHandBrush_ArePreEncounterFlirts_NotLadderActs(string id)
    {
        var storylet = LoadStorylet(id);

        Assert.Null(ActRungs.CodeOf(storylet));
        Assert.DoesNotContain("ladder", storylet.Tags);
        Assert.Contains("content:flirt", storylet.Tags);
        Assert.DoesNotContain(storylet.Effects, effect => effect.Contains("intimacy-step", StringComparison.Ordinal));
        Assert.DoesNotContain(storylet.Effects, effect => effect.Contains("act-register", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("wife.flirt")]
    [InlineData("wife.proposition")]
    [InlineData("wife.follow-him")]
    [InlineData("wife.lead")]
    [InlineData("wife.leading-question")]
    [InlineData("wife.pursue.patient")]
    [InlineData("wife.opportunity")]
    [InlineData("wife.read-the-room")]
    public void WifeHasPreEncounterInitiationBeats(string id)
    {
        var storylet = LoadStorylet(id);

        Assert.Equal("wife", storylet.Initiator.Role);
        Assert.Contains("content:flirt", storylet.Tags);
        Assert.DoesNotContain("ladder", storylet.Tags);
        Assert.DoesNotContain(storylet.Effects, effect => effect.Contains("intimacy-step", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("om.proposition")]
    [InlineData("wife.proposition")]
    public void FormalPropositions_AreEngineAdvanced_NotAuthoredCheckOutcomes(string id)
    {
        var storylet = LoadStorylet(id);

        Assert.Contains(AdvanceResponse.FormalTag, storylet.Tags);
        Assert.Empty(storylet.Checks);
        Assert.Contains(storylet.Effects, effect => effect.Contains("fact('asked'", StringComparison.Ordinal));
        Assert.DoesNotContain(storylet.Effects, effect => effect.Contains("desire-spoken", StringComparison.Ordinal));
        Assert.DoesNotContain(storylet.Effects, effect => effect.Contains("advance-refused", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("act.gaze")]
    [InlineData("act.hand-brush")]
    [InlineData("wife.flirt")]
    [InlineData("wife.lead")]
    [InlineData("wife.proposition")]
    [InlineData("wife.leading-question")]
    [InlineData("wife.pursue.patient")]
    [InlineData("wife.opportunity")]
    [InlineData("wife.read-the-room")]
    public void PreEncounterFlirts_AreEscalationThreadBeats(string id)
    {
        var storylet = LoadStorylet(id);

        Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(storylet));
    }

    [Theory]
    [InlineData("om.flirt")]
    [InlineData("om.proposition")]
    [InlineData("om.leading-question")]
    [InlineData("om.follow-her")]
    [InlineData("om.pursue")]
    public void OtherManMirrors_AreInTheSamePreEncounterGroup(string id)
    {
        var storylet = LoadStorylet(id);

        Assert.Contains("content:flirt", storylet.Tags);
    }

    private static Storylet LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
