using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// B-170 ACT-CATALOGUE (2026-11-27): THE ACTS ARE THE LADDER. Each act carries its own willingness gate -
/// <c>arousal &gt;= base * (0.5 + (boundary + conscience) / 2)</c> - and raises her arousal when performed, so the act she can do
/// is a function of the woman and what has already happened to her. A devoted, shy wife starts at a kiss and has to be warmed
/// round the cycle; a <c>wife.uninhibited</c> wife with boundary 7 can be drawn into a handjob or a blowjob with no preamble at
/// all, because her line barely scales the gate.
/// </summary>
public sealed class ActCycleTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void AShyWife_StartsAtTheKiss_AndNothingHotter()
    {
        // boundary 90, conscience 95 - the average 0.925 scales every gate up by ~1.43.
        var atThirty = Eligible(boundary: 90m, conscience: 95m, arousal: 30m);

        // Slice 1 (2026-12-18): act.gaze (1a) still plays, but it no longer opens the encounter; the kiss (1c) is the
        // first opening rung. The shy wife still gets the look and the kiss to take.
        // EROTIC-ARC PHASE 3 (2026-12-02): the look and the kiss are each offered in their three opposed registers at the
        // SAME rung code (1a / 1c), so the shy wife has a look and a kiss to take whether she is hesitant, hungry or
        // performative — the character picks which, and the rung is unchanged. The final batch completed the table, so
        // every eligible act now arrives as its base plus its three registers.
        Assert.Equal(
            [
                "act.gaze", "act.gaze.hesitant", "act.gaze.hungry", "act.gaze.performative",
                "act.kiss", "act.kiss.hesitant", "act.kiss.hungry", "act.kiss.performative",
            ],
            atThirty);
    }

    [Fact]
    public void AfterTwoKisses_TheClothedTouchOpens()
    {
        // The kiss raises her arousal by 8. She is not ready at 38; she is ready at 46. That is the cycle: the act she just did
        // is what earns the next one.
        Assert.DoesNotContain("act.touch.clothed", Eligible(boundary: 90m, conscience: 95m, arousal: 38m));
        Assert.Contains("act.touch.clothed", Eligible(boundary: 90m, conscience: 95m, arousal: 46m));
    }

    [Fact]
    public void APrivateAct_NeedsTheWindow_TheRouteIsNotTheActsAnyMore()
    {
        // D-379 S3 (2026-12-15): the exposed act no longer carries `relocation: private-if-needed` and a bare
        // `slipped-away` fact is no longer a window. The act is judged WHERE THE PAIR ARE: in a public room with a
        // visible third party, no cover and no private privacy the window arm fails; a dyad cover (or the place's own
        // privacy, or being visibly alone) is the window that makes it legal — the route (the producers' beat) is what
        // moves the pair to a place that can host it.
        Assert.DoesNotContain("act.manual.him", Eligible(boundary: 6.86m, conscience: 67.55m, arousal: 58m, privacy: 20m, window: false));
        Assert.Contains("act.manual.him", Eligible(boundary: 6.86m, conscience: 67.55m, arousal: 58m, privacy: 20m, window: true));

        // And the mechanism is on the storylet itself: the window arm is the precondition's own place gate, it reads
        // the place/cover/visible-alone state (never a slip fact), and the act declares no relocation.
        var handjob = Payload("act.manual.him");
        Assert.Contains("location(wife).privacy", handjob.Preconditions, StringComparison.Ordinal);
        Assert.Contains("visible_alone(wife, other)", handjob.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("slipped-away", handjob.Preconditions, StringComparison.Ordinal);
        Assert.Null(handjob.Relocation);
        Assert.True(handjob.ExclusivePair);
    }

    [Fact]
    public void TheNymphoCast_CanBeDrawnIntoAHandjobOrBlowjobWithNoPreamble()
    {
        // Her real genesis: boundary 6.86, conscience 67.55 -> the average 0.372, so the gate scales DOWN by 0.87.
        // arousal 58 clears manual (39.2) and oral (48.0) as soon as she is under a cover / out of sight.
        var firstBeat = Eligible(boundary: 6.86m, conscience: 67.55m, arousal: 58m, privacy: 20m, window: true);

        Assert.Contains("act.manual.him", firstBeat);
        Assert.Contains("act.oral.him", firstBeat);
        Assert.Contains("act.manual.her", firstBeat);
    }

    [Fact]
    public void EveryAct_WritesTheTierCodeThatOpensItsFinish()
    {
        // act.manual.him -> 3a (finish.manual.him requires 3a/3c/4a/4d), oral.him -> 5b, penetrative.her -> 8b.
        var codes = ActCodes();

        Assert.Equal("3a", codes["act.manual.him"]);
        Assert.Equal("5b", codes["act.oral.him"]);
        Assert.Equal("8b", codes["act.penetrative.prone"]);
        Assert.Equal("8g", codes["act.penetrative.pounding"]);
        Assert.Equal("1c", codes["act.kiss"]);
    }

    private static IReadOnlyDictionary<string, string> ActCodes()
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (entryId, effects) in ActEffects())
        {
            foreach (var effect in effects)
            {
                var match = System.Text.RegularExpressions.Regex.Match(effect, "code: '([0-9a-z]+)'");
                if (match.Success)
                {
                    result[entryId] = match.Groups[1].Value;
                }
            }
        }

        return result;
    }

    private static IReadOnlyList<string> Eligible(
        decimal boundary,
        decimal conscience,
        decimal arousal,
        decimal privacy = 100m,
        bool window = false)
    {
        var facts = new List<Fact>();
        if (window)
        {
            // D-379 S3: the window is the pair's own cover (or the place's privacy, or being visibly alone), never a
            // bare slipped-away fact.
            facts.Add(DramaFixtures.MakeFact("w1", "cover", 55, ("a", Wife), ("b", Other), ("kind", "table")));
        }

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, "wife", arousal: arousal),
                DramaFixtures.Agent(Other, "other", arousal: 50m),
                // A visible third party in the room: the low-privacy room is not "visibly alone" for the pair.
                DramaFixtures.Agent("ken", "husband", location: DramaFixtures.LivingRoom),
            ],
            facts: facts,
            clockMinute: 60);

        var view = DramaFixtures.View(
            state,
            locationPrivacy: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = privacy,
            });
        state.Agents[Wife].Dims["disposition.boundaryFirmness"] = boundary;
        state.Agents[Wife].Dims["disposition.conscience"] = conscience;

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };

        return ActPreconditions()
            .Where(pair => CelEvaluator.Evaluate(CelParser.Parse(pair.Preconditions), view, bindings) is true)
            .Select(pair => pair.EntryId)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();
    }

    private static IReadOnlyList<(string EntryId, string Preconditions)> ActPreconditions()
        => LoadActs().Select(pair => (pair.EntryId, pair.Preconditions)).ToList();

    private static IReadOnlyList<(string EntryId, IReadOnlyList<string> Effects)> ActEffects()
        => LoadActs().Select(pair => (pair.EntryId, pair.Effects)).ToList();

    private static IReadOnlyList<(string EntryId, string Preconditions, IReadOnlyList<string> Effects)> LoadActs()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var acts = new List<(string, string, IReadOnlyList<string>)>();
        foreach (var file in Directory.EnumerateFiles(directory, "act.*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (payload is Storylet storylet)
            {
                acts.Add((entry.EntryId, storylet.Preconditions, storylet.Effects));
            }
        }

        return acts;
    }

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<Storylet>(payload);
    }
}
