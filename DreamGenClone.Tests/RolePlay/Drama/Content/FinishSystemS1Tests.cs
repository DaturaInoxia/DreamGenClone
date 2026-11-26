using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.Templates;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// S1 of the finish system (FINISH-SYSTEM-DESIGN, pack <c>drama-core@1.3.0</c>): the ONE willingness surface and its two
/// projections, asserted against the committed pack rather than against the generator's intentions. Every assertion here
/// is one the design's §F S1 verification list names, and each is written so a hand edit of a generated entry fails it
/// (P9: generated artefacts are never hand-edited).
/// </summary>
public sealed class FinishSystemS1Tests
{
    private const string PackRoot = "content/drama";

    /// <summary>The nine finish vocabularies and their expected entry counts (§C.1).</summary>
    public static TheoryData<string, int> FinishVocabularies => new()
    {
        { "finish-locations", 16 },
        { "finish-her-locations", 6 },
        { "finish-her-registers", 8 },
        { "finish-positions", 25 },
        { "finish-facial", 6 },
        { "finish-receptivity", 8 },
        { "finish-control", 3 },
        { "finish-transitions", 7 },
        { "finish-bands", 3 },
    };

    [Theory]
    [MemberData(nameof(FinishVocabularies))]
    public void FinishVocabulary_HasItsDesignedEntryCount(string listId, int expected)
    {
        var vocabulary = ReadVocabulary(listId);
        Assert.Equal(listId, vocabulary.ListId);
        Assert.Equal(expected, vocabulary.Entries.Count);
        Assert.Equal(expected, vocabulary.Entries.Select(entry => entry.Key).Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>
    /// Every one of the 47 options (25 positions + 16 his locations + 6 her locations) carries the SAME six metadata
    /// fields (§A.8.1). The check reads the committed description, so the vocabulary — not a code comment — is the record
    /// the writer and the editor see.
    /// </summary>
    [Fact]
    public void EveryOptionEntry_CarriesTheMetadataBlock()
    {
        var optionLists = new[] { "finish-locations", "finish-her-locations", "finish-positions" };
        var total = 0;
        foreach (var listId in optionLists)
        {
            var vocabulary = ReadVocabulary(listId);
            total += vocabulary.Entries.Count;
            foreach (var entry in vocabulary.Entries)
            {
                foreach (var field in new[] { "Acts: ", "Control: ", "Submission: ", "Tier: ", "Requires: " })
                {
                    Assert.True(
                        entry.Description.Contains(field, StringComparison.Ordinal),
                        $"{listId}#{entry.Key} is missing '{field.TrimEnd()}' in its description.");
                }
            }
        }

        Assert.Equal(47, total);
    }

    /// <summary>
    /// The 22 <c>place</c> keys are the union of the two location lists and the two lists are disjoint (§C.1). A her
    /// finish and his finish can never be confused by the fact's args.
    /// </summary>
    [Fact]
    public void PlaceKeys_AreTheUnionOfBothLists_AndAreDisjoint()
    {
        var his = ReadVocabulary("finish-locations").Entries.Select(entry => entry.Key).ToHashSet(StringComparer.Ordinal);
        var hers = ReadVocabulary("finish-her-locations").Entries.Select(entry => entry.Key).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(16, his.Count);
        Assert.Equal(6, hers.Count);
        Assert.Empty(his.Intersect(hers, StringComparer.Ordinal));
        Assert.Equal(22, his.Count + hers.Count);
    }

    /// <summary>
    /// The 25 position keys are the legacy NAMES, converted, and no GUID survives into the pack (POSITION-MATRIX-FIT
    /// §A.4's live regression: the legacy prompt printed raw ids).
    /// </summary>
    [Fact]
    public void PositionKeys_AreNames_AndCarryNoGuid()
    {
        var positions = ReadVocabulary("finish-positions");
        Assert.Equal(25, positions.Entries.Count);

        var guid = new Regex("[0-9a-f]{32}", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        foreach (var entry in positions.Entries)
        {
            Assert.DoesNotMatch(guid, entry.Key);
            Assert.DoesNotMatch(guid, entry.Description);
        }

        Assert.Contains("Missionary", positions.Entries.Select(entry => entry.Key));
        Assert.Contains("Doggy Style", positions.Entries.Select(entry => entry.Key));
        Assert.Contains("Side-by-Side (Face to Face)", positions.Entries.Select(entry => entry.Key));
    }

    /// <summary>
    /// Twelve finish storylets (§C.2), each with the willingness tier recorded in its effect, the tag-scoped cooldown on
    /// the shared <c>finish</c> tag, and the finish contract's four parts.
    /// </summary>
    [Fact]
    public void TheFinishFamily_IsTwelveStorylets_WithTierAndNoSceneCooldown()
    {
        var storylets = ReadStorylets("finish.");
        Assert.Equal(12, storylets.Count);

        var will = 0;
        var comply = 0;
        foreach (var pair in storylets)
        {
            var payload = pair.Value;
            Assert.Contains("finish", payload.Tags);
            Assert.Equal(3, payload.IntensityBand.Min);
            Assert.Equal(4, payload.IntensityBand.Max);
            // 2026-11-20 scene loop: no cooldown inside an open scene. The old tag-scoped one-beat block is what made a
            // consecutive escalation impossible; a zero-step storylet-scoped cooldown is the payload's "no block".
            Assert.Equal(0, payload.Cooldown.Steps);
            Assert.IsType<StoryletScope>(payload.Cooldown.Scope);

            var effect = payload.Effects.Single(expression => expression.Contains("fact('finish'", StringComparison.Ordinal));
            if (effect.Contains("willingness: 'comply'", StringComparison.Ordinal))
            {
                comply++;
            }
            else
            {
                Assert.Contains("willingness: 'will'", effect);
                will++;
            }

            Assert.Contains(payload.Effects, expression => expression.Contains("memory.lastFinishIntensity", StringComparison.Ordinal));
            Assert.Contains(payload.Effects, expression => expression.Contains("peakFinishIntensity", StringComparison.Ordinal));
            Assert.NotEmpty(payload.Contract.MustInclude);
            Assert.Contains(payload.Contract.MustNot, clause => clause.Contains("No other character", StringComparison.Ordinal));
        }

        Assert.Equal(8, will);
        Assert.Equal(4, comply);
    }

    /// <summary>
    /// Decision 24: destroyed self-regard refuses. Every comply storylet carries the floor, and no will storylet admits a
    /// submission-flavoured option — the flag is what decides the tier.
    /// </summary>
    [Fact]
    public void ComplyStorylets_CarryTheSelfRegardFloor_AndWillStorylets_AdmitNoSubmissionOption()
    {
        var submission = new HashSet<string>(StringComparer.Ordinal);
        foreach (var listId in new[] { "finish-locations", "finish-her-locations", "finish-positions" })
        {
            foreach (var entry in ReadVocabulary(listId).Entries)
            {
                if (entry.Description.Contains("Submission: yes", StringComparison.Ordinal))
                {
                    submission.Add(entry.Key);
                }
            }
        }

        Assert.NotEmpty(submission);

        foreach (var pair in ReadStorylets("finish."))
        {
            var payload = pair.Value;
            var effect = payload.Effects.Single(expression => expression.Contains("fact('finish'", StringComparison.Ordinal));
            var place = Regex.Match(effect, "place: '([^']+)'").Groups[1].Value;

            if (effect.Contains("willingness: 'comply'", StringComparison.Ordinal))
            {
                Assert.Contains("agent(wife).disposition.selfRegard >= 40", payload.Preconditions);
                Assert.Contains("agent(other).disposition.assertiveness >= agent(wife).disposition.assertiveness + 15", payload.Preconditions);
            }
            else
            {
                Assert.DoesNotContain("agent(wife).disposition.selfRegard >=", payload.Preconditions);
                Assert.False(submission.Contains(place), $"{pair.Key} is a will-tier storylet but writes submission-flavoured '{place}'.");
            }
        }
    }

    /// <summary>
    /// Every finish variant writes a <c>position</c> the act can reach (§C.5.1). The position's hosting acts live in its
    /// vocabulary entry, so this checks the committed payloads against the committed vocabulary — the generator error the
    /// design names becomes a test failure instead.
    /// </summary>
    [Fact]
    public void EveryFinishVariant_WritesAPositionLegalForItsAct()
    {
        var positions = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var entry in ReadVocabulary("finish-positions").Entries)
        {
            var acts = Regex.Match(entry.Description, "Acts: ([^|]+)\\|");
            Assert.True(acts.Success, $"position '{entry.Key}' has no Acts field.");
            positions[entry.Key] = acts.Groups[1].Value
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
        }

        foreach (var pair in ReadStorylets("finish."))
        {
            var effect = pair.Value.Effects.Single(expression => expression.Contains("fact('finish'", StringComparison.Ordinal));
            var act = Regex.Match(effect, "act: '([^']+)'").Groups[1].Value;
            var position = Regex.Match(effect, "position: '([^']+)'").Groups[1].Value;
            Assert.True(positions.ContainsKey(position), $"{pair.Key} writes unknown position '{position}'.");
            Assert.Contains(act, positions[position]);
        }
    }

    /// <summary>
    /// The six her-locations are all reachable by an S1 family (design C.5 rule ii: every her entry must be reachable or it
    /// is not authored). <c>His Thigh</c> and <c>Inside Her</c> are why the grinding-her and penetrative-her families
    /// ship in S1 rather than S3.
    /// </summary>
    [Fact]
    public void EveryHerLocation_IsWrittenByAnS1Family()
    {
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in ReadStorylets("finish."))
        {
            var effect = pair.Value.Effects.Single(expression => expression.Contains("fact('finish'", StringComparison.Ordinal));
            if (effect.Contains("herRegister:", StringComparison.Ordinal))
            {
                written.Add(Regex.Match(effect, "place: '([^']+)'").Groups[1].Value);
            }
        }

        foreach (var entry in ReadVocabulary("finish-her-locations").Entries)
        {
            // Only the primary landing is written by an S1 variant; the others are its admitted alternatives, named in the
            // contract. A her location no family names at all would be dead content.
            var named = ReadStorylets("finish.")
                .Any(pair => pair.Key.Contains(".her", StringComparison.Ordinal)
                    && pair.Value.Contract.MustInclude.Any(clause => clause.Contains(Noun(entry.Key), StringComparison.OrdinalIgnoreCase)));
            Assert.True(
                written.Contains(entry.Key) || named,
                $"her location '{entry.Key}' is named by no S1 finish storylet.");
        }
    }

    private static string Noun(string key) => key switch
    {
        "His Fingers" => "his fingers",
        "Her Own Hand" => "her own hand",
        "His Thigh" => "his thigh",
        "His Mouth" => "his mouth",
        "On His Face" => "on his face",
        "Inside Her" => "around him, inside her",
        _ => key,
    };

    /// <summary>
    /// The body/technique dimensions are genesis-only by declaration (§B.1): no storylet may write one. The payload field is
    /// not enforced by the runtime, so this test is the guard the design promised.
    /// </summary>
    [Fact]
    public void NoStoryletWritesAGenesisOnlyDimension()
    {
        var genesisOnly = new[]
        {
            "sex.stamina", "sex.recovery", "sex.ejaculationIntensity", "sex.sensitivity", "sex.lubrication",
            "sex.orgasmicCapacity", "sex.endowmentLength", "sex.endowmentGirth", "sex.oralSkill",
            "sex.sexualConfidence", "sex.vaginocervicalResponsiveness",
        };

        foreach (var pair in ReadStorylets(string.Empty))
        {
            foreach (var effect in pair.Value.Effects)
            {
                // A READ is legitimate — the finish effect records the body attribute as the fact's `volume`. Only a WRITE
                // to a genesis-only dimension is the defect (set/add target the path as their first argument).
                if (!effect.StartsWith("set(", StringComparison.Ordinal) && !effect.StartsWith("add(", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (var dimension in genesisOnly)
                {
                    Assert.False(
                        effect.Contains(dimension + ",", StringComparison.Ordinal),
                        $"{pair.Key} writes genesis-only '{dimension}': {effect}");
                }
            }
        }
    }

    /// <summary>
    /// One mapping, no second copy: every catalog level maps to its table value, a blank is the documented default, and
    /// <c>vaginocervicalResponsiveness</c> defaults to 40 (not 50) because the scale is asymmetric in the population.
    /// </summary>
    [Fact]
    public void PhysicalAttributesMapping_MapsEveryLevel_AndDefaultsBlank()
    {
        foreach (var scale in PhysicalAttributesMapping.All)
        {
            Assert.Equal(scale.Levels.Count, scale.Values.Count);
            for (var i = 0; i < scale.Levels.Count; i++)
            {
                var (value, mapped) = scale.Map(scale.Levels[i]);
                Assert.True(mapped, $"scale '{scale.Dimension}' level '{scale.Levels[i]}' did not map.");
                Assert.Equal(scale.Values[i], value);
            }

            Assert.Equal(scale.Default, scale.Map(null).Value);
            Assert.Equal(scale.Default, scale.Map("not a level").Value);
        }

        Assert.Equal(50m, PhysicalAttributesMapping.Stamina.Map(null).Value);
        Assert.Equal(40m, PhysicalAttributesMapping.VaginocervicalResponsiveness.Map(null).Value);
        Assert.Equal(11, PhysicalAttributesMapping.All.Count);
    }

    /// <summary>
    /// The dimensions the projection writes exist in the registry AND in the pack with the right owner, and the two
    /// symmetric dyad writes are covered by the one symmetric-dyad list (§B.1.2's write rule).
    /// </summary>
    [Fact]
    public void TheNewDimensions_AreInTheRegistry_AndThePack()
    {
        var expected = new[]
        {
            "agent.sex.stamina", "agent.sex.recovery", "agent.sex.ejaculationIntensity", "agent.sex.sensitivity",
            "agent.sex.lubrication", "agent.sex.orgasmicCapacity", "agent.sex.endowmentLength",
            "agent.sex.endowmentGirth", "agent.sex.oralSkill", "agent.sex.sexualConfidence",
            "agent.sex.vaginocervicalResponsiveness", "agent.affect.oversensitivity",
            "agent.memory.lastFinishIntensity", "dyad.peakFinishIntensity",
        };

        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRoot, "DimensionDefinition");
        var inPack = new HashSet<string>(
            Directory.EnumerateFiles(packDir, "*.md").Select(file => Path.GetFileNameWithoutExtension(file)),
            StringComparer.Ordinal);

        foreach (var path in expected)
        {
            Assert.Contains(path, inPack);
        }

        Assert.Contains("peakFinishIntensity", DimensionRegistry.SymmetricDyadDimensions);
        Assert.NotNull(DimensionRegistry.Resolve("agent", "sex.stamina".Split('.')));
        Assert.NotNull(DimensionRegistry.Resolve("dyad", "peakFinishIntensity".Split('.')));
        Assert.NotNull(DimensionRegistry.Resolve("world", "scene.number".Split('.')));
        Assert.Null(DimensionRegistry.ResolveNumericSpec("world", "scene.number".Split('.')));
        Assert.Equal(14, expected.Length);
    }

    /// <summary>The fact types S1 adds, with the classification the architecture requires (§B.2).</summary>
    [Fact]
    public void TheFourFinishFactTypes_HaveTheDesignedShape()
    {
        var factDir = Path.Combine(TestRepositoryRoot.Find(), PackRoot, "FactType");
        var payloads = new Dictionary<string, FactType>(StringComparer.Ordinal);
        foreach (var name in new[] { "finish", "scene-open", "scene-close", "climax-event" })
        {
            var file = Path.Combine(factDir, name + ".md");
            Assert.True(File.Exists(file), $"missing fact type '{name}'.");
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            payloads[name] = Assert.IsType<FactType>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        }

        var finish = payloads["finish"];
        Assert.Equal(FactCategory.LoadBearing, finish.Category);
        Assert.Equal(FactObservability.Observable, finish.Observability);
        Assert.Equal(OutcomeClass.Crossing, finish.OutcomeClass);
        Assert.Empty(finish.Effects);
        Assert.Equal(
            ["a", "b", "place", "act", "control", "receptivity", "face", "swallow", "volume", "herRegister", "scene",
                "position", "day", "intensity", "tier", "type", "willingness"],
            finish.Args.Select(arg => arg.Name));
        Assert.True(finish.Args.Single(arg => arg.Name == "place").Required);
        Assert.True(finish.Args.Single(arg => arg.Name == "act").Required);

        foreach (var sceneType in new[] { "scene-open", "scene-close" })
        {
            var payload = payloads[sceneType];
            Assert.Equal(FactCategory.Texture, payload.Category);
            Assert.Equal(OutcomeClass.Presence, payload.OutcomeClass);
            Assert.Null(payload.PresenceEffect);
            Assert.Empty(payload.Effects);
        }

        Assert.Contains(payloads["scene-close"].Args, arg => arg.Name == "reason" && arg.Required);
        Assert.Equal(FactCategory.LoadBearing, payloads["climax-event"].Category);
        Assert.Equal(OutcomeClass.Crossing, payloads["climax-event"].OutcomeClass);
    }

    // ── pack readers ──────────────────────────────────────────────────────────────────────────────────────────────

    private static Vocabulary ReadVocabulary(string listId)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), PackRoot, "Vocabulary", listId + ".md");
        Assert.True(File.Exists(file), $"missing vocabulary '{listId}'.");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        Assert.Equal(CatalogKinds.Vocabulary, entry.Kind);
        return Assert.IsType<Vocabulary>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static SortedDictionary<string, Storylet> ReadStorylets(string prefix)
    {
        var dir = Path.Combine(TestRepositoryRoot.Find(), PackRoot, "Storylet");
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(dir, "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!entry.EntryId.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            storylets[entry.EntryId] = Assert.IsType<Storylet>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        }

        return storylets;
    }
}
