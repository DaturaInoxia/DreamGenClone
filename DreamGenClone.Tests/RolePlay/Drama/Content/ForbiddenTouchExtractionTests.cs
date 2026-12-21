using System.Text.RegularExpressions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The live <c>DRAMA-EXT-001</c> from session <c>99ce0d4b-5a42-4f2b-b474-9485561008f3</c> step 3. The step failed the
/// extractor's reconciliation, not the policy: a Crossing is <c>RejectStep</c> and the plan had decided no crossing, yet
/// the prose-originated <c>forbidden-touch</c> fact ("She reached out and straightened the collar of his shirt, a small,
/// deliberate touch, and left her hand there a moment.") counted as one. The fact type's extraction hint was "Physical
/// contact charged with forbidden attraction." — words the sentence matches while the event (contact the situation
/// forbids, carrying sexual intent) is exactly what an ordinary marital gesture is not.
/// <para>
/// KIND OF TEST: prompt-level. A live model is not available in the suite, so this asserts the two things a live call
/// would depend on: (1) the shipped hint names the live act in its "not this" clause, and (2) the rendered extraction
/// prompt that is actually sent carries that hint next to the scene. It does not invoke an LLM.
/// </para>
/// </summary>
public sealed class ForbiddenTouchExtractionTests
{
    private const string LiveSession = "99ce0d4b-5a42-4f2b-b474-9485561008f3";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private const string LiveSentence =
        "She reached out and straightened the collar of his shirt, a small, deliberate touch, and left her hand there "
        + "a moment.";

    // "add(agent(a).sex.libido, 1)" -> path "agent(a).sex.libido", value "1".
    private static readonly Regex EffectShape = new(
        @"^(?<op>[a-z]+)\((?<path>[a-z]+\([^)]*\)\.[A-Za-z0-9_.]+),\s*(?<value>[^),]+)\)$",
        RegexOptions.CultureInvariant);

    [Fact]
    public void LiveCollarStraighten_HintNamesTheActAsNotThisFact()
    {
        var hint = LoadFactType("forbidden-touch").Payload.ExtractionHint;

        // The event is stated as the situation forbidding the contact, not as any charged contact...
        Assert.Contains("the situation forbids", hint, StringComparison.Ordinal);
        Assert.Contains("carries sexual intent", hint, StringComparison.Ordinal);
        Assert.Contains("touch between the wife and the other man", hint, StringComparison.Ordinal);

        // ...and the live sentence's own act is named in the exclusion clause, not left to the model's judgement.
        var exclusion = hint.IndexOf("Not ordinary affection", StringComparison.Ordinal);
        Assert.True(exclusion > 0, $"the hint has no 'not this' clause: {hint}");
        Assert.Contains("grooming", hint, StringComparison.Ordinal);
        Assert.Contains("helping someone with their clothing", hint, StringComparison.Ordinal);
        Assert.Contains("long-married couple's casual touch", hint, StringComparison.Ordinal);
        Assert.Contains("straightening a husband's collar", hint, StringComparison.Ordinal);

        // The collar claim sits after the exclusion, so the only place the live behaviour appears is "not this".
        Assert.True(
            hint.IndexOf("collar", StringComparison.Ordinal) > exclusion,
            $"the live act is not inside the exclusion clause: {hint}");

        // The old, over-broad hint is gone.
        Assert.DoesNotContain("Physical contact charged with forbidden attraction", hint, StringComparison.Ordinal);
    }

    [Fact]
    public void LiveCollarStraighten_RenderedExtractionPrompt_CarriesTheNarrowedHint()
    {
        var factTypes = LoadFactTypes(FactCategory.LoadBearing);
        var request = new ExtractionRequest(
            LiveSession,
            "live-step-3",
            3,
            22 * 60,
            [
                new ExtractionPosition(KenAgent, "Ken", AgentControl.Engine, LiveSentence, string.Empty, LiveSentence),
            ],
            [],
            factTypes,
            SceneText: LiveSentence,
            Locations: DramaFixtures.Locations());

        // The prompt is canonical camelCase JSON, so an apostrophe arrives as \u0027; normalize it so the assertions read
        // as the text the model actually sees.
        var prompt = ExtractionPromptTemplate.BuildUserPrompt(request).Replace("\\u0027", "'", StringComparison.Ordinal);

        // The scene the live step rendered is in the prompt, and next to it the narrowed hint for the type the extraction
        // claimed. Apostrophes need no JSON escaping, so the hint text appears verbatim.
        Assert.Contains(LiveSentence, prompt, StringComparison.Ordinal);
        Assert.Contains("\"factTypeId\":\"forbidden-touch\"", prompt, StringComparison.Ordinal);
        Assert.Contains("straightening a husband's collar", prompt, StringComparison.Ordinal);
        Assert.Contains("the situation forbids", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Physical contact charged with forbidden attraction", prompt, StringComparison.Ordinal);

        // Every load-bearing type is pinned into the prompt; forbidden-touch is one of them, with the exclusion it needs.
        Assert.Contains("\"extractionHint\":", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("\"extractionHint\":\"Legacy semantic event", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ForbiddenTouch_EffectsAreTheSingleIntendedSet()
    {
        var effects = LoadFactType("forbidden-touch").Payload.Effects;

        Assert.Equal(
            new[]
            {
                "add(agent(a).sex.libido, 1)",
                "add(agent(a).disposition.conscience, -3)",
                "add(agent(a).disposition.impulseControl, -1)",
                "add(agent(a).disposition.boundaryFirmness, -1)",
                "add(agent(b).disposition.conscience, -3)",
                "add(agent(b).disposition.boundaryFirmness, -1)",
            },
            effects);

        // The defect was one libido add per legacy theme variant (+1, +2, +3 = +6) on top of the conscience add.
        Assert.Single(effects, effect => effect.StartsWith("add(agent(a).sex.libido", StringComparison.Ordinal));
        Assert.Single(effects, effect => effect.StartsWith("add(agent(a).disposition.conscience", StringComparison.Ordinal));

        // D-293 (2026-12-09, operator ruling): the TOUCHED person moves too. The extraction writes the actor in `a`
        // ({a: other man, b: wife}), so booking the whole event to `a` left the wife's line untouched.
        Assert.Single(effects, effect => effect.StartsWith("add(agent(b).disposition.conscience", StringComparison.Ordinal));
        Assert.Single(effects, effect => effect.StartsWith("add(agent(b).disposition.boundaryFirmness", StringComparison.Ordinal));
    }

    [Fact]
    public void Pack_EachFactType_MovesEachDimensionAtMostOnce_AndInOneDirection()
    {
        var offenders = new List<string>();
        foreach (var entry in LoadFactTypes(category: null))
        {
            var byDimension = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var effect in entry.Payload.Effects)
            {
                var match = EffectShape.Match(effect);
                if (!match.Success)
                {
                    offenders.Add($"{entry.Id}: effect '{effect}' is not an add(op(path, value)) the guard can read");
                    continue;
                }

                var path = match.Groups["path"].Value;
                if (!byDimension.TryGetValue(path, out var onPath))
                {
                    onPath = [];
                    byDimension[path] = onPath;
                }

                onPath.Add(effect);
            }

            foreach (var (path, onPath) in byDimension)
            {
                if (onPath.Count > 1)
                {
                    offenders.Add($"{entry.Id}: '{path}' moved {onPath.Count} times ({string.Join(" | ", onPath)})");
                }

                var signs = onPath
                    .Select(effect => EffectShape.Match(effect).Groups["value"].Value.TrimStart().StartsWith('-'))
                    .Distinct()
                    .Count();
                if (signs > 1)
                {
                    offenders.Add($"{entry.Id}: '{path}' moved in both directions ({string.Join(" | ", onPath)})");
                }
            }
        }

        Assert.Empty(offenders);
    }

    private static FactTypeEntry LoadFactType(string entryId)
        => LoadFactTypes(category: null).Single(entry => entry.Id == entryId);

    private static IReadOnlyList<FactTypeEntry> LoadFactTypes(FactCategory? category)
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<FactTypeEntry>();
        foreach (var file in Directory
                     .EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.FactType, StringComparison.Ordinal))
            {
                continue;
            }

            var payload = Assert.IsType<FactType>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            if (category is null || payload.Category == category)
            {
                entries.Add(new FactTypeEntry(entry.EntryId, payload));
            }
        }

        return entries;
    }
}
