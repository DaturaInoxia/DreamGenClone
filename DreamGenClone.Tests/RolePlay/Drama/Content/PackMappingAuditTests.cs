using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// PACK MAPPING AUDIT (2026-12-03): the static half of the beat-by-beat error loop. It checks every storylet's
/// cross-references in one pass instead of discovering them at session time:
/// <list type="number">
/// <item>every fact type it writes or reads exists;</item>
/// <item>every role its expressions name is declared by the storylet (the DRAMA-CEL-003 class);</item>
/// <item>every agent dimension it reads or writes is a DimensionDefinition;</item>
/// <item>every check names a declared subject;</item>
/// <item>every relocation is one of the three policies (a policy is not a place id);</item>
/// <item>every HIS finish place has a resolve beat (her locations are her own climax register, not a residue).</item>
/// </list>
/// A failure here is a mapping bug caught before a night, not after.
/// </summary>
public sealed class PackMappingAuditTests
{
    private static readonly string Root = TestRepositoryRoot.Find();

    private static readonly Regex FactPattern = new(@"fact\(\s*'([^']+)'", RegexOptions.CultureInvariant);

    private static readonly Regex RoleCall = new(
        @"\b(?:agent|together|alone|present|location|sees|unobservable|finish_unobservable|dyad|couple|spouse|married|overlap)\(\s*([A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.CultureInvariant);

    private static readonly Regex PairCall = new(
        @"\b(?:together|alone|dyad|couple|sees|unobservable|finish_unobservable|overlap)\(\s*[A-Za-z_][A-Za-z0-9_]*\s*,\s*([A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.CultureInvariant);

    private static readonly Regex DimensionRead = new(
        @"agent\(\s*[A-Za-z_][A-Za-z0-9_]*\s*\)\.([A-Za-z_][A-Za-z0-9_.]*)",
        RegexOptions.CultureInvariant);

    private static readonly IReadOnlyDictionary<string, Storylet> Storylets = LoadAll<Storylet>("Storylet");
    private static readonly IReadOnlyDictionary<string, FactType> FactTypes = LoadAll<FactType>("FactType");
    private static readonly IReadOnlyDictionary<string, DimensionDefinition> Dimensions =
        LoadAll<DimensionDefinition>("DimensionDefinition");

    [Fact]
    public void EveryFactTypeAndDimension_AStoryletNames_Exists()
    {
        var problems = new List<string>();
        foreach (var (id, storylet) in Storylets)
        {
            var text = Expressions(storylet);
            foreach (Match match in FactPattern.Matches(text))
            {
                if (!FactTypes.ContainsKey(match.Groups[1].Value))
                {
                    problems.Add($"{id}: unknown fact type '{match.Groups[1].Value}'");
                }
            }

            foreach (Match match in DimensionRead.Matches(text))
            {
                var path = "agent." + match.Groups[1].Value;
                if (!Dimensions.ContainsKey(path))
                {
                    problems.Add($"{id}: unknown dimension '{path}'");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void EveryRole_AStoryletNames_IsDeclaredByIt()
    {
        // The DRAMA-CEL-003 class: a candidate's expression naming a role the storylet did not bind.
        var problems = new List<string>();
        foreach (var (id, storylet) in Storylets)
        {
            var declared = storylet.Roles.Select(role => role.Name).ToHashSet(StringComparer.Ordinal);
            var named = new HashSet<string>(StringComparer.Ordinal);
            var text = Expressions(storylet);
            foreach (Match match in RoleCall.Matches(text))
            {
                named.Add(match.Groups[1].Value);
            }

            foreach (Match match in PairCall.Matches(text))
            {
                named.Add(match.Groups[1].Value);
            }

            named.Remove("agent");
            named.Remove("world");
            named.Remove("none");
            named.Remove("true");
            named.Remove("false");
            foreach (var role in named.Where(role => !declared.Contains(role)))
            {
                problems.Add($"{id}: names role '{role}' but declares [{string.Join(", ", declared)}]");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void EveryCheck_NamesADeclaredSubject()
    {
        var problems = new List<string>();
        foreach (var (id, storylet) in Storylets)
        {
            var declared = storylet.Roles.Select(role => role.Name).ToHashSet(StringComparer.Ordinal);
            foreach (var check in storylet.Checks)
            {
                if (!string.IsNullOrWhiteSpace(check.SubjectRole) && !declared.Contains(check.SubjectRole))
                {
                    problems.Add($"{id}: check subject '{check.SubjectRole}' is not a declared role");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void EveryRelocation_IsAPolicy_NotAPlace()
    {
        var problems = new List<string>();
        foreach (var (id, storylet) in Storylets)
        {
            if (!string.IsNullOrWhiteSpace(storylet.Relocation)
                && !StoryletRelocations.IsPrivatePolicy(storylet.Relocation))
            {
                problems.Add($"{id}: relocation '{storylet.Relocation}' is not private, private-if-needed or private-room");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void EveryHisFinishPlace_HasAResolveBeat()
    {
        // The her-side locations are her own climax's register, not a residue; only his landing places need a wipe.
        var places = LoadVocabulary("finish-locations");
        var resolveText = string.Join("\n", Storylets.Values
            .Where(storylet => storylet.Tags.Contains("content:finish-resolve", StringComparer.Ordinal))
            .Select(storylet => storylet.Preconditions));
        var missing = places
            .Where(place => !resolveText.Contains($"place: '{place}'", StringComparison.Ordinal))
            .ToList();
        Assert.True(missing.Count == 0, "finish places with no resolve beat: " + string.Join(", ", missing));
    }

    [Fact]
    public void EveryPrecondition_Parses()
    {
        var problems = new List<string>();
        foreach (var (id, storylet) in Storylets)
        {
            try
            {
                CelParser.Parse(storylet.Preconditions);
            }
            catch (Exception ex)
            {
                problems.Add($"{id}: {ex.Message}");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void ResolveBeats_MatchTheFinishByPlaceAndScene_NotByRoleOrder()
    {
        // The engine writes HIS finish as {a: other, b: wife} and HER finish as {a: wife, b: other}; a resolve beat
        // that names a role in the finish pattern only ever matches one of them. 2026-12-03: the resolve beats used
        // {a: wife}, so step 9 of 320112be (his finish, a: other) had no follow-up. Match by place/scene, never by role.
        var problems = new List<string>();
        foreach (var (id, storylet) in Storylets)
        {
            if (!storylet.Tags.Contains("content:finish-resolve", StringComparer.Ordinal))
            {
                continue;
            }

            foreach (Match match in Regex.Matches(storylet.Preconditions, @"fact\(\s*'finish'\s*,\s*\{([^}]*)\}"))
            {
                if (Regex.IsMatch(match.Groups[1].Value, @"\b[ab]\s*:"))
                {
                    problems.Add($"{id}: names a role in the finish pattern '{match.Value}'");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// D-169 (2026-12-04): the writer-facing band lexicon is pack data and is audited like one. It must load as the
    /// <c>dimension-bands</c> Vocabulary, name exactly the ten prose-driving dimensions, every key must be a REAL
    /// <c>DimensionDefinition</c> path (never a typo the prompt would silently skip), and every band must parse into a
    /// short, digit-free word set. Polarity is pinned in <c>DimensionBandLexiconTests</c>, where the words are asserted.
    /// </summary>
    [Fact]
    public void DimensionBandVocabulary_NamesOnlyRealDimensions_AndParses()
    {
        var path = Path.Combine(Root, "content", "drama", "Vocabulary", DimensionBandLexicon.VocabularyId + ".md");
        Assert.True(File.Exists(path), $"the pack is missing {path}");

        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        Assert.Equal(DimensionBandLexicon.VocabularyId, entry.EntryId);
        var vocabulary = Assert.IsType<Vocabulary>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        Assert.Equal(DimensionBandLexicon.VocabularyId, vocabulary.ListId);

        var bands = DimensionBandLexicon.Parse(vocabulary);
        Assert.Equal(
            new[]
            {
                "need.climax",
                "need.sexual",
                "need.novelty",
                "affect.arousal",
                "affect.guilt",
                "disposition.boundaryFirmness",
                "disposition.conscience",
                "disposition.riskTolerance",
                "disposition.attentiveness",
                "drive.pursuit",
            },
            bands.Select(word => word.StatePath).ToArray());

        foreach (var band in bands)
        {
            Assert.True(
                Dimensions.ContainsKey(band.Path),
                $"dimension-bands key '{band.Path}' is not a DimensionDefinition path");
            Assert.StartsWith("agent.", band.Path, StringComparison.Ordinal);

            foreach (var word in new[] { band.Low, band.Mid, band.High })
            {
                Assert.False(string.IsNullOrWhiteSpace(word), $"{band.StatePath} has an empty band word");
                Assert.DoesNotContain(word, character => char.IsDigit(character));
                Assert.InRange(word.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length, 1, 5);
            }

            Assert.False(string.IsNullOrWhiteSpace(band.Label), $"{band.StatePath} has no human label");
            Assert.False(string.IsNullOrWhiteSpace(band.Use), $"{band.StatePath} has no writer use guide");
            Assert.DoesNotContain(band.Use, character => char.IsDigit(character));
            Assert.NotEqual(band.Low, band.High);
        }
    }

    private static string Expressions(Storylet storylet)
    {
        var parts = new List<string>
        {
            storylet.Preconditions,
            storylet.Interest,
            storylet.Intention?.Predicate ?? string.Empty,
        };
        parts.AddRange(storylet.Effects);
        return string.Join("\n", parts);
    }

    private static IReadOnlyList<string> LoadVocabulary(string listId)
    {
        var path = Path.Combine(Root, "content", "drama", "Vocabulary", listId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var vocabulary = Assert.IsType<Vocabulary>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return vocabulary.Entries.Select(item => item.Key).ToList();
    }

    private static IReadOnlyDictionary<string, T> LoadAll<T>(string kind)
    {
        var result = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var path in Directory.GetFiles(Path.Combine(Root, "content", "drama", kind), "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (payload is T typed)
            {
                result[entry.EntryId] = typed;
            }
        }

        return result;
    }
}
