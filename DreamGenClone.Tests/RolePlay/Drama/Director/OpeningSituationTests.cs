using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// B7 (2026-11-28, session 4b579265): the opening must describe THIS couple. The audit read two opposite casts - a voyeur
/// husband with an uninhibited high-libido wife, and an oblivious husband with libido 30 and trust 0 - and found the same
/// arrival-only opening: "sex 0, bed 0, tired 0, years 0, desire 0". A template was being satisfied, not a marriage described.
/// </summary>
public sealed class OpeningSituationTests
{
    private static readonly IReadOnlyDictionary<string, string> Bindings =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
            [DramaRoles.Husband] = "ken",
        };

    [Fact]
    public void AVoyeurHusband_GetsTheWatchingThatCannotBeMentioned()
    {
        var state = State(compersion: 70m, attentiveness: 90m, wifeLibido: 79m, husbandLibido: 65m, trust: 43m, resentment: 20m);

        var clause = OpeningSituation.Clause(state, Bindings);

        Assert.NotNull(clause);
        Assert.Contains("watching her", clause!, StringComparison.Ordinal);
        Assert.Contains("NEITHER of them saying so", clause!, StringComparison.Ordinal);
    }

    [Fact]
    public void ALibidoGap_IsStatedOutLoud()
    {
        var state = State(compersion: 20m, attentiveness: 40m, wifeLibido: 80m, husbandLibido: 30m, trust: 50m, resentment: 5m);

        var clause = OpeningSituation.Clause(state, Bindings);

        Assert.NotNull(clause);
        Assert.Contains("hungrier than he asks for", clause!, StringComparison.Ordinal);
    }

    [Fact]
    public void AnObliviousLowLibidoCast_GetsADifferentOpening()
    {
        var voyeur = OpeningSituation.Clause(
            State(compersion: 70m, attentiveness: 90m, wifeLibido: 79m, husbandLibido: 65m, trust: 43m, resentment: 20m),
            Bindings);
        var oblivious = OpeningSituation.Clause(
            State(compersion: 10m, attentiveness: 25m, wifeLibido: 30m, husbandLibido: 30m, trust: 0m, resentment: 0m),
            Bindings);

        Assert.NotEqual(voyeur, oblivious);
    }

    [Fact]
    public void AStateWithNothingSpecific_ProducesNoClauseAtAll()
    {
        // The generator never invents a generic sentence: a generic opening is the defect it exists to remove.
        Assert.Null(OpeningSituation.Clause(
            State(compersion: 10m, attentiveness: 25m, wifeLibido: 30m, husbandLibido: 30m, trust: 0m, resentment: 0m),
            Bindings));
    }

    /// <summary>
    /// B10 (2026-11-28): a stated intention is owed by the NEXT beat only, and the abandonment clause names the person whose
    /// intention was dropped. The audit lost exactly this thread - beat 8 promised the push, beat 9 ignored it.
    /// </summary>
    [Fact]
    public void AStatedIntention_IsLiveForTheNextBeatOnly()
    {
        var state = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            facts:
            [
                DramaFixtures.MakeFact(
                    "test:intention",
                    StatedIntention.FactType,
                    clockMinute: 10,
                    args: [("a", (object)"becky"), ("b", (object)"ken"), ("what", (object)"push him first")]),
            ]);

        // The fact sits on step 1: live at step 2, no longer owed at step 3.
        Assert.Equal("ken", StatedIntention.Target(DramaFixtures.View(state), 2));
        Assert.Null(StatedIntention.Target(DramaFixtures.View(state), 3));
    }

    [Fact]
    public void TheAbandonClause_NamesTheAbandonmentAsSomethingToStage()
    {
        var clause = StatedIntention.AbandonClause("Becky");

        Assert.Contains("NOT discharged", clause, StringComparison.Ordinal);
        Assert.Contains("abandoned on the page", clause, StringComparison.Ordinal);
        Assert.Contains("Becky", clause, StringComparison.Ordinal);
    }

    private static DramaState State(
        decimal compersion,
        decimal attentiveness,
        decimal wifeLibido,
        decimal husbandLibido,
        decimal trust,
        decimal resentment)
    {
        var state = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            dyads: [DramaFixtures.Dyad("becky", "ken")]);

        state.Agents["ken"].Dims["disposition.compersion"] = compersion;
        state.Agents["ken"].Dims["disposition.attentiveness"] = attentiveness;
        state.Agents["becky"].Dims["sex.libido"] = wifeLibido;
        state.Agents["ken"].Dims["sex.libido"] = husbandLibido;

        var key = StateCelView.CoupleKey("becky", "ken");
        state.Dyads[key].Dims["trust"] = trust;
        state.Dyads[key].Dims["resentment"] = resentment;
        return state;
    }
}
