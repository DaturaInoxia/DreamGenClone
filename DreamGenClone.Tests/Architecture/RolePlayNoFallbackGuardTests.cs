using System.Text.Json;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.Architecture;

/// <summary>
/// B-176 / D-527 Phase 0C: the no-fallback guard. Drama folders must match the D-527 per-phase architecture ratchet
/// exactly (zero new Drama fallbacks may enter, and each phase must retire its assigned hits down to 0/0 by Phase 7);
/// legacy RP folders must match the recorded debt list exactly; the legacy debt list cannot grow past its S0 baseline;
/// every exclusion path must exist with a reason.
/// </summary>
public sealed class RolePlayNoFallbackGuardTests
{
    // D-002 migration converters generate catalogs offline and are not runtime RP behavior.
    private const string OfflineDramaMigrationRoot = "DreamGenClone.Infrastructure/RolePlay/Drama/Migration/";

    private static readonly HashSet<string> ValidRatchetPhases = new(StringComparer.Ordinal)
    {
        "Phase2", "Phase3", "Phase4", "Phase5", "Phase6", "Phase7",
    };

    /// <summary>
    /// D-527 Phase 0C (2026-12-23 operator ruling): strict per-phase architecture ratchet for the remaining
    /// architecture-coupled Drama findings whose authoritative fixes belong to Phases 2-7. Zero Drama entries may
    /// ever enter legacy <c>rp-fallback-debt.json</c>; every phase deletes its entries as it lands until this array
    /// is empty at the end of Phase 7.
    /// </summary>
    private static readonly (string Phase, string File, string Rule, string Text, int Occurrence)[] ArchitecturePhaseRatchet = [];

    private sealed record Exclusion(string Path, string Reason);

    private sealed record DebtEntry(string File, string Rule, string Text, int Occurrence, string Category, string Ticket, string Note);

    private sealed record DebtList(int SchemaVersion, int BaselineCount, List<Exclusion> Exclusions, List<DebtEntry> Entries);

    [Theory]
    [InlineData("Domain/RolePlay/Drama/Director/EncounterFrame.cs", "[Args.FinishAllowed] = frame.FinishAllowed ? 1m : 0m,", false)]
    [InlineData("Domain/RolePlay/Drama/Director/EncounterFrame.cs", "[Args.ActBudget] = frame.Missing ? value : 0m,", true)]
    [InlineData("Domain/RolePlay/Drama/Director/Other.cs", "[Args.FinishAllowed] = frame.FinishAllowed ? 1m : 0m,", true)]
    [InlineData("Web/RolePlay/Drama/Journal/View.cs", ".OrderBy(candidate => candidate.EligibleAfter ? 1 : 0)", false)]
    [InlineData("Web/RolePlay/Drama/Journal/View.cs", ".OrderBy(candidate => candidate.HasScore ? candidate.Score : 0)", true)]
    [InlineData("Domain/RolePlay/Drama/Director/Room.cs", "counts[zoneId] = counts.TryGetValue(zoneId, out var count) ? count + 1 : 1;", false)]
    [InlineData("Domain/RolePlay/Drama/Director/Room.cs", "counts[zoneId] = counts.TryGetValue(otherId, out var count) ? count + 1 : 1;", true)]
    [InlineData("Domain/RolePlay/Drama/Director/Room.cs", "counts[zoneId] = counts.TryGetValue(zoneId, out var count) ? count + 2 : 1;", true)]
    [InlineData("Domain/RolePlay/Legacy.cs", ".OrderBy(candidate => candidate.EligibleAfter ? 1 : 0)", true)]
    public void Scanner_ClassifiesOnlyProvenDramaNonFallbacks(string path, string source, bool expected)
        => Assert.Equal(expected, FallbackScanner.Scan(path, source).Any(hit => hit.Rule == "F6"));

    [Fact]
    public void ArchitecturePhaseRatchet_HasValidPhasesAndNoDuplicates()
    {
        var seen = new HashSet<(string File, string Rule, string Text, int Occurrence)>();
        var duplicates = new List<string>();
        var invalidPhases = new List<string>();
        var nonDramaFiles = new List<string>();
        var invalidOccurrences = new List<string>();

        foreach (var entry in ArchitecturePhaseRatchet)
        {
            if (!ValidRatchetPhases.Contains(entry.Phase))
            {
                invalidPhases.Add($"{entry.Phase}:{entry.File}:{entry.Rule}");
            }

            if (!IsRuntimeDramaFile(entry.File))
            {
                nonDramaFiles.Add(entry.File);
            }

            if (entry.Occurrence < 1)
            {
                invalidOccurrences.Add($"{entry.File}:{entry.Rule}#{entry.Occurrence}");
            }

            var key = (entry.File, entry.Rule, entry.Text, entry.Occurrence);
            if (!seen.Add(key))
            {
                duplicates.Add($"{entry.File}:{entry.Rule}#{entry.Occurrence} {entry.Text}");
            }
        }

        Assert.True(invalidPhases.Count == 0, $"Invalid ratchet phase tag(s): {string.Join("; ", invalidPhases)}");
        Assert.True(nonDramaFiles.Count == 0, $"Non-runtime-Drama path(s) in ratchet: {string.Join("; ", nonDramaFiles)}");
        Assert.True(invalidOccurrences.Count == 0, $"Invalid occurrence(s) in ratchet: {string.Join("; ", invalidOccurrences)}");
        Assert.True(duplicates.Count == 0, $"Duplicate ratchet entry(ies): {string.Join("; ", duplicates)}");
    }

    [Fact]
    public void DramaFolders_HaveNoFallbacks()
    {
        var root = TestRepositoryRoot.Find();
        var dramaFiles = FallbackScope.EnumerateCsFiles(root).Where(IsRuntimeDramaFile).ToList();

        var hits = dramaFiles
            .SelectMany(f => FallbackScanner.Scan(f, File.ReadAllText(Path.Combine(root, f.Replace('/', Path.DirectorySeparatorChar)))))
            .ToList();

        var actual = ToDebtTuples(hits).ToHashSet();
        var expected = ArchitecturePhaseRatchet
            .Select(e => (e.File, e.Rule, e.Text, e.Occurrence))
            .ToHashSet();

        var missing = expected.Except(actual).ToList(); // ratcheted entry fixed: remove it from ArchitecturePhaseRatchet
        var extra = actual.Except(expected).ToList();   // new or unratcheted fallback in Drama folders

        Assert.True(missing.Count == 0 && extra.Count == 0,
            $"Drama fallback scan does not match the D-527 per-phase architecture ratchet. " +
            $"{missing.Count} ratcheted entry(ies) no longer hit (remove fixed entries from ArchitecturePhaseRatchet): " +
            $"{string.Join("; ", missing.Select(m => $"{m.File}:{m.Rule}#{m.Occurrence} {m.Text}"))} | " +
            $"{extra.Count} new/unratcheted Drama fallback(s) (fix them; zero new Drama fallbacks may enter): " +
            $"{string.Join("; ", extra.Select(x => $"{x.File}:{x.Rule}#{x.Occurrence} {x.Text}"))}");
    }

    [Fact]
    public void RuntimeDramaScan_ExcludesOfflineMigrationConverters()
    {
        var root = TestRepositoryRoot.Find();
        var files = FallbackScope.EnumerateCsFiles(root);

        Assert.Contains(files, file => file.StartsWith(OfflineDramaMigrationRoot, StringComparison.Ordinal));
        Assert.DoesNotContain(files.Where(IsRuntimeDramaFile), file => file.StartsWith(OfflineDramaMigrationRoot, StringComparison.Ordinal));
    }

    [Fact]
    public void LegacyFolders_MatchTheDebtList()
    {
        var root = TestRepositoryRoot.Find();
        var debt = LoadDebtList(root);

        var exclusions = debt.Exclusions.Select(e => e.Path).ToHashSet(StringComparer.Ordinal);
        var legacyFiles = FallbackScope.EnumerateCsFiles(root)
            .Where(f => !FallbackScope.IsDrama(f) && !exclusions.Contains(f))
            .ToList();

        var hits = legacyFiles
            .SelectMany(f => FallbackScanner.Scan(f, File.ReadAllText(Path.Combine(root, f.Replace('/', Path.DirectorySeparatorChar)))))
            .ToList();

        var actual = ToDebtTuples(hits).ToHashSet();
        var expected = debt.Entries.Select(e => (e.File, e.Rule, e.Text, e.Occurrence)).ToHashSet();

        var missing = expected.Except(actual).ToList(); // in the list but no longer in the code: remove the entry
        var extra = actual.Except(expected).ToList();   // in the code but not the list: a new fallback

        Assert.True(missing.Count == 0 && extra.Count == 0,
            $"Legacy fallback scan does not match the debt list. " +
            $"{missing.Count} entry(ies) no longer hit (debt fixed: remove them and lower baselineCount): " +
            $"{string.Join("; ", missing.Select(m => $"{m.File}:{m.Rule} {m.Text}"))} | " +
            $"{extra.Count} new fallback(s) (fix them; legacy files take bug fixes only, O-6): " +
            $"{string.Join("; ", extra.Select(x => $"{x.File}:{x.Rule} {x.Text}"))}");
    }

    [Fact]
    public void DebtList_DoesNotGrow()
    {
        var root = TestRepositoryRoot.Find();
        var debt = LoadDebtList(root);

        Assert.True(debt.Entries.Count == debt.BaselineCount,
            $"The debt list has {debt.Entries.Count} entries but baselineCount is {debt.BaselineCount}. " +
            "Fixing a fallback removes its entry and lowers baselineCount; new fallbacks are not added to the list.");
    }

    [Fact]
    public void Exclusions_ExistAndHaveReasons()
    {
        var root = TestRepositoryRoot.Find();
        var debt = LoadDebtList(root);

        var missing = new List<string>();
        var reasonless = new List<string>();

        foreach (var e in debt.Exclusions)
        {
            if (string.IsNullOrWhiteSpace(e.Reason))
            {
                reasonless.Add(e.Path);
            }

            var full = Path.Combine(root, e.Path.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(full))
            {
                missing.Add(e.Path);
            }
        }

        Assert.True(missing.Count == 0, $"Excluded paths that do not exist: {string.Join("; ", missing)}");
        Assert.True(reasonless.Count == 0, $"Exclusions missing a reason: {string.Join("; ", reasonless)}");
    }

    private static DebtList LoadDebtList(string root)
    {
        var path = Path.Combine(root, "DreamGenClone.Tests", "Architecture", "rp-fallback-debt.json");
        Assert.True(File.Exists(path), $"Debt list not found: {path}");

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<DebtList>(File.ReadAllText(path), options)
            ?? throw new InvalidOperationException("Failed to deserialize rp-fallback-debt.json.");
    }

    private static bool IsRuntimeDramaFile(string path)
        => FallbackScope.IsDrama(path)
            && !path.StartsWith(OfflineDramaMigrationRoot, StringComparison.Ordinal);

    private static IReadOnlyList<(string File, string Rule, string Text, int Occurrence)> ToDebtTuples(IEnumerable<FallbackHit> hits)
        => hits
            .GroupBy(h => $"{h.File}\u0000{h.Rule}\u0000{h.Text}")
            .OrderBy(g => g.First().File, StringComparer.Ordinal)
            .ThenBy(g => g.First().Rule, StringComparer.Ordinal)
            .ThenBy(g => g.First().Text, StringComparer.Ordinal)
            .SelectMany(g => g.OrderBy(h => h.Line).Select((h, i) => (h.File, h.Rule, h.Text, i + 1)))
            .ToList();
}
