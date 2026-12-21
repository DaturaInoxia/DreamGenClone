using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-186 addendum (2026-12-04): the pack audit checked cross-references by regex but never PARSED the CEL, so a storylet
/// whose effect carried a raw apostrophe inside a single-quoted string (`what: '… a man's voice …'`) passed every static
/// check and then threw <c>DRAMA-CEL-001 expected '}'</c> when a live session evaluated it (session `3e77521e`). This test
/// parses every expression every storylet carries — preconditions, interest, intention, effects, check propensities and
/// check-outcome effects — so a syntax error is a red test, never a dead night.
/// </summary>
public sealed class PackCelSyntaxTests
{
    private static readonly string Root = TestRepositoryRoot.Find();

    private static readonly IReadOnlyDictionary<string, Storylet> Storylets = LoadStorylets();

    [Fact]
    public void EveryStoryletExpression_Parses()
    {
        var problems = new List<string>();
        foreach (var (id, storylet) in Storylets)
        {
            foreach (var (where, source) in Expressions(storylet))
            {
                try
                {
                    CelParser.Parse(source);
                }
                catch (Exception ex)
                {
                    problems.Add($"{id} [{where}]: {ex.Message}");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static IEnumerable<(string Where, string Source)> Expressions(Storylet storylet)
    {
        yield return ("preconditions", storylet.Preconditions);
        yield return ("interest", storylet.Interest);
        if (storylet.Intention is { } intention)
        {
            yield return ("intention.predicate", intention.Predicate);
            yield return ("intention.strength", intention.Strength);
        }

        for (var index = 0; index < storylet.Effects.Count; index++)
        {
            yield return ($"effects[{index}]", storylet.Effects[index]);
        }

        for (var checkIndex = 0; checkIndex < storylet.Checks.Count; checkIndex++)
        {
            var check = storylet.Checks[checkIndex];
            yield return ($"checks[{checkIndex}].propensity", check.Propensity);
            for (var outcomeIndex = 0; outcomeIndex < check.Outcomes.Count; outcomeIndex++)
            {
                var outcome = check.Outcomes[outcomeIndex];
                for (var effectIndex = 0; effectIndex < outcome.Effects.Count; effectIndex++)
                {
                    yield return (
                        $"checks[{checkIndex}].outcomes[{outcomeIndex}].effects[{effectIndex}]",
                        outcome.Effects[effectIndex]);
                }
            }
        }
    }

    private static IReadOnlyDictionary<string, Storylet> LoadStorylets()
    {
        var result = new Dictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var path in Directory.GetFiles(Path.Combine(Root, "content", "drama", "Storylet"), "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
            if (PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson) is Storylet storylet)
            {
                result[entry.EntryId] = storylet;
            }
        }

        return result;
    }
}
