using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// ENTRY-ACTS &amp; PARTY LEAN (2026-11-22 night): the answer to the operator's "I am seeing the same thing over and over
/// regardless of what character presets I use — what stats do I need to preset?".
/// <para>
/// The measured live night drew the same beats for every preset because the display family's entry acts had no her-side
/// state band, and the Party's tendency list promoted all eight families at comparable weights. These tests pin the
/// replacement: each family's ENTRY act is reachable without a fact its own family must write first (the table), the
/// first display fires from state alone and the second display cannot precede it, the entry band is the preset-facing
/// number, and a session's explicit tendency selection wins over the scenario's default lean.
/// </para>
/// </summary>
public sealed class EntryActReachabilityTests
{
    private const string Becky = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";

    /// <summary>
    /// The entry act the operator should see per theme family. The number is the act's own gate; the family's spark
    /// state predicate is reported beside it in the decisions record, because ignition is the other half of "likely".
    /// </summary>
    private static readonly IReadOnlyList<(string Family, string EntryAct, string StateBand)> Entries =
    [
        ("exhibitionism", "display.kneel", "exhibitionism >= 40 or thrill >= 45"),
        ("public-facade", "publicfacade.under-cover",
            "theme-ignited + husband present and within conversational range (together(wife, husband)) + "
            + "together(wife, other) + concealment >= 20 or a cover fact + husband unaware"),
        // THEME-MODEL MIGRATION (2026-11-24): brief-disappearance, public-discovery and public-facade-exhibition are not
        // themes. The brief and facade acts are tagged public-facade (their entry act is the one above); the discovery
        // acts are the branch, not a family, so they have no row here.
        ("wife-reawakening", "reawaken.attention-lands", "need.attention >= 40 (family spark)"),
        // CUCKOLD COMPLETE (2026-11-23, changed expectation): the family's entry act is now his own admission,
        // `humiliate.admit-it` — the disclosure that writes `encouragement-known`, which the deliberate register acts read.
        // Nothing another family writes is required: his humiliation dominance is his own state.
        ("threesome-exclusion", "humiliate.admit-it",
            "theme ignited + the couple together + humiliation >= 26 AND humiliation >= compersion (dominance)"),
        // STAG START FIX (2026-11-24, changed expectation): the family's true entry is now its husband-initiated START,
        // `stag.propose` — eligible before any intimacy and not theme-gated. The old entry (`facilitate.stay-the-night`)
        // depended on a disclosure the family could not write before the encounter, which is the starvation this fixes.
        ("stag-vixen", "stag.propose",
            "husband compersion >= 45 + encouragement >= 55 + couple together + no knowledge pair yet"),
        // THE AFFAIR AND THE FLING (2026-11-23): both families' entry acts are state-only — the dyad's HISTORY and the
        // pair being together. `lovers-before` is written by genesis and by the engine's night-gap pass (no storylet
        // writes it), so the entry is a standing start for both: the history present starts the Affair, absent starts the
        // Fling.
        ("affair", "affair.meets-again", "lovers-before present + together(wife, other) (family spark)"),
        ("fling", "fling.approach", "no lovers-before + together(wife, other) (family spark)"),
        // MULTIPLE OTHER MEN / COMPETITION (2026-11-23): the entry act is the first suitor's play. Its only positive
        // fact is the engine-written `theme-ignited`; the rest is cast state (two suitors on stage, her in the room with
        // one of them). The suitors' `courted` record is written by this family's own acts, but the entry does not need it.
        ("competition", "compete.courted",
            "theme ignited + two other men present + together(wife, other) + not chose/withdrew"),
        // GROUPED SCENES / THE COLLECTION (2026-11-23): theme 9's entry act is the first juggling beat — one lover in
        // the room, the second on stage and elsewhere, and a lover already established (the dyad's history or an
        // intimacy-step). Nothing the family itself writes is required: the spark's `theme-ignited` is engine-written and
        // the prior lover is genesis/an earlier night, so the juggling can start.
        ("collection", "collect.sees-one-then-the-other",
            "theme ignited + both men on stage + together(wife, other) + not together(other2, wife) + one lover "
            + "established (lovers-before / intimacy-step)"),
    ];

    [Fact]
    public void EveryThemeFamily_HasAnEntryActReachableWithoutAFirstFactItsOwnFamilyMustWrite()
    {
        // 2026-11-23: the audit the operator asked for. A family is self-gated when every one of its acts requires a
        // fact that only a beat of the SAME family can write; such a family can never start. This is a table test: every
        // family below has the named entry act, the act exists, carries the family's theme tag, is not a retired chain
        // entry, and its positive fact requirements are satisfiable without a same-family first fact.
        var storylets = Storylets();
        var families = Families(storylets);

        Assert.Equal(Entries.Count, families.Count);
        foreach (var (family, entryAct, stateBand) in Entries)
        {
            Assert.True(families.Contains(family), $"theme family '{family}' has no act in the pack.");
            Assert.True(storylets.TryGetValue(entryAct, out var entry), $"{family}: no entry act '{entryAct}'.");

            Assert.Contains("theme:" + family, entry.Tags);
            Assert.DoesNotContain(ThemeArc.StageTag, entry.Tags);
            Assert.Null(entry.ThemeStage);

            var ownWriters = families
                .Where(candidate => candidate != family)
                .SelectMany(candidate => storylets.Values.Where(s => s.Tags.Contains("theme:" + candidate, StringComparer.Ordinal)))
                .SelectMany(WrittenFactTypes)
                .ToHashSet(StringComparer.Ordinal);

            // The entry's positive facts must not be written ONLY by its own family. A fact written by another family, or
            // by the engine (no storylet writes it, e.g. theme-ignited), is a standing start.
            var ownFamilyWriters = storylets.Values
                .Where(s => s.Tags.Contains("theme:" + family, StringComparer.Ordinal))
                .SelectMany(WrittenFactTypes)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var factType in PositiveFactTypes(entry.Preconditions))
            {
                var onlyOwnFamily = ownFamilyWriters.Contains(factType) && !ownWriters.Contains(factType);
                Assert.False(
                    onlyOwnFamily,
                    $"{family}: entry act '{entryAct}' requires '{factType}', which only a '{family}' act can write — the "
                    + "family is self-gated. Gate reported: " + stateBand);
            }
        }
    }

    [Fact]
    public void FirstDisplay_FiresWithNoDisplayedFact_AndTheSecondNeedsTheFirst()
    {
        var storylets = Storylets();
        var kneel = storylets["display.kneel"];
        var bend = storylets["display.bend"];

        var state = ThreeTogether(exhibitionism: 40m, thrill: 30m);

        // D-115 (2026-11-27): a display whose aim is the other man is legal when the husband cannot see it - here she is out of
        // his sight, which is the "in the room but hidden" case the ruling legalises.
        if (!state.AllFacts().Any(fact => fact.FactTypeId == "concealed"))
        {
            state.AddFact("concealed", FactArgs(("agent", Becky), ("cover", "curtain")), clockMinute: 120);
        }

        // LEVEL PROOF (a): the entry act's whole gate is state. With NO `displayed` fact committed it is eligible.
        Assert.True(Evaluate(kneel.Preconditions, state), "the first display must fire from state alone");

        // The SECOND (deniable) act is not eligible on the same state: it requires a committed plain display.
        Assert.False(Evaluate(bend.Preconditions, state), "a deniable display must not precede the first display");
        Assert.Contains("deniability: 'plain'", bend.Preconditions, StringComparison.Ordinal);

        // The first display's committed fact is what the second reads.
        state.AddFact(
            "displayed",
            FactArgs(("a", Becky), ("b", Dean), ("what", "kneel"), ("deniability", "plain"), ("aim", "direct")),
            clockMinute: 60);

        Assert.False(Evaluate(kneel.Preconditions, state), "the entry act must not repeat itself");
        Assert.True(Evaluate(bend.Preconditions, state), "the second display must fire after the first");
    }

    [Fact]
    public void DisplayEntry_RequiresHerExhibitionismOrThrillBand()
    {
        var kneel = Storylets()["display.kneel"];

        // The preset-facing band, exactly as shipped and as reported to the operator: at genesis thrill is 30, so a
        // non-exhibitionist preset (exhibitionism 39, thrill 30) cannot start the display chain.
        Assert.False(Evaluate(kneel.Preconditions, ThreeTogether(exhibitionism: 39m, thrill: 30m)));
        Assert.False(Evaluate(kneel.Preconditions, ThreeTogether(exhibitionism: 20m, thrill: 44m)));

        // exhibitionism 40 (the exhibitionist/swinger/uninhibited band) or thrill 45 (the slow path) opens it.
        Assert.True(Evaluate(kneel.Preconditions, ThreeTogether(exhibitionism: 40m, thrill: 30m)));
        Assert.True(Evaluate(kneel.Preconditions, ThreeTogether(exhibitionism: 20m, thrill: 45m)));

        // The later acts keep the chain rather than re-reading the band.
        var bend = Storylets()["display.bend"];
        Assert.DoesNotContain("disposition.exhibitionism", bend.Preconditions, StringComparison.Ordinal);
        Assert.Contains("count(fact('displayed'", bend.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void PublicFacadeFamily_HasItsOwnStateReachableActs_AndKeepsTheTaggedDisplayActs()
    {
        // PUBLIC-FACADE-ACTS (2026-11-23): the held-B gap is closed. The family that used to have only the retired chain
        // and four chain-gated display.* acts now has seven acts of its own, and its entry act reads NO fact its own family
        // writes: the husband present and unaware, the pair together, cover/concealment, and the family's ignition marker.
        // UNDER-HIS-NOSE (2026-11-23) adds the two knowledge variants (he pretends not to know; he knows and she does not
        // know he knows). The four display.* acts keep the family tag (they are still legitimate facade-mode displays),
        // but they are no longer the family's only route to a beat.
        var storylets = Storylets();
        string[] ownActs =
        [
            "publicfacade.under-cover",
            "publicfacade.slip-aside",
            "publicfacade.composed-return",
            "publicfacade.display-unseen",
            "publicfacade.pretends",
            "publicfacade.knows-she-does-not",
            "publicfacade.composure",
            // EROTIC-ARC PHASE 3 (2026-12-02): the two opposed registers of each shared-top-dim pair are family acts too
            // (same tag, same thread, same state gate as their base).
            "publicfacade.under-cover.composed",
            "publicfacade.under-cover.shaken",
            "publicfacade.display-unseen.composed",
            "publicfacade.display-unseen.shaken",
            "publicfacade.composed-return.practised",
            "publicfacade.composed-return.shaken",
        ];

        foreach (var act in ownActs)
        {
            Assert.True(storylets.TryGetValue(act, out var payload), $"public-facade: no act '{act}'.");
            Assert.Contains("theme:public-facade", payload.Tags, StringComparer.Ordinal);
            Assert.DoesNotContain(ThemeArc.StageTag, payload.Tags);
            Assert.Null(payload.ThemeStage);
        }

        // The entry act is state-only and names the husband's presence and (by the unawareness clause) his ignorance.
        var entry = storylets["publicfacade.under-cover"];
        Assert.Contains("present(husband)", entry.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('discovered', {a: husband, b: wife}))", entry.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("facade-held", entry.Preconditions, StringComparison.Ordinal);

        var ownWriters = storylets.Values
            .Where(payload => payload.Tags.Contains("theme:public-facade", StringComparer.Ordinal))
            .SelectMany(WrittenFactTypes)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var factType in PositiveFactTypes(entry.Preconditions))
        {
            Assert.False(
                ownWriters.Contains(factType),
                $"publicfacade.under-cover requires '{factType}', which the public-facade family itself writes — the "
                + "family would be self-gated.");
        }

        // The display acts keep the tag, and they still chain (the plain prerequisite is unchanged).
        foreach (var act in new[] { "display.bend", "display.down-blouse", "display.flash.ass", "display.upskirt" })
        {
            Assert.Contains("theme:public-facade", storylets[act].Tags);
            Assert.Contains("deniability: 'plain'", storylets[act].Preconditions, StringComparison.Ordinal);
        }

        // LEVEL PROOF (b), compact form: the concealed-in-plain-sight entry act is eligible with the husband in
        // conversational range and cover >= 20, and ineligible when he is absent. The full proof (and (a), (c), (d), (e))
        // is PublicFacadeActTests.
        var state = PublicFacadeState();
        Assert.True(Evaluate(entry.Preconditions, state), "the concealed entry act must fire with the husband in range");
        state.RemovePresence(Ken);
        Assert.False(Evaluate(entry.Preconditions, state), "the concealed entry act must not fire with the husband absent");
    }

    [Fact]
    public void CrossingSupport_IsGoneFromTheModelAndEveryReasonPayload()
    {
        // LEVEL PROOF (d): the field was deleted from the model and the payloads. The four reasons remain, with their
        // entry/exit/progress/drift, and no payload carries the retired field.
        Assert.DoesNotContain(
            typeof(ReasonDefinition).GetProperties(),
            property => string.Equals(property.Name, "CrossingSupport", StringComparison.Ordinal));

        var reasonDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "ReasonDefinition");
        var files = Directory.GetFiles(reasonDirectory, "*.md", SearchOption.TopDirectoryOnly);
        Assert.Equal(4, files.Length);

        foreach (var file in files)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            Assert.Equal(CatalogKinds.ReasonDefinition, entry.Kind);
            Assert.DoesNotContain("crossingSupport", entry.PayloadJson, StringComparison.OrdinalIgnoreCase);

            var payload = Assert.IsType<ReasonDefinition>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            Assert.False(string.IsNullOrWhiteSpace(payload.Entry));
            Assert.False(string.IsNullOrWhiteSpace(payload.Exit));
        }
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static FakeCelState ThreeTogether(decimal exhibitionism, decimal thrill)
    {
        var state = new FakeCelState();
        state.SetPresence(Becky, "living-room");
        state.SetPresence(Dean, "living-room");
        state.SetPresence(Ken, "living-room");
        // D-115 (2026-11-27): the husband is in the room, so the display needs her OUT OF HIS SIGHT - the `hidden(wife)` arm of
        // the sightline. This fixture is about her band, not about the sightline, so the case-2 arrangement is supplied here.
        state.AddFact("concealed", FactArgs(("agent", Becky), ("cover", "curtain")), clockMinute: 40);
        state.SetLocationPrivacy(Becky, 50m);
        state.SetSession("scene.number", 0m);
        state.SetAgentDimension(Becky, "disposition.exhibitionism", exhibitionism);
        state.SetAgentDimension(Becky, "affect.thrill", thrill);
        state.SetDyadDimension(Becky, Dean, "concealment", 0m);
        return state;
    }

    /// <summary>
    /// The public-facade entry act's state: the three in one room, the pair together under cover, and the family ignited.
    /// The husband's ignorance is the ABSENCE of the discovery facts (the one thing this state deliberately does not add).
    /// </summary>
    private static FakeCelState PublicFacadeState()
    {
        var state = ThreeTogether(exhibitionism: 40m, thrill: 30m);
        state.SetDyadDimension(Becky, Dean, "concealment", 30m);
        // UNDER-HIS-NOSE (2026-11-23): the unaware act reads the model's "presence without attention" component.
        state.SetAgentDimension(Ken, "disposition.attentiveness", 20m);
        state.AddFact(
            "theme-ignited",
            FactArgs(("theme", "public-facade"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)),
            clockMinute: 30);
        return state;
    }

    private static bool Evaluate(string precondition, FakeCelState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Becky,
            ["other"] = Dean,
            ["husband"] = Ken,
        };
        return (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, bindings);
    }

    private static SortedDictionary<string, object> FactArgs(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    private static HashSet<string> Families(IReadOnlyDictionary<string, Storylet> storylets)
    {
        var families = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in storylets.Values)
        {
            foreach (var tag in entry.Tags)
            {
                if (tag.StartsWith("theme:", StringComparison.Ordinal) && tag.Length > "theme:".Length)
                {
                    families.Add(tag["theme:".Length..]);
                }
            }
        }

        return families;
    }

    private static IReadOnlyList<string> WrittenFactTypes(Storylet payload)
    {
        var result = new List<string>();
        foreach (var effect in payload.Effects)
        {
            foreach (var factType in FactCalls(effect))
            {
                result.Add(factType);
            }
        }

        return result;
    }

    private static IEnumerable<string> FactCalls(string source)
    {
        var parsed = CelParser.Parse(source);
        return FactCalls(parsed);
    }

    private static IEnumerable<string> FactCalls(CelExpression expression)
    {
        switch (expression)
        {
            case CelCall call:
                if (call.Target is CelIdentifier { Name: "fact" }
                    && call.Arguments.Count > 0
                    && call.Arguments[0].Value is CelString factType)
                {
                    yield return factType.Value;
                }

                foreach (var argument in call.Arguments)
                {
                    foreach (var nested in FactCalls(argument.Value))
                    {
                        yield return nested;
                    }
                }

                break;
            case CelMember member:
                foreach (var nested in FactCalls(member.Target))
                {
                    yield return nested;
                }

                break;
            case CelUnary unary:
                foreach (var nested in FactCalls(unary.Operand))
                {
                    yield return nested;
                }

                break;
            case CelBinary binary:
                foreach (var nested in FactCalls(binary.Left))
                {
                    yield return nested;
                }

                foreach (var nested in FactCalls(binary.Right))
                {
                    yield return nested;
                }

                break;
            case CelConditional conditional:
                foreach (var nested in FactCalls(conditional.Condition)
                    .Concat(FactCalls(conditional.WhenTrue))
                    .Concat(FactCalls(conditional.WhenFalse)))
                {
                    yield return nested;
                }

                break;
            case CelList list:
                foreach (var item in list.Items)
                {
                    foreach (var nested in FactCalls(item))
                    {
                        yield return nested;
                    }
                }

                break;
            case CelObject obj:
                foreach (var field in obj.Fields)
                {
                    foreach (var nested in FactCalls(field.Value))
                    {
                        yield return nested;
                    }
                }

                break;
        }
    }

    /// <summary>
    /// The fact types a precondition requires to be PRESENT: <c>exists(fact('X', …))</c> and <c>count(fact('X', …)) >= 1</c>
    /// that are not under a <c>not</c>. A repeat guard (<c>not exists(...)</c>) is not a requirement and is ignored; that
    /// distinction is the whole reason the display entry acts could be state-only while their chain could still climb.
    /// </summary>
    private static IReadOnlyList<string> PositiveFactTypes(string precondition)
    {
        var found = new SortedSet<string>(StringComparer.Ordinal);
        Walk(CelParser.Parse(precondition), negated: false, found);
        return [.. found];
    }

    private static void Walk(CelExpression expression, bool negated, ISet<string> found)
    {
        switch (expression)
        {
            case CelCall call:
                if (!negated && call.Target is CelIdentifier identifier)
                {
                    if (string.Equals(identifier.Name, "exists", StringComparison.Ordinal)
                        && call.Arguments.Count == 1
                        && call.Arguments[0].Value is CelCall factCall
                        && factCall.Target is CelIdentifier { Name: "fact" }
                        && factCall.Arguments.Count > 0
                        && factCall.Arguments[0].Value is CelString factType)
                    {
                        found.Add(factType.Value);
                    }
                    else if (string.Equals(identifier.Name, "count", StringComparison.Ordinal)
                        && call.Arguments.Count > 0
                        && call.Arguments[0].Value is CelCall counted
                        && counted.Target is CelIdentifier { Name: "fact" }
                        && counted.Arguments.Count > 0
                        && counted.Arguments[0].Value is CelString countedType)
                    {
                        found.Add(countedType.Value);
                    }
                }

                foreach (var argument in call.Arguments)
                {
                    Walk(argument.Value, negated, found);
                }

                break;
            case CelMember member:
                Walk(member.Target, negated, found);
                break;
            case CelUnary unary:
                Walk(unary.Operand, negated || string.Equals(unary.Operator, "not", StringComparison.Ordinal), found);
                break;
            case CelBinary binary:
                Walk(binary.Left, negated, found);
                Walk(binary.Right, negated, found);
                break;
            case CelConditional conditional:
                Walk(conditional.Condition, negated, found);
                Walk(conditional.WhenTrue, negated, found);
                Walk(conditional.WhenFalse, negated, found);
                break;
            case CelList list:
                foreach (var item in list.Items)
                {
                    Walk(item, negated, found);
                }

                break;
            case CelObject obj:
                foreach (var field in obj.Fields)
                {
                    Walk(field.Value, negated, found);
                }

                break;
        }
    }

    private static SortedDictionary<string, Storylet> Storylets()
    {
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var entry in LoadPack())
        {
            if (entry.Kind == CatalogKinds.Storylet && entry.Payload is Storylet payload)
            {
                storylets[entry.EntryId] = payload;
            }
        }

        return storylets;
    }

    private static IReadOnlyList<CatalogEntryPayload> LoadPack()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
