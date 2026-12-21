using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-156 (operator ruling 2026-12-01): THE COUPLE PUTS IT TO HIM. Two situations, and only one existed - the other man
/// asking the wife directly to cheat (<c>om.claim</c>, which D-154 retires once the arrangement is accepted) had no
/// sanctioned mirror. These proofs pin the new pair of offer acts (<c>stag.husband-offers</c>, <c>stag.wife-offers</c>):
/// the couple asks HIM once the arrangement is accepted between them, HIS answer is the beat's decided uncertainty (a
/// Commitment check on the other man, resolved from HIS numbers), and every sanctioned mode that follows - the watch,
/// the join, the arranged vantage, the group - waits for his yes. Measured origin: session <c>882f9755</c> step 6 - the
/// couple had accepted and the operator expected "she was supposed to ask dean", and no beat asked him.
/// </summary>
public sealed class StagOfferTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void TheOfferActs_Exist_AndAskHimOnceTheCoupleHasAccepted()
    {
        foreach (var id in new[] { "stag.husband-offers", "stag.wife-offers" })
        {
            var act = Act(id);

            // The family's own beat: theme-tagged, and the couple's arrangement (the knowledge pair) already made.
            Assert.Contains("theme:stag-vixen", act.Tags, StringComparer.Ordinal);
            Assert.Contains("exists(fact('encouragement-known', {a: husband, b: wife}))", act.Preconditions, StringComparison.Ordinal);
            Assert.Contains("exists(fact('accepted', {a: husband, b: wife}))", act.Preconditions, StringComparison.Ordinal);

            // One-shot, like every act here: an answered proposition is never re-asked in the same night.
            Assert.Contains("not exists(fact('offer-answered', {a: other, b: wife}))", act.Preconditions, StringComparison.Ordinal);

            // HIS answer is the beat: the check is his, its class is his decision, and the ask presumes nothing.
            var check = Assert.Single(act.Checks);
            Assert.Equal("other", check.SubjectRole);
            Assert.Equal(OutcomeClass.Commitment, check.Class);
            Assert.Equal(2, check.Outcomes.Count);
        }

        // The two situations stay distinct: the ask comes from the husband or from the wife, and both bind all three.
        Assert.Equal("husband", Act("stag.husband-offers").Initiator.Role);
        Assert.Equal("wife", Act("stag.wife-offers").Initiator.Role);
    }

    [Fact]
    public void HisAnswer_IsDecidedFromHisOwnNumbers()
    {
        foreach (var id in new[] { "stag.husband-offers", "stag.wife-offers" })
        {
            var check = Assert.Single(Act(id).Checks);

            // HIS draw to her, HIS trust in the husband (the C5-wired channel), HIS appetite. Never the couple's wish.
            Assert.Contains("dyad(other, wife).attraction", check.Propensity, StringComparison.Ordinal);
            Assert.Contains("dyad(other, husband).trust", check.Propensity, StringComparison.Ordinal);
            Assert.Contains("agent(other).sex.libido", check.Propensity, StringComparison.Ordinal);

            // The two branches write the one fact the whole sanctioned family gates on.
            Assert.Contains(
                check.Outcomes[0].Effects,
                effect => effect.Contains("fact('offer-answered', {a: other, b: wife, c: husband, answer: 'accepted'}", StringComparison.Ordinal));
            Assert.Contains(
                check.Outcomes[1].Effects,
                effect => effect.Contains("fact('offer-answered', {a: other, b: wife, c: husband, answer: 'declined'}", StringComparison.Ordinal));
            Assert.Equal("lands", check.Outcomes[0].Id);
            Assert.Equal("falls-flat", check.Outcomes[1].Id);
        }
    }

    [Fact]
    public void TheAsk_IsReachableFromTheAcceptedState_AndOnlyOnce()
    {
        foreach (var id in new[] { "stag.husband-offers", "stag.wife-offers" })
        {
            // The couple has accepted and the three are in one room: the ask is live, BEFORE any intimacy (the ask
            // comes first - the acts follow his answer).
            var accepted = OfferState(answered: false, encounter: false);
            Assert.True(Evaluate(Act(id).Preconditions, accepted), id + " must be reachable once the couple has accepted");

            // Without the couple's arrangement there is nothing to put to him.
            var notAccepted = OfferState(coupleAccepted: false, answered: false, encounter: false);
            Assert.False(Evaluate(Act(id).Preconditions, notAccepted), id + " must not fire before the arrangement exists");

            // An answered proposition is never re-asked in the same night - his yes or his no both close it.
            Assert.False(
                Evaluate(Act(id).Preconditions, OfferState(answered: true, answer: "accepted", encounter: false)),
                id + " must not re-ask after his yes");
            Assert.False(
                Evaluate(Act(id).Preconditions, OfferState(answered: true, answer: "declined", encounter: false)),
                id + " must not re-ask after his no");
        }
    }

    /// <summary>
    /// THE MODES ARE HIS TO ACCEPT (the D-156 half of the ruling): the watch, the join, the arranged vantage and the
    /// group are all refused before his answer and all open with it. The before/after is the whole point - the couple's
    /// accepted arrangement asked the question, and only his journaled yes opens the family. The watch and the join are
    /// mutually exclusive bands by construction (STAG-COMPLETE's mode rule), so each is proved in its own band.
    /// </summary>
    [Fact]
    public void TheSanctionedModes_WaitForHisYes()
    {
        var gated = new (string Id, string Mode)[]
        {
            ("stag.watches", "watches"),
            ("stag.joins", "joins"),
            ("facilitate.arrange-to-watch", "watches"),
            ("group.husband-joins", "joins"),
        };

        foreach (var (id, mode) in gated)
        {
            var precondition = Act(id).Preconditions;
            Assert.Contains(
                "exists(fact('offer-answered', {a: other, b: wife, answer: 'accepted'})",
                precondition,
                StringComparison.Ordinal);

            // BEFORE: everything else the mode needs is in place - the couple accepted, the encounter is under way,
            // his (the husband's) numbers are in the band - and the mode is still refused, because HE has not answered.
            var before = OfferState(answered: false, mode: mode);
            Assert.False(Evaluate(precondition, before), id + " must wait for his answer");

            // AFTER: one journaled yes and the mode is live.
            var after = OfferState(answered: true, mode: mode);
            Assert.True(Evaluate(precondition, after), id + " must open with his yes");
        }
    }

    /// <summary>
    /// His DECLINE closes the family for the night without breaking the session: every mode stays refused on the
    /// declined answer (the pair asked, he said no, the modes do not fire) - a refused proposition is a state, not an
    /// error. The session finds its beats elsewhere; the sanctioned family is simply not on offer.
    /// </summary>
    [Fact]
    public void HisDecline_ClosesTheFamilyWithoutBreakingAnything()
    {
        foreach (var mode in new[] { "watches", "joins" })
        {
            var declined = OfferState(answered: true, answer: "declined", mode: mode);

            Assert.False(Evaluate(Act("stag.watches").Preconditions, declined), "watches must stay closed on his no (" + mode + " band)");
            Assert.False(Evaluate(Act("stag.joins").Preconditions, declined), "joins must stay closed on his no (" + mode + " band)");
        }

        Assert.False(Evaluate(Act("facilitate.arrange-to-watch").Preconditions, OfferState(answered: true, answer: "declined", mode: "watches")));
        Assert.False(Evaluate(Act("group.husband-joins").Preconditions, OfferState(answered: true, answer: "declined", mode: "joins")));
    }

    // ── the fixture ────────────────────────────────────────────────────────────────────────────────────────────────

    private static Storylet Act(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        return (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    /// <summary>
    /// The D-156 state: the couple accepted (the knowledge pair), the stag theme is live, the three are in one room, the
    /// other man's proposition answer is whatever the proof needs, and the husband's numbers sit in the named mode's
    /// band (STAG-COMPLETE's own values: the watch band is voyeurism 70 / compersion 50 / tension 40, the join band is
    /// compersion 65 / tension 10). The encounter flag writes the intimacy-step the two modes read.
    /// </summary>
    private static FakeCelState OfferState(
        bool coupleAccepted = true,
        bool answered = false,
        string answer = "accepted",
        bool encounter = true,
        string mode = "joins")
    {
        var state = new FakeCelState();
        foreach (var agent in new[] { Wife, Other, Husband })
        {
            state.SetPresence(agent, "living-room");
        }

        state.AddFact(
            "theme-ignited",
            Args(("theme", "stag-vixen"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)),
            30);

        if (coupleAccepted)
        {
            state.AddFact("encouragement-known", Args(("a", Husband), ("b", Wife)), 30);
            state.AddFact("accepted", Args(("a", Husband), ("b", Wife)), 30);
        }

        if (answered)
        {
            state.AddFact(
                "offer-answered",
                Args(("a", Other), ("b", Wife), ("c", Husband), ("answer", answer)),
                50);
        }

        if (encounter)
        {
            state.AddFact("intimacy-step", Args(("a", Wife), ("b", Other), ("code", "1c"), ("scene", 1m)), 40);
        }

        // The husband's numbers, in the named mode's band (the mode rule's own proof values), humiliation well below
        // compersion either way.
        if (mode == "watches")
        {
            state.SetAgentDimension(Husband, "disposition.voyeurism", 70m);
            state.SetAgentDimension(Husband, "disposition.compersion", 50m);
            state.SetAgentDimension(Husband, "affect.tension", 40m);
        }
        else
        {
            state.SetAgentDimension(Husband, "disposition.voyeurism", 30m);
            state.SetAgentDimension(Husband, "disposition.compersion", 65m);
            state.SetAgentDimension(Husband, "affect.tension", 10m);
        }

        state.SetAgentDimension(Husband, "disposition.encouragement", 60m);
        state.SetAgentDimension(Husband, "disposition.humiliation", 10m);

        // The arrange-to-watch alternative gate and the group's own terms.
        state.SetAgentDimension(Wife, "need.sexual", 60m);
        state.SetDyadDimension(Wife, Husband, "love", 60m);

        // The other man's numbers (the check's own reading, for the proofs that evaluate the propensity).
        state.SetAgentDimension(Other, "sex.libido", 70m);
        state.SetDyadDimension(Other, Wife, "attraction", 80m);
        state.SetDyadDimension(Other, Husband, "trust", 60m);

        return state;
    }

    private static bool Evaluate(string precondition, FakeCelState state)
        => (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, Bindings());

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }
}
