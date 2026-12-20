using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE FINISH OUTCOME SPACE (D-219, 2026-12-07 — the holistic review's item 3). The operator's outcome spec: "the man's
/// orgasm can land: inside her (creampie), on her body somewhere (tits, ass, stomach, outside her pussy, pearl necklace),
/// in her mouth, or on her face … if the sex is penetrative, he either comes inside her or pulls out"; "the finish him
/// … needs to be a lot more dynamic and be situation dependent". The library (16 finish-locations, 11 resolve beats)
/// already existed; the work is the state-driven routing. These tests pin one decision each:
/// <list type="number">
/// <item><c>Pull-out</c> is a penetration-only landing — a manual, grinding or oral finish can never "pull out";</item>
/// <item>a finish lands only on a place its open act family lists, so the non-penetrative acts reach the body, the mouth
/// and the face and nothing else;</item>
/// <item>the body/mouth/face families are all REACHABLE in a state that admits them (round 4 landed <c>Pull-out</c>
/// every time, the only non-submission tier-3 move that listed the open family);</item>
/// <item>the facial is offered when the state admits it — the pre-finish ejaculation intensity ≥ 30
/// (<see cref="FinishMoveSelector.FacialIntensity"/>), the dominance line, and no hard limit against it — and not
/// otherwise;</item>
/// <item>the intensity the gate reads is the actor's PRE-finish <c>sex.ejaculationIntensity</c>, never the
/// <c>memory.lastFinishIntensity</c> the finish itself writes (which would refuse the first facial of every night and
/// allow every later one);</item>
/// <item>one state lands different places across draws — the landing is a tier-weighted draw over the permitted set, not
/// a fixed "highest tier wins".</item>
/// </list>
/// </summary>
public sealed class FinishOutcomeSpaceTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";

    /// <summary>The step draws the selector can be handed, a fixed grid so every reachability claim is exhaustive enough.</summary>
    private static readonly double[] Draws =
    [
        0.00, 0.05, 0.10, 0.15, 0.20, 0.25, 0.30, 0.35, 0.40, 0.45,
        0.50, 0.55, 0.60, 0.65, 0.70, 0.75, 0.80, 0.85, 0.90, 0.95, 0.99,
    ];

    /// <summary>DECISION 1: the withdrawal is a penetration, so a non-penetrative finish can never record Pull-out.</summary>
    [Fact]
    public void PullOut_IsAPenetrationOnlyLanding()
    {
        var his = HisMoves();
        var pullOut = his.Single(move => move.Key == "Pull-out");
        Assert.Single(pullOut.Acts);
        Assert.Equal("penetrative", pullOut.Acts[0]);
        Assert.Equal("penetration", pullOut.Requires);

        foreach (var family in new[] { "manual", "grinding", "oral" })
        {
            foreach (var draw in Draws)
            {
                // Even past the dominance line (the state that can take every submission landing), the family decides.
                Assert.NotEqual("Pull-out", Choose(his, family, draw, overrideLine: true).Move.Key);
            }
        }

        // From a penetration it is one of the landings the draw can reach.
        Assert.Contains(Draws, draw => Choose(his, "penetrative", draw, overrideLine: true).Move.Key == "Pull-out");
    }

    /// <summary>
    /// DECISION 2: a landing is offered only on a place whose own <c>Acts:</c> field lists the open act's family. Only the
    /// three penetration-born landings are family-bound (Creampie, In Ass, Pull-out); the body, the mouth and the face are
    /// body parts like any other (D-220, operator: "should be no reason why mouth and face landing can not land for any
    /// position, it should be not different than any other body part"), so every act family reaches them.
    /// </summary>
    [Fact]
    public void AFinish_LandsOnlyOnAPlaceItsOwnFamilyLists_AndEveryFamilyReachesTheHeadAndBody()
    {
        var his = HisMoves();
        foreach (var family in new[] { "manual", "grinding", "oral" })
        {
            foreach (var draw in Draws)
            {
                var choice = Choose(his, family, draw, overrideLine: true);
                Assert.Equal(family, choice.ActFamily);
                Assert.Contains(family, choice.Move.Acts);
                Assert.DoesNotContain(choice.Move.Key, new[] { "Creampie", "In Ass", "Pull-out" });
            }
        }

        // D-465: the mouth and the body after EVERY family, but the facial is an intense landing: it follows only oral
        // or penetrative. A handjob / grind can never land on her face, however dominant he is.
        foreach (var family in new[] { "manual", "grinding", "oral", "penetrative" })
        {
            Assert.Contains(Draws, draw => IsMouth(Choose(his, family, draw, overrideLine: true).Move.Key));
            Assert.Contains(Draws, draw => IsBody(Choose(his, family, draw, overrideLine: true).Move.Key));
        }

        foreach (var family in new[] { "oral", "penetrative" })
        {
            Assert.Contains(Draws, draw => IsFacial(Choose(his, family, draw, overrideLine: true).Move.Key));
        }

        Assert.DoesNotContain(Draws, draw => IsFacial(Choose(his, "manual", draw, overrideLine: true).Move.Key));
        Assert.DoesNotContain(Draws, draw => IsFacial(Choose(his, "grinding", draw, overrideLine: true).Move.Key));
    }

    /// <summary>
    /// DECISION 2b: after a penetration the man either finishes inside her or pulls out, and HER LIMIT is what decides —
    /// a hard <c>creampie</c> limit leaves the withdrawal (or a body landing) and never the creampie. That is the "pull-out
    /// decision" as state: not a separate switch, the same limit mechanism the rest of the selector uses.
    /// </summary>
    [Fact]
    public void ANoCreampieLimit_TurnsThePenetrativeFinishIntoAPullOut()
    {
        var his = HisMoves();
        var noCreampie = new List<Limit> { new("creampie", Hard: true) };

        foreach (var draw in Draws)
        {
            Assert.NotEqual("Creampie", Choose(his, "penetrative", draw, overrideLine: true, limits: noCreampie).Move.Key);
        }

        Assert.Contains(Draws, draw => Choose(his, "penetrative", draw, overrideLine: true, limits: noCreampie).Move.Key == "Pull-out");
    }

    /// <summary>
    /// DECISION 3: the body, the mouth and the face are all reachable when the state admits them. Round 4's every finish
    /// was Pull-out because the selector took the highest tier and Pull-out was the only non-submission tier-3 move that
    /// listed the open family; with the withdrawal penetration-only the tier-weighted draw reaches every family the state
    /// permits.
    /// </summary>
    [Fact]
    public void TheBodyTheMouthAndTheFace_AreAllReachable()
    {
        var his = HisMoves();

        Assert.Contains(Draws, draw => IsBody(Choose(his, "manual", draw, overrideLine: true).Move.Key));
        Assert.DoesNotContain(Draws, draw => IsFacial(Choose(his, "manual", draw, overrideLine: true).Move.Key));
        Assert.Contains(Draws, draw => IsFacial(Choose(his, "oral", draw, overrideLine: true).Move.Key));
        Assert.Contains(Draws, draw => IsMouth(Choose(his, "oral", draw, overrideLine: true).Move.Key));
        Assert.Contains(Draws, draw => Choose(his, "grinding", draw, overrideLine: true).Move.Key == "On Ass");
        Assert.Contains(Draws, draw => IsBody(Choose(his, "grinding", draw, overrideLine: true).Move.Key));

        // D-222 (operator: "the man can be dominant or not"): a man below the dominance line reaches the body AND the head —
        // the line changes how the landing reads (he asks / she gives, or she asks), never whether it is available.
        Assert.Contains(Draws, draw => IsBody(Choose(his, "manual", draw, overrideLine: false).Move.Key));
        Assert.Contains(Draws, draw => IsFacial(Choose(his, "oral", draw, overrideLine: false).Move.Key));
        Assert.Contains(Draws, draw => IsMouth(Choose(his, "manual", draw, overrideLine: false).Move.Key));
    }

    /// <summary>
    /// DECISION 4: the facial family is eligible exactly when the state admits it — enough volume, the dominance line,
    /// and no hard limit. Each of the three inputs is shown to close the family on its own.
    /// </summary>
    [Fact]
    public void TheFacial_IsOfferedOnlyWhenTheStateAdmitsIt()
    {
        var his = HisMoves();

        // Enough volume: the authored 30 is the floor of the facial/pearl landings.
        Assert.Contains(Draws, draw => IsFacial(Choose(his, "oral", draw, overrideLine: true, intensity: 30m).Move.Key));
        Assert.DoesNotContain(Draws, draw => IsFacial(Choose(his, "oral", draw, overrideLine: true, intensity: 29m).Move.Key));

        // D-222: the dominance line no longer withholds the facial — without it the landing is GIVEN (will/Asks) or ASKED
        // for by her, never taken. The hard limit and the volume gate above are what still close it.
        var given = Draws
            .Select(draw => Choose(his, "oral", draw, overrideLine: false, arousal: 60m))
            .First(choice => IsFacial(choice.Move.Key));
        Assert.False(given.Overridden);
        Assert.Equal("will", given.Willingness);
        Assert.Equal("Asks", given.Control);

        // Her hard limit is absolute, and it covers the facial aliases through their target.
        var forbidden = new List<Limit> { new("on-face", Hard: true) };
        Assert.DoesNotContain(
            Draws,
            draw => IsFacial(Choose(his, "oral", draw, overrideLine: true, limits: forbidden).Move.Key));
    }

    /// <summary>
    /// DECISION 5: the intensity the facial gate reads is the actor's PRE-finish <c>sex.ejaculationIntensity</c>.
    /// <c>memory.lastFinishIntensity</c> is written BY the finish (a constant 30 today), so a gate that read it would
    /// refuse the first facial of every night and allow every later one — the dormancy the review found. This test builds
    /// the two states that tell the two sources apart.
    /// </summary>
    [Fact]
    public void TheFacialGate_ReadsThePreFinishIntensity_NotTheFinishMemory()
    {
        var his = HisMoves();

        // A man with the volume (30) who has never finished (memory 0) can land a facial.
        Assert.Contains(Draws, draw => FacialFromState(his, intensity: 30m, finishMemory: 0m, draw));

        // A man without the volume (29) whose last finish wrote a 100 memory still cannot.
        Assert.DoesNotContain(Draws, draw => FacialFromState(his, intensity: 29m, finishMemory: 100m, draw));
    }

    /// <summary>
    /// DECISION 6: the landing is a DRAW over the permitted set, not a fixed family. One state, several places — that is
    /// the "the finish is the same" defect (D-217) closing, and it is what lets a night show a body landing and a facial.
    /// </summary>
    [Fact]
    public void TheSameState_LandsDifferentPlacesAcrossDraws()
    {
        var his = HisMoves();
        var places = Draws.Select(draw => Choose(his, "oral", draw, overrideLine: true).Move.Key).Distinct().ToList();

        Assert.True(places.Count >= 4, "one state must reach at least four landings, got: " + string.Join(", ", places));
        Assert.Contains(places, IsBody);
        Assert.Contains(places, IsFacial);
    }

    /// <summary>The size of the search: the weighted draw is over every permitted move, so the top tier cannot starve the rest.</summary>
    [Fact]
    public void TheDraw_IsWeightedByTier_SoTheHigherTheExplicitnessTheLikeliestLanding()
    {
        var his = HisMoves();
        var draws = Enumerable.Range(0, 1000).Select(index => index / 1000.0).ToList();

        var body = draws.Count(draw => IsBody(Choose(his, "oral", draw, overrideLine: true).Move.Key));
        var facial = draws.Count(draw => IsFacial(Choose(his, "oral", draw, overrideLine: true).Move.Key));
        var tits = draws.Count(draw => Choose(his, "oral", draw, overrideLine: true).Move.Key == "On Tits");

        // Every permitted move keeps a share — the old "highest tier wins" left the body landings at zero whenever the
        // dominance line held — and the tier is still the weight: one tier-4 landing is likelier than any tier-2 one.
        Assert.True(body > 0 && facial > 0, $"body {body}, facial {facial}");
        Assert.True(facial > tits, $"the higher tier is still the likelier landing: facial {facial}, tits {tits}");
    }

    /// <summary>
    /// D-220 (2026-12-07, operator: "different reactions from the wife role (reluctant, eager, begging for it)"): the
    /// register uses the pack's whole <c>finish-receptivity</c> scale. The old mapping stopped at Enthusiastic, so
    /// <c>Begging</c> — the level the vocabulary leads with — was unreachable, and every facial/mouth landing read the same
    /// regardless of how far gone she was.
    /// </summary>
    [Fact]
    public void TheWifeRegister_UsesTheWholeScale_IncludingBegging()
    {
        var his = HisMoves();

        Assert.Equal("Begging", Choose(his, "manual", 0.0, overrideLine: false, arousal: 90m).Receptivity);
        Assert.Equal("Enthusiastic", Choose(his, "manual", 0.0, overrideLine: false, arousal: 72m).Receptivity);
        Assert.Equal("Eager", Choose(his, "manual", 0.0, overrideLine: false, arousal: 55m).Receptivity);
        Assert.Equal("Accepting", Choose(his, "manual", 0.0, overrideLine: false, arousal: 42m).Receptivity);

        // Overridden (a submission landing he took), the same arousal reads lower — the page does not pretend she wanted it.
        Assert.Equal("Accepting", FirstOverridden(his, 72m).Receptivity);
        Assert.Equal("Tolerating", FirstOverridden(his, 55m).Receptivity);
        Assert.Equal("Reluctant", FirstOverridden(his, 45m).Receptivity);
    }

    /// <summary>
    /// D-220: the man's control and her register reach the PAGE. The finish fact records <c>control</c> and
    /// <c>receptivity</c>, but the contract used to say only "he takes it / he does not"; the level's own authored words
    /// ("On your knees. Open your mouth.") are what make a commanding facial read differently from a deferential one.
    /// </summary>
    [Fact]
    public void TheFinishContract_StagesHisControlAndHerRegister()
    {
        var storylet = LoadStorylet("finish.him");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = Wife,
                ["other"] = Dean,
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                [Wife] = AgentControl.Engine,
                [Dean] = AgentControl.Engine,
            },
            Finish: new FinishChoice(
                new FinishMove("finish-locations", "On Face", ["manual", "oral", "penetrative", "grinding"], "ejaculationIntensity>=30", 4, true, "him", null, "Open Mouth"),
                "manual",
                "comply",
                "Commands",
                "Reluctant",
                "Open Mouth",
                false,
                true),
            FinishControlDetail: "On your knees. Open your mouth. Don't move.",
            FinishReceptivityDetail: "She hesitates but does not stop him."));

        var clauses = string.Join(" | ", contracts.Positions[0].Contract.MustInclude);
        Assert.Contains("His control at the finish (Commands)", clauses, StringComparison.Ordinal);
        Assert.Contains("On your knees. Open your mouth.", clauses, StringComparison.Ordinal);
        Assert.Contains("How she takes it (Reluctant)", clauses, StringComparison.Ordinal);
        Assert.Contains("She hesitates but does not stop him.", clauses, StringComparison.Ordinal);
        Assert.Contains("across her face", clauses, StringComparison.Ordinal);
    }

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var storylet = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, storylet);
    }
    /// <summary>The first draw whose landing is one he took past the dominance line (a submission move).</summary>
    private static FinishChoice FirstOverridden(IReadOnlyList<FinishMove> moves, decimal arousal)
        => Draws
            .Select(draw => Choose(moves, "manual", draw, overrideLine: true, arousal: arousal, thrill: 40m, selfRegard: 45m))
            .First(choice => choice.Overridden);
    /// <summary>
    /// D-222 (operator: "the wife can ask for it … I do want that as an option"): the three willingnesses. At the begging
    /// level SHE is the one asking, so the choice records <c>willingness: 'ask'</c> and <c>control: 'her'</c>; past the
    /// line he takes it (<c>comply</c>, Leads/Commands); otherwise he asks and she gives it (<c>will</c>, Asks).
    /// </summary>
    [Fact]
    public void TheWifeCanAskForIt()
    {
        var his = HisMoves();

        // SHE ASKS: her register is Begging, so the initiative is hers — with or without the dominance line.
        var herAsk = Choose(his, "manual", 0.0, overrideLine: false, arousal: 90m);
        Assert.Equal("ask", herAsk.Willingness);
        Assert.Equal("her", herAsk.Control);
        Assert.Equal("Begging", herAsk.Receptivity);
        Assert.False(herAsk.Overridden);

        var herAskAgainstADominantMan = Choose(his, "manual", 0.0, overrideLine: true, arousal: 90m);
        Assert.Equal("ask", herAskAgainstADominantMan.Willingness);
        Assert.Equal("her", herAskAgainstADominantMan.Control);

        // HE TAKES: past the line, a submission landing is comply and Leads/Commands.
        var taken = Draws
            .Select(draw => Choose(his, "manual", draw, overrideLine: true, arousal: 60m, thrill: 40m, selfRegard: 45m))
            .First(choice => choice.Overridden);
        Assert.Equal("comply", taken.Willingness);
        Assert.Contains(taken.Control, new[] { "Leads", "Commands" });

        // SHE GIVES: below the line, he asks and she consents.
        var given = Choose(his, "manual", 0.0, overrideLine: false, arousal: 60m);
        Assert.Equal("will", given.Willingness);
        Assert.Equal("Asks", given.Control);
    }

    /// <summary>D-222: the ask reaches the page as its own direction, so the landing cannot read as taken from her.</summary>
    [Fact]
    public void TheFinishContract_SaysWhenSheAsks()
    {
        var storylet = LoadStorylet("finish.him");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = Wife,
                ["other"] = Dean,
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                [Wife] = AgentControl.Engine,
                [Dean] = AgentControl.Engine,
            },
            Finish: new FinishChoice(
                new FinishMove("finish-locations", "On Face", ["manual", "oral", "penetrative", "grinding"], "ejaculationIntensity>=30", 4, true, "him", null, null),
                "manual",
                "ask",
                "her",
                "Begging",
                null,
                false,
                false)));

        var clauses = string.Join(" | ", contracts.Positions[0].Contract.MustInclude);
        Assert.Contains("Who asks for it: SHE does.", clauses, StringComparison.Ordinal);
        Assert.Contains("across her face", clauses, StringComparison.Ordinal);
    }
    private static bool IsBody(string key)
        => key is "On Tits" or "On Stomach" or "On Back" or "On Ass" or "On Pussy" or "On Thighs" or "On Feet" or "Pearl Necklace";

    private static bool IsMouth(string key) => key is "In Mouth Swallow" or "In Mouth No Swallow";

    private static bool IsFacial(string key) => key is "On Face" or "Facial Open Mouth" or "Facial Eyes Closed";

    private static FinishChoice Choose(
        IReadOnlyList<FinishMove> moves,
        string actFamily,
        double draw,
        bool overrideLine,
        decimal intensity = 60m,
        IReadOnlyList<Limit>? limits = null,
        decimal arousal = 85m,
        decimal thrill = 60m,
        decimal selfRegard = 55m)
        => FinishMoveSelector.Select(new FinishMoveRequest(
            moves,
            actFamily,
            HerArousal: arousal,
            HerThrill: thrill,
            HerSelfRegard: selfRegard,
            HerAssertiveness: 40m,
            HisAssertiveness: overrideLine ? 100m : 40m,
            HisEjaculationIntensity: intensity,
            HerLimits: limits ?? [],
            Draw: draw));


    private static bool FacialFromState(
        IReadOnlyList<FinishMove> moves,
        decimal intensity,
        decimal finishMemory,
        double draw)
    {
        var request = FinishMoveSelector.ForState(Agents(intensity, finishMemory), "6b", moves, draw);
        return request is not null && IsFacial(FinishMoveSelector.Select(request).Move.Key);
    }

    private static List<AgentRuntime> Agents(decimal intensity, decimal finishMemory)
    {
        var wife = DramaFixtures.Agent(Wife, DramaRoles.Wife, arousal: 85m);
        wife.Dims["affect.thrill"] = 60m;
        wife.Dims["disposition.selfRegard"] = 55m;
        wife.Dims["disposition.assertiveness"] = 40m;

        var other = DramaFixtures.Agent(Dean, DramaRoles.Other, arousal: 85m);
        other.Dims["disposition.assertiveness"] = 100m;
        other.Dims["sex.ejaculationIntensity"] = intensity;
        other.Dims["memory.lastFinishIntensity"] = finishMemory;

        return [wife, other];
    }

    private static IReadOnlyList<FinishMove> HisMoves()
        => FinishVocabulary.Parse(ReadVocabulary(FinishVocabulary.HisListId));

    private static Vocabulary ReadVocabulary(string listId)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Vocabulary");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, listId + ".md")));
        return Assert.IsType<Vocabulary>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
