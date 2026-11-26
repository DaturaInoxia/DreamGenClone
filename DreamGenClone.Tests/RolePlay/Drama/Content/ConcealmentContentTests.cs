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
        Assert.Contains("exists(fact('intimacy-step', {a: wife, b: other}))", payload.Preconditions, StringComparison.Ordinal);

        // The body rules the catalog validator also enforces: it parses, type-checks, and every dimension resolves.
        AssertExpression(payload.Preconditions, "wife", "other");
        AssertExpression(payload.Interest, "wife", "other");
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
        // would only add a duplicate fact).
        var payload = Storylet("conceal.watcher.follow");

        var effects = string.Join(";", payload.Effects);
        Assert.Contains("move_to('husband', 'wife')", effects, StringComparison.Ordinal);
        Assert.DoesNotContain("fact('concealed'", effects, StringComparison.Ordinal);
        // The in-force predicate replaces the existence query (append-only facts: `exists` stays true after a release).
        Assert.Contains("hidden(husband)", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not together(husband, wife)", payload.Preconditions, StringComparison.Ordinal);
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
        Assert.Equal(12, files.Count);

        foreach (var file in files)
        {
            var payload = Storylet(Path.GetFileNameWithoutExtension(file));
            Assert.Contains("unobservable(wife, other)", payload.Preconditions, StringComparison.Ordinal);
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
            Assert.Equal(
                1,
                payload.Contract.MustInclude.Count(clause => clause.Contains("reposition", StringComparison.Ordinal)));

            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            Assert.Contains("One finish per act family", entry.Description, StringComparison.Ordinal);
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
        Assert.Equal(4, her.Count);

        foreach (var file in her)
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var payload = Storylet(id);
            var effects = string.Join(";", payload.Effects);
            var intensity = Argument(effects, "intensity: ");
            Assert.False(string.IsNullOrWhiteSpace(intensity), $"'{id}' writes no intensity");
            Assert.Contains("type: '", effects, StringComparison.Ordinal);

            var tier = Argument(effects, "tier: '").Trim('\'');
            var value = decimal.Parse(intensity, System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(
                string.Equals(tier, TierOf(value), StringComparison.Ordinal),
                $"'{id}' writes tier '{tier}' with intensity {intensity}; band({intensity}) is '{TierOf(value)}'");
        }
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

        // And the beat belongs to an encounter already under way.
        var beforeAnything = State("living-room", privacy: 20m, withIntimacyStep: false);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, beforeAnything, bindings));
    }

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
}
