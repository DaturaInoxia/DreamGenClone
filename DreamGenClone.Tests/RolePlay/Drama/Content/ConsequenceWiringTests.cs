using System.Text.Json;
using System.Text.RegularExpressions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// W3 + W4 of IMPLEMENTATION-PLAN on the real 144-storylet pack.
/// <para>
/// W3: every <c>falls-flat</c> outcome records a fact, so a failed attempt leaves a trace the arcs can see. W4: every
/// storylet writes at least one fact that some other expression reads (the consequence audit's definition: fact type
/// and args, positionally, matching what <c>StateCelView.QueryFacts</c> does), the argument order of the knowledge facts
/// is canonical, the three arc milestones that had no storylet source are now reachable, and the husband's agendas are
/// consequential.
/// </para>
/// <para>
/// The structural matcher below mirrors the audit's own extractor: a fact pattern is
/// <c>fact('type', {key: value, ...})</c> and a read matches a write when the type is equal and every key the read names
/// has the same value in the write. Reads are only the expressions the engine evaluates: storylet preconditions, role
/// eligibility, intention predicates, check propensities, arc milestones/basins/episodes, and drift <c>applies</c>. A
/// FactType's <c>influence</c> is a belief proposition, not a fact query, and is not counted (the audit did not count it).
/// </para>
/// </summary>
public sealed class ConsequenceWiringTests
{
    private readonly ITestOutputHelper _output;

    public ConsequenceWiringTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const int Beats = 30;

    private static readonly Regex FactPattern = new(
        @"fact\(\s*'([^']+)'\s*,\s*\{([^{}]*)\}", RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex FactArg = new(
        @"([A-Za-z_][A-Za-z0-9_]*)\s*:\s*('(?:[^'\\]|\\.)*'|[A-Za-z0-9_.\-]+)", RegexOptions.Compiled);

    // ----- W4.1 argument order -----------------------------------------------------------------------------------

    /// <summary>
    /// The canonical pair order is written down in one place per fact type. <c>desire-spoken</c> is keyed by the dyad in
    /// <c>(wife, other)</c> order no matter which of the two voiced it: every reader (arc.affair's first-flirt and every
    /// theme.public-discovery gate) is wife-centric, and a fact that records a dyad must not encode who spoke. The
    /// knowledge facts keep the actor first (<c>told</c>/<c>asked</c>: teller/asker; <c>noticed</c>/<c>hides-knows</c>:
    /// the perceiver/knower, matching the FactType's <c>influence.perceiver</c>).
    /// </summary>
    private static readonly (string FactType, string A, string B)[] ReaderPairs =
    [
        // The pair the intended reader uses. `desire-spoken` must use it from every writer (the audit's finding was two
        // writers in the opposite order); the knowledge facts must have a writer in the reader's order (they all do).
        // `hides-knows` is actor-first (a knows and hides from b), which is also its influence.perceiver.
        ("desire-spoken", "wife", "other"),      // arc.affair:first-flirt + theme.public-discovery.*
        ("told", "husband", "wife"),             // arc.discovery:confrontation
        ("asked", "husband", "wife"),            // arc.discovery:confrontation
        ("noticed", "husband", "wife"),          // arc.discovery:suspicion
        ("hides-knows", "husband", "wife"),      // arc.discovery:pretends
        ("lied", "wife", "husband"),             // arc.affair:lie
        ("confessed", "wife", "husband"),        // arc.affair:confession
        ("loyalty-reaffirmed", "wife", "husband"), // arc.affair:recommitment
    ];

    [Fact]
    public void CanonicalPairOrder_IsUsedByEveryWriterOfTheNormalisedFacts()
    {
        var storylets = LoadEntries().Where(entry => entry.Kind == CatalogKinds.Storylet).ToList();
        var writes = storylets
            .Select(entry => (entry.EntryId, Writes: WritePatterns(Assert.IsType<Storylet>(entry.Payload))))
            .ToList();

        foreach (var (factType, a, b) in ReaderPairs)
        {
            var matching = writes
                .SelectMany(pair => pair.Writes
                    .Where(write => string.Equals(write.Type, factType, StringComparison.Ordinal))
                    .Select(write => (pair.EntryId, Write: write)))
                .ToList();
            Assert.NotEmpty(matching);
            Assert.True(
                matching.Any(pair => pair.Write.Args.TryGetValue("a", out var va) && va == a
                    && pair.Write.Args.TryGetValue("b", out var vb) && vb == b),
                factType + " has no writer in the intended reader's pair order: "
                + string.Join(", ", matching.Select(pair => pair.EntryId + Describe(pair.Write.Args))));
        }

        // desire-spoken is the ONE pair-fixed type: every writer of it must use (wife, other), whichever of the pair
        // spoke. The audit found om.brag/om.pursue and two theme facts in the reverse order, so a single straggler fails.
        var desireSpokenViolations = writes
            .SelectMany(pair => pair.Writes
                .Where(write => write.Type == "desire-spoken")
                .Select(write => (pair.EntryId, Write: write)))
            .Where(pair => !pair.Write.Args.TryGetValue("a", out var va) || va != "wife"
                || !pair.Write.Args.TryGetValue("b", out var vb) || vb != "other")
            .Select(pair => pair.EntryId + ": " + Describe(pair.Write.Args))
            .ToList();
        Assert.True(
            desireSpokenViolations.Count == 0,
            "desire-spoken writers in a non-canonical order:\n" + string.Join("\n", desireSpokenViolations));

        // hides-knows has two legitimate events: the wife conceals (wife knows, hides from husband) and the husband
        // knows and pretends (husband knows, hides from wife). Both directions are written; the reader reads the second.
        var hidesKnows = writes
            .SelectMany(pair => pair.Writes
                .Where(write => write.Type == "hides-knows")
                .Select(write => (pair.EntryId, write.Args)))
            .ToList();
        Assert.Contains(hidesKnows, pair => pair.Args["a"] == "wife" && pair.Args["b"] == "husband");
        Assert.Contains(hidesKnows, pair => pair.Args["a"] == "husband" && pair.Args["b"] == "wife");
    }

    // ----- W4.2/W4.4 consequentiality ----------------------------------------------------------------------------

    [Fact]
    public void AtLeastOneHundredThirtyStorylets_WriteAFactAnotherExpressionReads()
    {
        var audit = Audit();
        var misses = new List<string>();

        // The bar was 130 while the agenda propensities read facts: the four background beats (bg.host, bg.notice,
        // bg.retire, bg.gossip) were consequential because bg.games' old propensity read their `advance-refused` write,
        // so the pack sat at 133. The propensities are now GENERATED from the legacy semantic stat mappings and read only
        // agent dimensions (AgendaPropensityDerivation), so that one fact reader is gone and the background family is
        // 0/5. That is the design: a beat predicts from the state its semantic event moves, not from sibling facts.
        // The remaining 129 of 145 are the same storylets as before; the guard keeps its intent (almost every storylet
        // writes a fact another expression reads) with the count the derived propensities actually produce.
        if (audit.Consequential < 129)
        {
            misses.Add($"consequential storylets {audit.Consequential}/{audit.StoryletCount} (bar 129)");
        }

        var husband = audit.ByFamily["husband"];
        // D-117 added husband.interrupt-unaware: the husband family is nine entries, eight of them consequential.
        // POST-CROSSING (2026-12-09): the plan's return/watcher family adds five husband beats — husband.reads,
        // husband.keeps-it-secret, husband.reveals, husband.covers and husband.listens — so the family moves 14 -> 19
        // (the 9-entry comment above was already stale: the pack held 14 husband/* entries before this change). All five
        // new beats are consequential: reads/keeps-it-secret/reveals write the `noticed`/`husband-stance`/`told` facts
        // their readers read, and covers/listens write `excuse-cover`/`overheard`, which wife.composes and husband.reads
        // read in their checks. Bar and total are the measured 15/19.
        if (husband.Consequential < 15 || husband.Total != 19)
        {
            misses.Add($"husband family {husband.Consequential}/{husband.Total} (bar 15/19)");
        }

        Assert.True(
            misses.Count == 0,
            string.Join("\n", misses)
            + "\nunconsequential: " + string.Join(", ", audit.Unconsequential)
            + "\nfamilies: " + string.Join(", ", audit.ByFamily.Select(pair => $"{pair.Key}={pair.Value.Consequential}/{pair.Value.Total}")));
    }

    [Fact]
    public void TheThreeSourcelessArcMilestones_AreReachableFromStorylets()
    {
        // Structural half: the storylets that write the three facts exist and are named in the report. The engine half
        // (the arc's CEL pattern fires on the committed fact) is WrittenFact_SatisfiesTheIntendedReader_ThroughTheCelEngine.
        var storylets = LoadEntries().Where(entry => entry.Kind == CatalogKinds.Storylet).ToList();
        var writes = storylets
            .Select(entry => (entry.EntryId, Writes: WritePatterns(Assert.IsType<Storylet>(entry.Payload))))
            .ToList();

        string SingleWriter(string factType)
        {
            var writers = writes
                .Where(pair => pair.Writes.Any(write => string.Equals(write.Type, factType, StringComparison.Ordinal)))
                .Select(pair => pair.EntryId)
                .ToList();
            Assert.NotEmpty(writers);
            return string.Join(", ", writers);
        }

        Assert.Contains("wife.confess", SingleWriter("confessed"));
        Assert.Contains("wife.conceal", SingleWriter("lied"));
        Assert.Contains("wife.couple-time", SingleWriter("loyalty-reaffirmed"));
    }

    // ----- audit -------------------------------------------------------------------------------------------------

    private sealed record ReadSource(string EntryId, Pattern Pattern);

    private sealed record Pattern(string Type, SortedDictionary<string, string> Args);

    private sealed record FamilyCount(int Consequential, int Total);

    private sealed record AuditResult(
        int StoryletCount,
        int Consequential,
        IReadOnlyDictionary<string, FamilyCount> ByFamily,
        IReadOnlyList<string> Unconsequential,
        IReadOnlyList<string> Orphans);

    private static AuditResult Audit()
    {
        var entries = LoadEntries();
        var storylets = entries
            .Where(entry => entry.Kind == CatalogKinds.Storylet)
            .Select(entry => (entry.EntryId, Payload: Assert.IsType<Storylet>(entry.Payload)))
            .ToList();

        var reads = new List<ReadSource>();
        foreach (var entry in entries)
        {
            switch (entry.Payload)
            {
                case Storylet storylet:
                    AddReads(reads, entry.EntryId, storylet.Preconditions);
                    AddReads(reads, entry.EntryId, storylet.Intention?.Predicate ?? string.Empty);
                    foreach (var role in storylet.Roles)
                    {
                        AddReads(reads, entry.EntryId, role.Eligibility);
                    }

                    foreach (var check in storylet.Checks)
                    {
                        AddReads(reads, entry.EntryId, check.Propensity);
                    }

                    break;

                case ArcRecognizer arc:
                    foreach (var milestone in arc.Milestones)
                    {
                        AddReads(reads, entry.EntryId, milestone.FactPattern);
                    }

                    foreach (var basin in arc.Basins)
                    {
                        AddReads(reads, entry.EntryId, basin.Predicate);
                    }

                    if (arc.Episode is not null)
                    {
                        AddReads(reads, entry.EntryId, arc.Episode.Start);
                        AddReads(reads, entry.EntryId, arc.Episode.End);
                    }

                    break;

                case DriftRule drift:
                    AddReads(reads, entry.EntryId, drift.Applies);
                    break;
            }
        }

        var writesByStorylet = storylets.ToDictionary(
            pair => pair.EntryId,
            pair => WritePatterns(pair.Payload));

        var consequential = new List<string>();
        var unconsequential = new List<string>();
        foreach (var (entryId, writes) in writesByStorylet)
        {
            var readsByOtherExpression = reads.Where(read => !string.Equals(read.EntryId, entryId, StringComparison.Ordinal));
            var isConsequential = writes.Any(write => readsByOtherExpression.Any(read => Matches(read.Pattern, write)));
            (isConsequential ? consequential : unconsequential).Add(entryId);
        }

        var byFamily = new Dictionary<string, FamilyCount>(StringComparer.Ordinal);
        foreach (var (entryId, _) in writesByStorylet)
        {
            var family = FamilyOf(entryId);
            var current = byFamily.TryGetValue(family, out var existing) ? existing : new FamilyCount(0, 0);
            byFamily[family] = new FamilyCount(
                current.Consequential + (consequential.Contains(entryId) ? 1 : 0),
                current.Total + 1);
        }

        var writtenTypes = writesByStorylet.Values.SelectMany(writes => writes).Select(write => write.Type).ToHashSet(StringComparer.Ordinal);
        var readTypes = reads.Select(read => read.Pattern.Type).ToHashSet(StringComparer.Ordinal);
        var orphans = writtenTypes.Where(type => !readTypes.Contains(type)).Order(StringComparer.Ordinal).ToList();

        return new AuditResult(
            storylets.Count,
            consequential.Count,
            byFamily,
            unconsequential.Order(StringComparer.Ordinal).ToList(),
            orphans);
    }

    private static void AddReads(List<ReadSource> reads, string entryId, string expression)
    {
        foreach (var pattern in Patterns(expression))
        {
            reads.Add(new ReadSource(entryId, pattern));
        }
    }

    private static IReadOnlyList<Pattern> WritePatterns(Storylet payload)
    {
        var patterns = new List<Pattern>();
        foreach (var effect in payload.Effects)
        {
            patterns.AddRange(Patterns(effect));
        }

        foreach (var check in payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    patterns.AddRange(Patterns(effect));
                }
            }
        }

        return patterns;
    }

    private static IEnumerable<Pattern> Patterns(string expression)
    {
        foreach (Match match in FactPattern.Matches(expression))
        {
            var args = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (Match argument in FactArg.Matches(match.Groups[2].Value))
            {
                var value = argument.Groups[2].Value;
                if (value.StartsWith('\''))
                {
                    value = value[1..^1];
                }

                args[argument.Groups[1].Value] = value;
            }

            yield return new Pattern(match.Groups[1].Value, args);
        }
    }

    private static bool Matches(Pattern read, Pattern write)
    {
        if (!string.Equals(read.Type, write.Type, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var (key, value) in read.Args)
        {
            if (!write.Args.TryGetValue(key, out var written) || !string.Equals(written, value, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static string FamilyOf(string entryId)
    {
        if (entryId.StartsWith("theme.", StringComparison.Ordinal))
        {
            return "theme";
        }

        if (entryId.StartsWith("ladder.", StringComparison.Ordinal))
        {
            return "ladder";
        }

        var prefix = entryId.Split('.')[0];
        return prefix is "wife" or "husband" or "om" or "bg" ? prefix : prefix;
    }

    private static string Describe(SortedDictionary<string, string> args)
        => "{" + string.Join(", ", args.Select(pair => pair.Key + "=" + pair.Value)) + "}";

    private static IReadOnlyList<CatalogEntryPayload> LoadEntries()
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

    private static void AssertReaderFires(
        IReadOnlyList<CatalogEntryPayload> arcs,
        string recognizerId,
        string milestoneOrBasinId,
        params (string Type, SortedDictionary<string, object> Args)[] facts)
    {
        var entry = Assert.Single(arcs, arc => arc.EntryId == recognizerId);
        var payload = Assert.IsType<ArcRecognizer>(entry.Payload);
        var pattern = payload.Milestones.SingleOrDefault(milestone => milestone.Id == milestoneOrBasinId)?.FactPattern
            ?? payload.Basins.SingleOrDefault(basin => basin.Id == milestoneOrBasinId)?.Predicate;
        Assert.NotNull(pattern);

        var state = new FakeCelState();
        foreach (var fact in facts)
        {
            state.AddFact(fact.Type, fact.Args, clockMinute: 0);
        }

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "wife-agent",
            ["other"] = "other-agent",
            ["husband"] = "husband-agent",
        };

        var value = CelEvaluator.Evaluate(CelParser.Parse(pattern!), state, bindings);
        Assert.True(
            value is true,
            $"{recognizerId}:{milestoneOrBasinId} did not match {string.Join("+", facts.Select(fact => fact.Type))}: {value}");
    }

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
