using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-071 (2026-11-26, Pass 4 beat 4): THE DECIDED CHECK MUST BE ABLE TO SUCCEED. `om.leading-question` bound its Disclosure check
/// to Dean while its own lands branch wrote `desire-spoken{a: wife}` - authored by Becky - so the reconciler reported
/// `proseContradiction: the Disclosure check was bound to Dean, but the confirming fact was authored from Becky` on every
/// attempt, and the act could never land.
/// <para>
/// Fourteen acts in the pack carried a variant of this. The invariant is simple: a check's subject role is whoever the page must
/// show doing the thing, and the fact the check's lands branch confirms must be authored by that same agent. This pins it for the
/// whole pack, because the reconciler enforces it at run time and a content edit can reintroduce it in one line.
/// </para>
/// </summary>
public sealed class DisclosureSubjectRoleTests
{
    /// <summary>The fact types that CONFIRM a Disclosure check, i.e. the ones the reconciler binds the subject to.</summary>
    private static readonly HashSet<string> Confirming = new(StringComparer.Ordinal)
    {
        "desire-spoken",
        "theme-step",
    };

    [Fact]
    public void EveryDisclosureCheck_IsConfirmedByItsOwnSubject()
    {
        var problems = new List<string>();

        foreach (var (entryId, storylet) in LoadAgendaStorylets())
        {
            foreach (var check in storylet.Checks)
            {
                if (!string.Equals(check.Class.ToString(), "Disclosure", StringComparison.Ordinal)
                    || string.IsNullOrWhiteSpace(check.SubjectRole))
                {
                    continue;
                }

                foreach (var outcome in check.Outcomes)
                {
                    foreach (var effect in outcome.Effects)
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(
                            effect,
                            @"fact\('([a-z\-]+)',\s*\{\s*a:\s*(\w+)");
                        if (!match.Success || !Confirming.Contains(match.Groups[1].Value))
                        {
                            continue;
                        }

                        var author = match.Groups[2].Value;
                        if (!string.Equals(author, check.SubjectRole, StringComparison.Ordinal))
                        {
                            problems.Add(
                                $"{entryId}: check '{check.Id}' is bound to '{check.SubjectRole}' but its {outcome.Id} branch "
                                + $"writes {match.Groups[1].Value}{{a: {author}}}");
                        }
                    }
                }
            }
        }

        Assert.Empty(problems);
    }

    private static IReadOnlyList<(string EntryId, Storylet Storylet)> LoadAgendaStorylets()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entries = new List<(string, Storylet)>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.Storylet, StringComparison.Ordinal))
            {
                continue;
            }

            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (payload is Storylet storylet)
            {
                entries.Add((entry.EntryId, storylet));
            }
        }

        return entries;
    }
}
