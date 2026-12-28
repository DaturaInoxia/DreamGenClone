using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Headless;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

/// <summary>One row of a what-if frequency table: a label and how often it happened, with its share of the batch.</summary>
public sealed record DramaPreviewFrequency(string Key, string Label, int Count, decimal Share);

/// <summary>
/// One side of the what-if comparison (the saved version or the edited entry): the situation frequencies over the
/// batch's steps and the basin frequencies over its runs, plus how the runs ended.
/// </summary>
public sealed record HeadlessWhatIfSide(
    string Side,
    string Label,
    int Runs,
    int CompletedRuns,
    int StalledRuns,
    IReadOnlyList<DramaPreviewFrequency> Situations,
    IReadOnlyList<DramaPreviewFrequency> Basins);

/// <summary>
/// The headless what-if report (EDITORS-S2 section 3 row 4, A-44): the saved storylet against the edited one, run over
/// the same seeds, side by side.
/// </summary>
public sealed record HeadlessWhatIfResult(
    int Runs,
    int MaxSteps,
    HeadlessWhatIfSide Baseline,
    HeadlessWhatIfSide Edited);

/// <summary>
/// B-170 T-S2-48 / EDITORS-S2 section 3 row 4: "run the scenario headless for K seeds with the edited entry vs the saved
/// version; show situation frequencies and basin frequencies side by side". Both sides run
/// <see cref="HeadlessSimulator.RunBatch"/> over the same session seed, so the only difference between them is the
/// edited entry: the same seed and the same inputs always produce the same table.
/// <para>
/// An empty table is a normal result (a run that stalled before any step). An invalid payload, an unknown storylet, or
/// an invalid K or step limit is a named diagnostic; nothing is substituted for the edited entry.
/// </para>
/// </summary>
public sealed class HeadlessWhatIfPreview
{
    /// <summary>The largest batch K the preview will run, so a typo cannot freeze the editor.</summary>
    public const int MaxRuns = 50;

    /// <summary>The largest step limit the preview will run.</summary>
    public const int MaxSteps = 200;

    public HeadlessWhatIfResult Run(
        DramaPreviewSnapshot snapshot,
        DramaPreviewEntry editedEntry,
        int runs,
        int maxSteps)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(editedEntry);

        if (!string.Equals(editedEntry.Kind, CatalogKinds.Storylet, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{editedEntry.Kind}', EntryId='{editedEntry.EntryId}': the headless what-if compares Storylets.");
        }

        if (runs < 1 || runs > MaxRuns)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"Field='runs': {runs} is outside 1..{MaxRuns}.");
        }

        if (maxSteps < 1 || maxSteps > MaxSteps)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"Field='maxSteps': {maxSteps} is outside 1..{MaxSteps}.");
        }

        var payload = PayloadSchemaValidator.Validate(CatalogKinds.Storylet, editedEntry.EntryId, editedEntry.PayloadJson);
        if (payload is not Storylet storylet)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.Storylet}', EntryId='{editedEntry.EntryId}': the payload is not a Storylet.");
        }

        var edited = new StoryletEntry(editedEntry.EntryId, editedEntry.Version, storylet);
        var baselineStorylets = snapshot.Storylets;
        var editedStorylets = Replace(baselineStorylets, edited);

        // The saved side is the snapshot's own storylet, so the comparison changes exactly one entry: the edited one.
        var baselineBatch = HeadlessSimulator.RunBatch(Config(snapshot, baselineStorylets, maxSteps), runs);
        var editedBatch = HeadlessSimulator.RunBatch(Config(snapshot, editedStorylets, maxSteps), runs);

        return new HeadlessWhatIfResult(
            runs,
            maxSteps,
            Summarise(snapshot, "baseline", "Saved version", baselineBatch, runs, edited: null),
            Summarise(snapshot, "edited", editedEntry.Title, editedBatch, runs, editedEntry));
    }

    private static HeadlessRunConfig Config(
        DramaPreviewSnapshot snapshot,
        IReadOnlyList<StoryletEntry> storylets,
        int maxSteps)
        => new(
            snapshot.State.SessionId,
            snapshot.ScenarioId,
            snapshot.SessionSeed,
            maxSteps,
            snapshot.State,
            storylets,
            snapshot.Recognizers,
            snapshot.FactTypes,
            snapshot.BoundaryRules,
            snapshot.Tendencies,
            snapshot.Rungs,
            snapshot.DriftRules,
            snapshot.Timeframe,
            snapshot.Tempos,
            snapshot.OpeningTempoId,
            snapshot.Settings,
            snapshot.LocationPrivacy,
            snapshot.Locations,
            snapshot.Setup,
            snapshot.TendencyInfluenceCap,
            snapshot.AdvanceResponsePolicy,
            snapshot.EncounterPolicies,
            Activities: snapshot.Setup.Activities,
            ActSituations: snapshot.ActSituations,
            ActBudgetPolicies: snapshot.ActBudgetPolicies,
            DirectorPolicy: snapshot.DirectorPolicy,
            PlacementPolicy: snapshot.PlacementPolicy,
            FinishPolicy: snapshot.FinishPolicy,
            PostEncounterPolicy: snapshot.PostEncounterPolicy,
            PrivateTarget: snapshot.PrivateTarget,
            AwarenessPolicy: snapshot.AwarenessPolicy);

    /// <summary>The snapshot's storylets with the edited entry in place of the saved one (an edited application only).</summary>
    private static IReadOnlyList<StoryletEntry> Replace(IReadOnlyList<StoryletEntry> storylets, StoryletEntry edited)
    {
        var result = new List<StoryletEntry>(storylets.Count + 1);
        var replaced = false;
        foreach (var storylet in storylets)
        {
            if (string.Equals(storylet.Id, edited.Id, StringComparison.Ordinal))
            {
                result.Add(edited);
                replaced = true;
                continue;
            }

            result.Add(storylet);
        }

        if (!replaced)
        {
            // A new entry the operator started from a template: the comparison adds it, never renames a saved one.
            result.Add(edited);
        }

        return result;
    }

    private static HeadlessWhatIfSide Summarise(
        DramaPreviewSnapshot snapshot,
        string side,
        string label,
        HeadlessBatchReport batch,
        int runs,
        DramaPreviewEntry? edited)
    {
        var steps = 0;
        var situations = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var basins = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var completed = 0;
        var stalled = 0;

        foreach (var report in batch.Reports)
        {
            if (report.Completed)
            {
                completed++;
            }

            if (report.Termination == HeadlessTermination.Stall)
            {
                stalled++;
            }

            foreach (var step in report.Steps)
            {
                steps++;
                Increment(situations, step.StoryletId);
            }

            foreach (var basin in report.BasinsReached)
            {
                Increment(basins, basin);
            }
        }

        var situationRows = new List<DramaPreviewFrequency>(situations.Count);
        foreach (var pair in situations)
        {
            situationRows.Add(new DramaPreviewFrequency(
                pair.Key,
                StoryletLabel(snapshot, pair.Key, edited),
                pair.Value,
                Share(pair.Value, steps)));
        }

        var basinRows = new List<DramaPreviewFrequency>(basins.Count);
        foreach (var pair in basins)
        {
            basinRows.Add(new DramaPreviewFrequency(
                pair.Key,
                snapshot.BasinLabel(pair.Key),
                pair.Value,
                Share(pair.Value, runs)));
        }

        situationRows.Sort(CompareFrequency);
        basinRows.Sort(CompareFrequency);

        return new HeadlessWhatIfSide(side, label, runs, completed, stalled, situationRows, basinRows);
    }

    /// <summary>The label of a simulated storylet: the edited entry's own title when it is the one being compared.</summary>
    private static string StoryletLabel(DramaPreviewSnapshot snapshot, string storyletId, DramaPreviewEntry? edited)
    {
        if (edited is not null && string.Equals(edited.EntryId, storyletId, StringComparison.Ordinal))
        {
            return edited.Title;
        }

        return snapshot.Title(storyletId);
    }

    private static int CompareFrequency(DramaPreviewFrequency left, DramaPreviewFrequency right)
    {
        var count = right.Count.CompareTo(left.Count);
        return count != 0 ? count : string.CompareOrdinal(left.Key, right.Key);
    }

    private static decimal Share(int count, int total)
    {
        if (total <= 0)
        {
            return 0m;
        }

        return (decimal)count / total;
    }

    private static void Increment(SortedDictionary<string, int> counts, string key)
    {
        counts.TryGetValue(key, out var count);
        counts[key] = count + 1;
    }
}
