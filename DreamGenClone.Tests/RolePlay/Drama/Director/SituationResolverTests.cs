using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-186 (operator, 2026-12-04): a situation is the scenario type; the modes are the terms. The ten situations; the
/// resolvable ones here are the exhibition, the under-his-nose, the affair, the fling, the stag, the cuckold.
/// </summary>
public sealed class SituationResolverTests
{
    [Theory]
    [InlineData(SituationProximity.Gone, KnowledgeState.Unaware, SceneStance.Unaware, SituationDuration.Recurring, SituationVisibility.Covert, SituationType.Affair)]
    [InlineData(SituationProximity.Gone, KnowledgeState.Unaware, SceneStance.Unaware, SituationDuration.OneNight, SituationVisibility.Covert, SituationType.Fling)]
    [InlineData(SituationProximity.SameRoom, KnowledgeState.Unaware, SceneStance.Unaware, SituationDuration.Brief, SituationVisibility.Covert, SituationType.UnderHisNose)]
    [InlineData(SituationProximity.Nearby, KnowledgeState.Unaware, SceneStance.Unaware, SituationDuration.Brief, SituationVisibility.Covert, SituationType.UnderHisNose)]
    [InlineData(SituationProximity.Gone, KnowledgeState.Unaware, SceneStance.Unaware, SituationDuration.Brief, SituationVisibility.Public, SituationType.Exhibition)]
    [InlineData(SituationProximity.SameRoom, KnowledgeState.Open, SceneStance.Participates, SituationDuration.Recurring, SituationVisibility.Covert, SituationType.Stag)]
    [InlineData(SituationProximity.SameRoom, KnowledgeState.Open, SceneStance.Excluded, SituationDuration.Recurring, SituationVisibility.Covert, SituationType.Cuckold)]
    public void TheSituationType_IsDerivedFromTheTerms(
        SituationProximity proximity,
        KnowledgeState knowledge,
        SceneStance stance,
        SituationDuration duration,
        SituationVisibility visibility,
        SituationType expected)
    {
        var terms = new SituationTerms(SituationType.UnderHisNose, proximity, knowledge, stance, duration, visibility);
        Assert.Equal(expected, SituationResolver.Of(terms));
    }
}
