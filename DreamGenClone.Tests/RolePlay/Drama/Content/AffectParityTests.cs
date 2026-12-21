using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-136c / D-136d (C6, 2026-12-01): AFFECT PARITY BY CONSTRUCTION. The erosion/appetite machinery was already written
/// against <c>agent(self)</c> — one rule set, bound to EVERY agent by <c>DriftApplier.BindingsFor</c> — and D-137 made the
/// prompt state per-agent. This file pins the two halves that could regress: no agent-owned drift rule may hardcode a
/// role (or it would stop drifting for the men), and every storylet's intention strength must read the INITIATOR'S role
/// (or selection would be fed from the wrong person). It also prints D-136d's CEL audit: how many non-wife beats still
/// read <c>agent(wife)</c> in their own check.
/// </summary>
public sealed class AffectParityTests
{
    private readonly ITestOutputHelper _output;

    public AffectParityTests(ITestOutputHelper output) => _output = output;

    private const string RolePattern = @"agent\((wife|husband|other|background)\)";

    [Fact]
    public void EveryAgentOwnedDriftRule_UsesSelf_SoItRunsForEveryAgent()
    {
        var rules = Directory.GetFiles(
            Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "DriftRule"), "*.md");
        Assert.NotEmpty(rules);

        foreach (var file in rules)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var rule = Assert.IsType<DriftRule>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            if (rule.Owner != DriftOwner.Agent)
            {
                continue;
            }

            foreach (var effect in rule.PerHour)
            {
                Assert.DoesNotMatch(RolePattern, effect);
                Assert.Contains("agent(self).", effect, StringComparison.Ordinal);
            }

            // The applies predicate is evaluated with `self` bound: it may read self and nothing role-named.
            Assert.DoesNotMatch(RolePattern, rule.Applies);
        }
    }

    [Fact]
    public void EveryStorylet_FeedsSelectionFromItsInitiatorsRole()
    {
        var storylets = LoadStorylets().ToList();
        Assert.NotEmpty(storylets);

        var noIntention = 0;
        var withIntention = 0;
        foreach (var (entryId, storylet) in storylets)
        {
            var role = storylet.Initiator.Role;

            if (storylet.Intention is null || string.IsNullOrEmpty(storylet.Intention.Strength))
            {
                // A world/engine beat may carry no intention at all (it is not an agent reaching for something); those
                // are counted, not silently passed.
                noIntention++;
                continue;
            }

            Assert.Contains($"agent({role}).", storylet.Intention.Strength, StringComparison.Ordinal);
            withIntention++;
        }

        // D-136c's remaining breadth, measured not hidden: a storylet with no intention strength cannot feed selection
        // from anyone. The count is the audit number; the assertion above is the invariant for the ones that do carry one.
        _output.WriteLine($"storylets with an intention: {withIntention}; without one: {noIntention}");
        Assert.True(withIntention > 0);
    }

    /// <summary>
    /// D-136d's audit, as a measurement: a non-wife beat whose OWN check reads <c>agent(wife)</c> is not automatically
    /// wrong (his check may legitimately be about her state), but a large count means the check still treats her as the
    /// only live channel. The count is recorded; it is not a threshold.
    /// </summary>
    [Fact]
    public void TheCelAudit_CountsNonWifeChecksThatReadHerState()
    {
        var total = 0;
        var readsHer = 0;
        var entries = new List<string>();
        foreach (var (entryId, storylet) in LoadStorylets())
        {
            foreach (var check in storylet.Checks)
            {
                total++;
                if (!string.Equals(check.SubjectRole, "wife", StringComparison.Ordinal)
                    && Regex.IsMatch(check.Propensity, @"agent\(wife\)\."))
                {
                    readsHer++;
                    entries.Add($"{entryId}:{check.Id}({check.SubjectRole})");
                }
            }
        }

        _output.WriteLine($"checks: {total}; non-wife checks reading agent(wife): {readsHer}");
        foreach (var entry in entries.Take(20))
        {
            _output.WriteLine("  " + entry);
        }

        Assert.True(total > 0);
    }

    private static IEnumerable<(string EntryId, Storylet Storylet)> LoadStorylets()
    {
        foreach (var file in Directory.GetFiles(
                     Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"), "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var storylet = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            yield return (entry.EntryId, storylet);
        }
    }
}
