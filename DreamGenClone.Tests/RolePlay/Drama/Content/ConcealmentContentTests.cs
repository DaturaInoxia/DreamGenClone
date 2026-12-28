using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// S1b's content half: the first CONTENT writers of <c>cover</c> / <c>concealed</c>, the pack-authored
/// <c>sceneSatiety</c> predicate, and the finish family's two gate/contract corrections.
/// <para>
/// The measured failure this fixes: <c>unobservable()</c> existed and nothing read it (<c>alone(</c>/<c>unobservable(</c>
/// occurred 0 times in 157 storylets) and no storylet wrote either concealment fact (0 writers), so the "under the table"
/// path was unreachable in play.
/// </para>
/// </summary>
public sealed class ConcealmentContentTests
{
    private const string PackRoot = "content/drama";

    [Fact]
    public void ThePairCoverBeat_WritesTheDyadCover()
    {
        var payload = Storylet("cover.pair.take");

        Assert.Contains(payload.Effects, effect => effect.Contains("fact('cover'", StringComparison.Ordinal));
        Assert.Contains("kind: 'table'", string.Join(";", payload.Effects), StringComparison.Ordinal);
        Assert.Contains("channel: 'Private'", string.Join(";", payload.Effects), StringComparison.Ordinal);

        // The gate is the PRECIPITATING state: together, and being seen is possible either because somebody is in the room
        // (`not unobservable`) or because the room itself is public (`privacy <= 45`, SCENE-FRAMING path iii). Location
        // affordances are not modelled yet, so the gate is state, not furniture.
        Assert.Contains("present(wife)", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("present(other)", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("together(wife, other)", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not unobservable(wife, other)", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("location(wife).privacy <= 45", payload.Preconditions, StringComparison.Ordinal);
        // D-580: the gate opens on the intimacy-step OR the pre-encounter flirt facts (D-554's gate vocabulary), so the
        // beat can precede the first act instead of starving behind the open-act ownership pass.
        Assert.Contains("exists(fact('intimacy-step', {a: wife, b: other}))", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("exists(fact('courted', {a: other, b: wife}))", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("exists(fact('wife-desire-other', {a: wife, b: other}))", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("exists(fact('desire-spoken', {a: wife, b: other}))", payload.Preconditions, StringComparison.Ordinal);

        // The body rules the catalog validator also enforces: it parses, type-checks, and every dimension resolves.
        AssertExpression(payload.Preconditions, "wife", "other");
        AssertExpression(payload.Interest, "wife", "other");
    }

    [Fact]
    public void ThePairCoverBeat_IsTheEncounterStarter()
    {
        // D-588 (operator): cover.pair.take and brief.slip-away are the SAME shape - both relocate and the NEXT beat
        // opens the encounter, on purpose, not by chance. So this beat writes the `slipped-away` plan fact the opening
        // gate reads, carries the relocation, and no longer writes the opening intimacy-step itself.
        var payload = Storylet("cover.pair.take");
        // D-588c: it writes NO `slipped-away` - that fact pulls the situation derivation to Brief ahead of the facade
        // kind - and no opening intimacy-step either. The cover alone derives the kind.
        Assert.DoesNotContain(payload.Effects, e => e.Contains("fact('slipped-away'", StringComparison.Ordinal));
        Assert.DoesNotContain(payload.Effects, e => e.Contains("fact('intimacy-step'", StringComparison.Ordinal));
        Assert.Contains(payload.Effects, e => e.Contains("fact('cover'", StringComparison.Ordinal));
        // D-588b: it relocates to a COVERED area, not a private one - the destination must author a cover zone.
        Assert.Equal("covered", payload.Relocation);
        Assert.Contains("count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other}))",
            payload.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePairCoverInterest_IsDrivenByVenturesome()
    {
        // D-584: the interest formula reads the new affect.venturesome dimension, so a fully-willing (high-venturesome)
        // wife is genuinely choosable for the beat. The same state with venturesome at the floor must score lower.
        var expression = CelParser.Parse(Storylet("cover.pair.take").Interest);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };

        decimal Interest(decimal venturesome)
        {
            var state = State("living-room", privacy: 20m);
            state.SetAgentDimension("becky", "affect.arousal", 100m);
            state.SetAgentDimension("becky", "affect.thrill", 100m);
            state.SetAgentDimension("becky", "sex.libido", 100m);
            state.SetAgentDimension("becky", "affect.venturesome", venturesome);
            return (decimal)CelEvaluator.Evaluate(expression, state, bindings)!;
        }

        var willing = Interest(95m);
        var hesitant = Interest(0m);

        Assert.True(willing > hesitant, $"venturesome must raise the interest: willing={willing}, hesitant={hesitant}");
        Assert.InRange(willing, 80m, 100m);
        Assert.Contains("affect.venturesome", Storylet("cover.pair.take").Interest, StringComparison.Ordinal);
    }

    [Fact]
    public void D595_BriefSlipAway_CompetesOnTheSameScaleAsCoverPairTake_AndLiftsAfterCrossed()
    {
        var coverExpr = CelParser.Parse(Storylet("cover.pair.take").Interest);
        var slipExpr = CelParser.Parse(Storylet("brief.slip-away.hungry").Interest);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean" };

        decimal Eval(CelExpression expr, bool crossed)
        {
            var state = State("living-room", privacy: 25m);
            state.SetAgentDimension("becky", "affect.arousal", 80m);
            state.SetAgentDimension("becky", "need.sexual", 80m);
            state.SetAgentDimension("becky", "affect.venturesome", 85m);
            state.SetAgentDimension("becky", "affect.thrill", 75m);
            state.SetAgentDimension("becky", "sex.libido", 85m);
            if (crossed)
            {
                state.AddFact("crossed", new() { ["a"] = "becky", ["b"] = "dean" }, 5);
            }

            return (decimal)CelEvaluator.Evaluate(expr, state, bindings)!;
        }

        var cover = Eval(coverExpr, crossed: false);
        var slipBefore = Eval(slipExpr, crossed: false);
        var slipAfter = Eval(slipExpr, crossed: true);

        Assert.InRange(cover, 70m, 100m);
        Assert.InRange(slipBefore, 60m, 100m);
        Assert.True(slipAfter > slipBefore, $"crossed must lift brief.slip-away.hungry: before={slipBefore}, after={slipAfter}");
        Assert.InRange(slipAfter, 85m, 100m);
    }

    [Fact]
    public void Venturesome_IsRegistered_SeededByGenesis_AndRangedByTheUninhibitedWife()
    {
        // The new dimension must be a real, total reading: registered, required by genesis (so every agent carries it),
        // and ranged by the uninhibited wife so the character drives the beat.
        Assert.NotNull(DreamGenClone.Domain.RolePlay.Drama.Catalog.DimensionRegistry.ResolveNumericSpec("agent", new[] { "affect.venturesome" }));
        Assert.Contains("affect.venturesome", DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisDimensions.RequiredAgentDimensions);

        var preset = Preset("wife.uninhibited");
        var venture = preset.Ranges.Single(range => range.Path == "affect.venturesome");
        Assert.InRange(venture.Min, 70m, 80m);
        Assert.InRange(venture.Max, 90m, 100m);
    }

    [Fact]
    public void ThePairCoverSlipBeat_ReleasesTheCover()
    {
        var payload = Storylet("cover.pair.slip");

        var effects = string.Join(";", payload.Effects);
        Assert.Contains("fact('cover'", effects, StringComparison.Ordinal);
        Assert.Contains("kind: 'none'", effects, StringComparison.Ordinal);
        Assert.Contains("exists(fact('cover', {a: wife, b: other}))", payload.Preconditions, StringComparison.Ordinal);
        AssertExpression(payload.Preconditions, "wife", "other");
    }

    [Fact]
    public void D593_ThePairCoverTakeBeat_IsFacadeScoped_AndForbidsKissAndSexualTouching()
    {
        // D-593 (session 96fee7d5 beats 14-15): cover.pair.take opens a PUBLIC+COVERED Facade encounter, so its cover
        // must carry scope: 'facade' (D-523/D-588c: stays Facade instead of flipping to Brief on beat N+1, activates
        // FacadeVoice D-568, and releases on a later route D-540). Its mustNot forbids kissing and sexual touching so
        // the route stays an opener and leaves the first contact act to beat N+1.
        var payload = Storylet("cover.pair.take");
        var cover = payload.Effects.Single(e => e.Contains("fact('cover'", StringComparison.Ordinal));
        var change = payload.Effects.Single(e => e.Contains("fact('cover-change'", StringComparison.Ordinal));

        Assert.Contains("scope: 'facade'", cover, StringComparison.Ordinal);
        Assert.Contains("scope: 'facade'", change, StringComparison.Ordinal);
        Assert.Contains("a kiss", payload.Contract.MustNot);
        Assert.Contains("hands under clothing or sexual touching", payload.Contract.MustNot);
    }

    [Fact]
    public void D593_ThePairCoverSlipBeat_RequiresALandedActInTheCurrentScene()
    {
        // D-593 (session 96fee7d5 beat 15): cover.pair.slip must not fire on the very beat after cover.pair.take with
        // 0 acts landed in the scene. It becomes eligible once an intimacy-step has landed in the current scene.
        var payload = Storylet("cover.pair.slip");
        Assert.Contains(
            "exists(fact('intimacy-step', {a: wife, b: other, scene: world.scene.number}))",
            payload.Preconditions,
            StringComparison.Ordinal);

        var expression = CelParser.Parse(payload.Preconditions);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };

        var beforeAct = State("living-room", privacy: 20m, withIntimacyStep: false);
        beforeAct.AddFact("scene-open",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "becky", ["b"] = "dean", ["scene"] = 1m },
            100);
        beforeAct.AddFact("cover",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "becky", ["b"] = "dean", ["kind"] = "table", ["scope"] = "facade" },
            100);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, beforeAct, bindings));

        beforeAct.AddFact("intimacy-step",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "becky", ["b"] = "dean", ["code"] = "1f", ["scene"] = 1m },
            110);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, beforeAct, bindings));
    }

    [Fact]
    public void TheWatcherBeat_ConcealsOneAgent_NotThePair()
    {
        var payload = Storylet("conceal.watcher.take");

        var effects = string.Join(";", payload.Effects);
        Assert.Contains("fact('concealed'", effects, StringComparison.Ordinal);
        Assert.Contains("agent: husband", effects, StringComparison.Ordinal);
        Assert.Contains("channel: 'Private'", effects, StringComparison.Ordinal);
        Assert.DoesNotContain("fact('cover'", effects, StringComparison.Ordinal);

        // He must be in the room, and they must be together, for him to be watching THEM.
        Assert.Contains("present(husband)", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("together(husband, wife)", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("together(wife, other)", payload.Preconditions, StringComparison.Ordinal);
        AssertExpression(payload.Preconditions, "husband", "wife", "other");
        AssertExpression(payload.Interest, "husband", "wife", "other");
    }

    [Fact]
    public void TheWatcherFollowBeat_FollowsThePair_AndDoesNotRenderThem()
    {
        // S4b (2026-11-20): the follow beat exists because a relocated pair left the concealed watcher behind and the
        // watcher's arc (b)/(d) could never fire after a move. Its whole mechanism is a declared movement to the wife's
        // place; it deliberately re-writes no concealment (the `concealed` fact is not location-scoped and a second write
        // would only add a duplicate fact). The gate uses `colocated` rather than `together` because `together` now
        // requires mutual perception (D-340), which the concealed watcher deliberately does not have.
        var payload = Storylet("conceal.watcher.follow");

        var effects = string.Join(";", payload.Effects);
        Assert.Contains("move_to('husband', 'wife')", effects, StringComparison.Ordinal);
        Assert.DoesNotContain("fact('concealed'", effects, StringComparison.Ordinal);
        // The in-force predicate replaces the existence query (append-only facts: `exists` stays true after a release).
        Assert.Contains("hidden(husband)", payload.Preconditions, StringComparison.Ordinal);
        // The follow's own relocation gate: the watcher is not with her, while the pair are together.
        Assert.Contains("not colocated(husband, wife)", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("together(wife, other)", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("exists(fact('intimacy-step', {a: wife, b: other}))", payload.Preconditions, StringComparison.Ordinal);

        // Only the watcher renders: the pair are bound (their roles feed the CEL and the scene) but have no position, so
        // no pair-side prompt can carry his contract. The pair's PRESENT therefore stays the pair.
        var renders = payload.Roles.ToDictionary(role => role.Name, role => role.Renders, StringComparer.Ordinal);
        Assert.True(renders["husband"]);
        Assert.False(renders["wife"]);
        Assert.False(renders["other"]);

        AssertExpression(payload.Preconditions, "husband", "wife", "other");
        AssertExpression(payload.Interest, "husband", "wife", "other");
    }

    [Fact]
    public void TheCoverChange_IsRoomVisible_WhileTheCoverItselfStaysPrivate()
    {
        // S4b: the cover-CHANGE is the observable event (he sees them go under the table) and the cover fact stays
        // Private (he still cannot see them under it). No transparent cover: the pair's concealment state is unchanged.
        foreach (var id in new[] { "cover.pair.take", "cover.pair.slip", "frame.cover.take", "frame.cover.fail" })
        {
            var payload = Storylet(id);
            var change = payload.Effects.Single(effect => effect.Contains("'cover-change'", StringComparison.Ordinal));
            Assert.Contains("channel: 'Public'", change, StringComparison.Ordinal);

            var cover = payload.Effects.SingleOrDefault(effect =>
                effect.Contains("fact('cover'", StringComparison.Ordinal));
            if (cover is not null)
            {
                Assert.Contains("channel: 'Private'", cover, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void EveryFinishPrecondition_ReadsUnobservable_AndTheSceneScopedRefusals()
    {
        var files = Directory
            .EnumerateFiles(Path.Combine(TestRepositoryRoot.Find(), PackRoot, CatalogKinds.Storylet), "finish.*.md")
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(2, files.Count);

        foreach (var file in files)
        {
            var payload = Storylet(Path.GetFileNameWithoutExtension(file));
            // The finish's own visibility rule: visible observers still block, the concealed watcher does not.
            Assert.Contains("finish_unobservable(wife, other)", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains(
                SceneBoundary.SceneScopedAbsence(SceneBoundary.BoundaryAssertedFactType, "wife", "other"),
                payload.Preconditions,
                StringComparison.Ordinal);
            Assert.Contains(
                SceneBoundary.SceneScopedAbsence(SceneBoundary.AdvanceRefusedFactType, "wife", "other"),
                payload.Preconditions,
                StringComparison.Ordinal);
            // The session-scoped read is GONE: it is the term that starved the family.
            Assert.DoesNotContain(
                "not exists(fact('boundary-asserted', {a: wife, b: other}))",
                payload.Preconditions,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheFinishContract_DoesNotRepeatTheRepositioningSentence_AndSaysOneFinishPerActFamily()
    {
        var files = Directory
            .EnumerateFiles(Path.Combine(TestRepositoryRoot.Find(), PackRoot, CatalogKinds.Storylet), "finish.*.md")
            .Order(StringComparer.Ordinal)
            .ToList();

        foreach (var file in files)
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var payload = Storylet(id);
            Assert.All(
                payload.Contract.MustInclude,
                clause => Assert.True(
                    CountOccurrences(clause, "reposition") <= 1,
                    $"'{id}' repeats the repositioning instruction inside one clause: {clause}"));
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            Assert.DoesNotContain("When no finish sets are used", entry.Description, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void EveryHerFinish_WritesIntensityTierAndType_FromOneConstant()
    {
        var her = Directory
            .EnumerateFiles(Path.Combine(TestRepositoryRoot.Find(), PackRoot, CatalogKinds.Storylet), "finish.*.her.md")
            .Order(StringComparer.Ordinal)
            .ToList();
        // The pack now has ONE her-finish renderer (finish.her), which composes the tier/type at render time from the
        // shared finish vocabulary rather than four legacy per-family entries. The retired entries must not exist.
        Assert.Empty(her);
        Assert.Contains(
            "finish-her-registers",
            File.ReadAllText(Path.Combine(
                TestRepositoryRoot.Find(), PackRoot, CatalogKinds.Storylet, "finish.her.md")),
            StringComparison.Ordinal);
    }

    [Fact]
    public void BothScenarios_AuthorsTheSatietyPredicate_WithHerTermsOnly()
    {
        var setups = Directory
            .EnumerateFiles(Path.Combine(TestRepositoryRoot.Find(), PackRoot, CatalogKinds.ScenarioSetup), "*.md")
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(2, setups.Count);

        foreach (var file in setups)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = Assert.IsType<ScenarioSetup>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            Assert.False(string.IsNullOrWhiteSpace(payload.SceneSatiety), $"{entry.EntryId} authors no sceneSatiety");

            // Decision 16: her terms only until S4. A male-arousal term would be a gate on a dimension no beat writes.
            Assert.Contains("agent(wife)", payload.SceneSatiety, StringComparison.Ordinal);
            Assert.DoesNotContain("agent(other)", payload.SceneSatiety, StringComparison.Ordinal);
            AssertExpression(payload.SceneSatiety!, "wife", "other");
        }
    }

    [Fact]
    public void ThePairCoverGate_IsEligibleInAPublicRoom_AndIneligibleInAPrivateOneWithNobodyThere()
    {
        // The rendered proof, at the level the selector actually asks: the committed precondition, evaluated on a pinned
        // state. The 60-step run showed the pair mostly alone in the private places the ladder relocates to, which is
        // exactly when there is nothing to hide from - so the gate is pinned here rather than asserted to fire "often".
        var expression = CelParser.Parse(Storylet("cover.pair.take").Preconditions);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };

        var publicRoom = State("living-room", privacy: 20m);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, publicRoom, bindings));

        // A private room with just the two of them: already unobservable, so there is nothing to take cover from.
        var privateAndAlone = State("guest-room", privacy: 75m);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, privateAndAlone, bindings));

        // ...unless a third party is in the room with them, which is the other precipitating state.
        privateAndAlone.AddAgent("ken");
        privateAndAlone.SetPresence("ken", "guest-room");
        Assert.Equal(true, CelEvaluator.Evaluate(expression, privateAndAlone, bindings));

        // And the beat belongs to an encounter already under way, or to the pre-encounter flirt window (D-580).
        var beforeAnything = State("living-room", privacy: 20m, withIntimacyStep: false);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, beforeAnything, bindings));

        // The pre-encounter window: no act has landed, but the pair's flirt has (the D-554 gate facts).
        var flirted = State("living-room", privacy: 20m, withIntimacyStep: false);
        flirted.AddFact("courted",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "dean", ["b"] = "becky" }, 100);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, flirted, bindings));
    }

    [Fact]
    public void TheWatcherTrailGate_ReleasesTheSlipCueWhenTheWifeHasReturned()
    {
        // D-582 (session 1bdca4e3 step 24): the trail fired on a 13-step-old slip after the pair had returned and
        // were stationary. The slip cue now stands only while no wife `aftermath kind: 'return'` is newer than it;
        // a fresh slip re-arms it, and an unreturned slip keeps the history cue (D-487).
        var expression = CelParser.Parse(Storylet("conceal.watcher.trail").Preconditions);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["husband"] = "ken",
            ["wife"] = "becky",
            ["other"] = "dean",
        };

        var state = TrailState();
        state.AddFactAtStep("slipped-away", SlipArgs(), 137, 11);
        state.StepIndex = 24;

        // No return yet: the history cue stands.
        Assert.Equal(true, CelEvaluator.Evaluate(expression, state, bindings));

        // The wife returns at step 20: the step-11 slip is released.
        state.AddFactAtStep("aftermath", ReturnArgs(), 225, 20);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, state, bindings));

        // A fresh slip after the return re-arms the cue.
        state.AddFactAtStep("slipped-away", SlipArgs(), 260, 23);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, state, bindings));
    }

    private static FakeCelState TrailState()
    {
        var state = new FakeCelState();
        state.AddAgent("becky");
        state.AddAgent("dean");
        state.AddAgent("ken");
        state.SetPresence("becky", "living-room");
        state.SetPresence("dean", "living-room");
        state.SetPresence("ken", "kitchen");
        state.SetAgentDimension("ken", "disposition.voyeurism", 40m);
        state.SetAgentDimension("ken", "disposition.attentiveness", 30m);
        return state;
    }

    private static SortedDictionary<string, object> SlipArgs()
        => new(StringComparer.Ordinal) { ["a"] = "becky", ["b"] = "dean", ["how"] = "unnoticed" };

    private static SortedDictionary<string, object> ReturnArgs()
        => new(StringComparer.Ordinal) { ["a"] = "becky", ["kind"] = "return" };

    private static FakeCelState State(string location, decimal privacy, bool withIntimacyStep = true)
    {
        var state = new FakeCelState();
        state.AddAgent("becky");
        state.AddAgent("dean");
        state.SetPresence("becky", location);
        state.SetPresence("dean", location);
        state.SetLocationPrivacy("becky", privacy);
        state.SetLocationPrivacy("dean", privacy);
        if (withIntimacyStep)
        {
            var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "becky",
                ["b"] = "dean",
                ["code"] = "3a",
            };
            state.AddFact("intimacy-step", args, 200);
        }

        return state;
    }

    private static void AssertExpression(string source, params string[] bindings)
    {
        var names = new HashSet<string>(bindings, StringComparer.Ordinal);
        CelTypeChecker.Check(CelParser.Parse(source), new CelContext(CelContextKind.Storylet, names));
    }

    private static int CountOccurrences(string text, string term)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(term, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += term.Length;
        }

        return count;
    }

    private static string Argument(string effects, string prefix)
    {
        var start = effects.IndexOf(prefix, StringComparison.Ordinal);
        if (start < 0)
        {
            return string.Empty;
        }

        start += prefix.Length;
        var end = effects.IndexOfAny([',', '}', ';'], start);
        return end < 0 ? effects[start..] : effects[start..end];
    }

    /// <summary>The §H.4 band a constant intensity falls in — read from the generator's one table, never re-typed.</summary>
    private static string TierOf(decimal intensity)
    {
        foreach (var (upper, key) in DreamGenClone.Infrastructure.RolePlay.Drama.Migration.FinishStoryletConverter.HerTiers)
        {
            if (intensity <= upper)
            {
                return key;
            }
        }

        return DreamGenClone.Infrastructure.RolePlay.Drama.Migration.FinishStoryletConverter.HerTiers[^1].Key;
    }

    private static Storylet Storylet(string entryId)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), PackRoot, CatalogKinds.Storylet, entryId + ".md");
        Assert.True(File.Exists(file), $"missing storylet '{entryId}'.");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static CharacterPreset Preset(string entryId)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), PackRoot, CatalogKinds.CharacterPreset, entryId + ".md");
        Assert.True(File.Exists(file), $"missing character preset '{entryId}'.");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return Assert.IsType<CharacterPreset>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
