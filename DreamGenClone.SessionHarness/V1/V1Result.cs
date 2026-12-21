namespace DreamGenClone.SessionHarness.V1;

internal sealed record V1SampleResult(
    int SampleIndex,
    string Raw,
    bool Parsed,
    IReadOnlyList<string> DeterministicViolations,
    bool OutcomeHonored,
    bool Repaired,
    bool FinalOutcomeHonored);

internal sealed record V1PositionResult(string PositionAgentId, IReadOnlyList<V1SampleResult> Samples);

internal sealed record V1CaseResult(string CaseId, IReadOnlyList<V1PositionResult> Positions);

internal sealed record V1Result(IReadOnlyList<V1CaseResult> Cases);

internal sealed record V1CaseAggregate(string CaseId, int Samples, int ParseSuccess, int Honored, int Leaks);

/// <summary>
/// B-178 (S1): the binary G1 verdict over per-case aggregates. Every case must parse >= 9/10, honor its decided
/// outcome >= 9/10 (after at most one repair), and leak zero times.
/// </summary>
internal static class V1Verdict
{
    internal const double PassFraction = 0.9;

    internal static (bool Passed, IReadOnlyList<string> Failures) Compute(
        IReadOnlyList<V1CaseAggregate> aggregates,
        int samplesPerCase)
    {
        var failures = new List<string>();

        foreach (var aggregate in aggregates)
        {
            // The aggregate already carries the total sample count across all positions in the case,
            // so the 9/10 threshold must be computed against that total — not the per-position
            // --samples value, which would make multi-position cases far too lenient.
            var parseThreshold = (int)Math.Ceiling(PassFraction * aggregate.Samples);
            var honorThreshold = (int)Math.Ceiling(PassFraction * aggregate.Samples);

            if (aggregate.ParseSuccess < parseThreshold)
            {
                failures.Add($"case '{aggregate.CaseId}': parse success {aggregate.ParseSuccess}/{aggregate.Samples} < {parseThreshold}.");
            }

            if (aggregate.Honored < honorThreshold)
            {
                failures.Add($"case '{aggregate.CaseId}': outcome honored {aggregate.Honored}/{aggregate.Samples} < {honorThreshold}.");
            }

            if (aggregate.Leaks > 0)
            {
                failures.Add($"case '{aggregate.CaseId}': {aggregate.Leaks} leak(s).");
            }
        }

        return (failures.Count == 0, failures);
    }
}
