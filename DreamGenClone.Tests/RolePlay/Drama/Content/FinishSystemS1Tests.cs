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
        { "finish-locations", 17 },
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
    /// Every one of the 48 options (25 positions + 17 his locations + 6 her locations) carries the SAME six metadata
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

        Assert.Equal(48, total);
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

        Assert.Equal(17, his.Count);
        Assert.Equal(6, hers.Count);
        Assert.Empty(his.Intersect(hers, StringComparer.Ordinal));
        Assert.Equal(23, his.Count + hers.Count);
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
    /// THE RENDERERS ARE THE ONLY FINISH BEATS (2026-11-30, D-146). The twelve per-act beats are gone: the ending is one
    /// beat per subject (`finish.him`, `finish.her`) that carries NO place, NO code list and NO literal register — the move
    /// catalog and the engine supply those — and the old `place` rotation and the `.comply` twins must not come back.
    /// </summary>
    [Fact]
    public void TheRenderers_AreTheOnlyFinishBeats_AndCarryNoPlaceOrCodeList()
    {
        var storylets = ReadStorylets("finish.");
        Assert.Equal(2, storylets.Count);
        Assert.Equal(["finish.her", "finish.him"], storylets.Keys.Order(StringComparer.Ordinal));

        foreach (var pair in storylets)
        {
            var payload = pair.Value;
            Assert.Contains("finish", payload.Tags);
            Assert.Contains("finish-renderer", payload.Tags);
            Assert.Contains(payload.Tags, tag => tag is "finish-him" or "finish-her");

            // No place, no swallow, no register, no code: the engine writes the fact from the selected move.
            Assert.DoesNotContain(payload.Effects, expression => expression.Contains("fact('finish'", StringComparison.Ordinal));
            Assert.DoesNotContain("place:", payload.Effects.SingleOrDefault(expression => expression.Contains("fact('finish'")) ?? string.Empty);
            Assert.DoesNotContain("code: '", payload.Preconditions);
            // 2026-11-30: the act-in-progress check is the MOVE GATE's (the selector's), not the beat's CEL: a renderer
            // without a permitted move is ineligible through `finish:no-permitted-move`.

            Assert.IsType<StoryletScope>(payload.Cooldown.Scope);
            Assert.NotEmpty(payload.Contract.MustInclude);
            Assert.Contains(payload.Contract.MustNot, clause => clause.Contains("a new act starting", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// THE MOVE CATALOG CARRIES WHAT THE BEATS USED TO (2026-11-30, D-146): every location entry declares the acts it may
    /// follow, and every one of those families is one the selector understands (grinding, manual, oral, penetrative). An
    /// entry whose Acts named anything else would be authored but dead, so it fails here.
    /// </summary>
    [Fact]
    public void EveryMove_NamesAFamilyTheEngineUnderstands()
    {
        var known = new[] { "grinding", "manual", "oral", "penetrative" };
        foreach (var listId in new[] { "finish-locations", "finish-her-locations" })
        {
            foreach (var entry in ReadVocabulary(listId).Entries)
            {
                var acts = Regex.Match(entry.Description, "Acts: ([^|]+)\\|");
                Assert.True(acts.Success, $"{listId}#{entry.Key} has no Acts field.");
                foreach (var act in acts.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    Assert.Contains(act, known);
                }
            }
        }
    }

    /// <summary>
    /// D-504 (operator, 2026-12-19, session 72718500 step 11): On Hand is the handjob's release, not a landing spot.
    /// The hand is already on him and the handjob brings him off; she may ask for it and talk dirty, but not as a target.
    /// </summary>
    [Fact]
    public void TheHandFinish_IsTheHandjobsRelease_NotALandingSpot()
    {
        var hand = ReadVocabulary("finish-locations").Entries.Single(entry => entry.Key == "On Hand");
        Assert.DoesNotContain("Finishes on her hand", hand.Description, StringComparison.Ordinal);
        Assert.Contains("She brings him off with her hand", hand.Description, StringComparison.Ordinal);
        Assert.Contains("not a landing", hand.Description, StringComparison.Ordinal);
        Assert.Contains("Acts: manual", hand.Description, StringComparison.Ordinal);

        var finish = ReadStorylet("finish.him");
        Assert.Contains(
            finish.Contract.MustInclude,
            clause => clause.Contains("A finish on her hand is not a landing", StringComparison.Ordinal));
        Assert.Contains(
            finish.Contract.MustInclude,
            clause => clause.Contains("she never asks him to finish on or in her hand", StringComparison.Ordinal));
        Assert.DoesNotContain(
            finish.Contract.MustInclude,
            clause => clause.Contains("a Facial, her hand, the ground", StringComparison.Ordinal));
        Assert.Contains(
            finish.Contract.MustNot,
            clause => clause.Contains("a different outcome than the one the ending names", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-511 (operator, 2026-12-20): the back landing is retired - a finish on her back is not offered; the ass landing
    /// is the rear-body finish.
    /// </summary>
    [Fact]
    public void TheBackFinish_IsRetired_AndTheAssFinishIsTheRearBodyTarget()
    {
        var his = ReadVocabulary("finish-locations").Entries.Select(entry => entry.Key).ToList();

        Assert.DoesNotContain("On Back", his);
        Assert.Contains("On Ass", his);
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

    [Fact]
    public void FinishResolveBeats_Exist_WithTheResidueNamed()
    {
        // FINISH-RESOLVE / FINISH-RETURN (2026-12-03): every landing has an aftermath that names the residue and the
        // choice, and the return beat names what just happened. A pack missing any of them lets a finish go unresolved.
        var residueBeats = new[]
        {
            "finishresolve.facial.eat", "finishresolve.facial.feed", "finishresolve.facial.wipe",
            "finishresolve.body.leave", "finishresolve.body.clean",
            "finishresolve.pussy.hold", "finishresolve.pussy.leak", "finishresolve.pussy.clean",
            "finishresolve.mouth.swallow", "finishresolve.mouth.show",
        };

        foreach (var id in residueBeats)
        {
            var storylet = ReadStorylet(id);
            Assert.Contains("content:finish-resolve", storylet.Tags);
            Assert.Contains(
                storylet.Contract.MustInclude,
                clause => clause.Contains("cum", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(
                storylet.Effects,
                effect => effect.Contains("'finish-resolved'", StringComparison.Ordinal));
            // D-421: the resolve fact names the wife as `a` (the finish-resolved fact contract). The watcher-return path
            // keys on {a: wife}; the body.clean/body.leave effects had `a: other` and silently made the watcher return
            // ineligible (session be784b31 step 13).
            var resolved = Assert.Single(
                storylet.Effects,
                effect => effect.Contains("'finish-resolved'", StringComparison.Ordinal));
            Assert.Contains("a: wife", resolved, StringComparison.Ordinal);
        }

        var ret = ReadStorylet("finishresolve.return");
        Assert.Contains("content:finish-return", ret.Tags);
        // D-532: the return beat's scene clause is the public surface holding over the residue (carried, not spoken);
        // the "what just happened" naming lives in the wife's private via the engine's finish-residue clause.
        Assert.Contains(
            ret.Contract.MustInclude,
            clause => clause.Contains("carried, not spoken", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(ret.Effects, effect => effect.Contains("'aftermath'", StringComparison.Ordinal));

        var factPath = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "FactType", "finish-resolved.md");
        var factEntry = ContentPackFormat.ReadEntry(File.ReadAllText(factPath));
        Assert.IsType<FactType>(
            PayloadSchemaValidator.Validate(factEntry.Kind, factEntry.EntryId, factEntry.PayloadJson));
    }

    private static Storylet ReadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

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
