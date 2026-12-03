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

        // act.gaze (1a) sits below the kiss and is the true entry now: the shy wife starts with a look, then the kiss.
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
    public void APublicPlace_AllowsTheActsOnlyInsideAWindow()
    {
        // D-123 RELOCATION MODEL (2026-11-28, operator ruling): a public place no longer gates the act in its PRECONDITION. The act
        // declares `relocation: private-if-needed` + `exclusivePair`, so the beat MOVES the pair somewhere private and the act is
        // legal there by construction. The old hybrid clause (privacy OR a slip-away window) is gone, so the window is no longer what
        // permits the act - it permits the beat, the relocation makes the place.
        Assert.Contains("act.manual.him", Eligible(boundary: 6.86m, conscience: 67.55m, arousal: 58m, privacy: 20m, window: false));
        Assert.Contains("act.manual.him", Eligible(boundary: 6.86m, conscience: 67.55m, arousal: 58m, privacy: 20m, window: true));

        // And the mechanism is on the storylet itself: no privacy term in the precondition, the relocation declared, the pair exclusive.
        var handjob = Payload("act.manual.him");
        Assert.DoesNotContain("privacy", handjob.Preconditions, StringComparison.Ordinal);
        Assert.Equal(StoryletRelocations.PrivateIfNeeded, handjob.Relocation);
        Assert.True(handjob.ExclusivePair);    }

    [Fact]
    public void TheNymphoCast_CanBeDrawnIntoAHandjobOrBlowjobWithNoPreamble()
    {
        // Her real genesis: boundary 6.86, conscience 67.55 -> the average 0.372, so the gate scales DOWN by 0.87.
        // arousal 58 clears manual (39.2) and oral (48.0) as soon as she is out of sight - here, one beat after slipping away.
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
            // A slip-away one beat ago: the hybrid's cover arm. The privacy of the place is then irrelevant.
            facts.Add(DramaFixtures.MakeFact("w1", "slipped-away", 55, ("a", Wife), ("b", Other), ("how", "out the back door")));
        }

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, "wife", arousal: arousal),
                DramaFixtures.Agent(Other, "other", arousal: 50m),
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
