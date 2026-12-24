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

    [Fact]
    public void MissingAgentDimension_FailsWithTheAgentAndDimensionNamed()
    {
        var state = State(compersion: 10m, attentiveness: 25m, wifeLibido: 30m, husbandLibido: 30m, trust: 0m, resentment: 0m);
        state.Agents["becky"].Dims.Remove("sex.libido");

        var error = Assert.Throws<DramaConfigurationException>(() => OpeningSituation.Clause(state, Bindings));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("becky", error.Message, StringComparison.Ordinal);
        Assert.Contains("sex.libido", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingRequiredDyad_FailsWithTheDyadAndDimensionNamed()
    {
        var state = State(compersion: 10m, attentiveness: 25m, wifeLibido: 30m, husbandLibido: 30m, trust: 0m, resentment: 0m);
        state.Dyads.Clear();

        var error = Assert.Throws<DramaConfigurationException>(() => OpeningSituation.Clause(state, Bindings));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(StateCelView.CoupleKey("ken", "becky"), error.Message, StringComparison.Ordinal);
        Assert.Contains("trust", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingRequiredDyadDimension_FailsWithTheDyadAndDimensionNamed()
    {
        var state = State(compersion: 10m, attentiveness: 25m, wifeLibido: 30m, husbandLibido: 30m, trust: 0m, resentment: 0m);
        var key = StateCelView.CoupleKey("ken", "becky");
        state.Dyads[key].Dims.Remove("trust");

        var error = Assert.Throws<DramaConfigurationException>(() => OpeningSituation.Clause(state, Bindings));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(key, error.Message, StringComparison.Ordinal);
        Assert.Contains("trust", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(DramaRoles.Wife)]
    [InlineData(DramaRoles.Husband)]
    public void GenuinelyAbsentRole_StillProducesNoClause(string absentRole)
    {
        var bindings = Bindings
            .Where(pair => pair.Key != absentRole)
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

        Assert.Null(OpeningSituation.Clause(
            State(compersion: 10m, attentiveness: 25m, wifeLibido: 30m, husbandLibido: 30m, trust: 0m, resentment: 0m),
            bindings));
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
        var live = StatedIntention.Live(DramaFixtures.View(state), 2);
        Assert.NotNull(live);
        Assert.Equal("becky", live.AgentId);
        Assert.Equal("ken", live.AimedAtAgentId);
        Assert.Equal("push him first", live.What);
        Assert.Null(StatedIntention.Live(DramaFixtures.View(state), 3));
    }

    /// <summary>
    /// D-161 T0.3 (2026-12-02): the clause names what was promised and offers BOTH branches. Session 9373e52d step 9
    /// promised "I'll be right behind you"; step 10 bound Ken for unrelated reasons and the old single-branch clause never
    /// fired, so the break was never marked.
    /// </summary>
    [Fact]
    public void TheClause_NamesThePromiseAndBothBranches()
    {
        var commitment = new LiveCommitment("becky", "push him first", "ken");

        var clause = StatedIntention.Clause(commitment, "Becky", "Ken");

        Assert.Contains("NOT discharged", clause, StringComparison.Ordinal);
        Assert.Contains("push him first", clause, StringComparison.Ordinal);
        Assert.Contains("it is kept", clause, StringComparison.Ordinal);
        Assert.Contains("abandoned on the page", clause, StringComparison.Ordinal);
        Assert.Contains("Becky", clause, StringComparison.Ordinal);
        Assert.Contains("to Ken", clause, StringComparison.Ordinal);
    }

    /// <summary>
    /// A commitment is addressed only by a beat that binds EVERYONE it names. A promise given to someone names two agents;
    /// a self-directed intention names one.
    /// </summary>
    [Fact]
    public void NamedAgents_IncludesThePersonThePromiseWasGivenTo()
    {
        var promise = new LiveCommitment("becky", "push him first", "ken");
        Assert.Equal(["becky", "ken"], StatedIntention.NamedAgents(promise));

        var plan = promise with { AimedAtAgentId = null };
        Assert.Equal(["becky"], StatedIntention.NamedAgents(plan));
    }

    /// <summary>
    /// D-161 T0.3 (2026-12-02), the s10 case exactly: Ken promised "I'll be right behind you". The next beat bound Ken in
    /// the living room for its own reasons, and the old rule counted that as a discharge. Binding the declarer - or the
    /// person promised - alone is NOT addressing the promise.
    /// </summary>
    [Fact]
    public void Addresses_RequiresEveryNamedAgent_NotJustTheDeclarerOrTheTarget()
    {
        var promise = new LiveCommitment("ken", "watch her feet on the gravel", "becky");

        Assert.True(StatedIntention.Addresses(promise, ["ken", "becky"]));
        Assert.True(StatedIntention.Addresses(promise, ["becky", "ken", "guest-1"]));
        Assert.False(StatedIntention.Addresses(promise, ["ken"]));
        Assert.False(StatedIntention.Addresses(promise, ["becky"]));
        Assert.False(StatedIntention.Addresses(promise, []));

        // A self-directed plan is addressed by binding its one named agent.
        var plan = promise with { AimedAtAgentId = null };
        Assert.True(StatedIntention.Addresses(plan, ["ken"]));
        Assert.False(StatedIntention.Addresses(plan, ["becky"]));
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
