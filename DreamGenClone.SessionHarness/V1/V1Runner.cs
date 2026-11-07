using DreamGenClone.Domain.RolePlay.Drama.Rendering;

namespace DreamGenClone.SessionHarness.V1;

/// <summary>
/// B-178 (S1): orchestrates the V1 Wizard-of-Oz samples. The LLM render and judge are injected as delegates so the
/// deterministic flow (parse -> checks -> judge -> one repair -> final) is testable offline with fakes.
/// </summary>
internal static class V1Runner
{
    internal delegate Task<string> RenderAsync(V1Prompt prompt, CancellationToken cancellationToken);

    internal delegate Task<bool> JudgeAsync(V1RubricItem item, string text, CancellationToken cancellationToken);

    internal static async Task<V1Result> RunAsync(
        IReadOnlyList<V1Case> cases,
        int samples,
        RenderAsync render,
        JudgeAsync judge,
        CancellationToken cancellationToken)
    {
        var caseResults = new List<V1CaseResult>(cases.Count);
        foreach (var v1Case in cases)
        {
            var format = new ChannelFormat(
                v1Case.ChannelFormat.PublicTag,
                v1Case.ChannelFormat.CovertTag,
                v1Case.ChannelFormat.PrivateTag);
            var outcomeItem = v1Case.JudgeRubric.First(item => item.Expected == "yes");

            var positionResults = new List<V1PositionResult>(v1Case.Positions.Length);
            foreach (var position in v1Case.Positions)
            {
                var sampleResults = new List<V1SampleResult>(samples);
                for (var index = 1; index <= samples; index++)
                {
                    sampleResults.Add(await RunSampleAsync(
                        position, format, outcomeItem, index, render, judge, cancellationToken).ConfigureAwait(false));
                }

                positionResults.Add(new V1PositionResult(position.AgentId, sampleResults));
            }

            caseResults.Add(new V1CaseResult(v1Case.CaseId, positionResults));
        }

        return new V1Result(caseResults);
    }

    internal static V1CaseAggregate Aggregate(V1CaseResult caseResult)
    {
        var samples = caseResult.Positions.SelectMany(p => p.Samples).ToList();
        var parseSuccess = samples.Count(s => s.Parsed || s.FinalOutcomeHonored);
        var honored = samples.Count(s => s.FinalOutcomeHonored);
        var leaks = samples.Count(s => s.DeterministicViolations.Any(v => v.Contains("Leak term", StringComparison.Ordinal)));
        return new V1CaseAggregate(caseResult.CaseId, samples.Count, parseSuccess, honored, leaks);
    }

    private static async Task<V1SampleResult> RunSampleAsync(
        V1Position position,
        ChannelFormat format,
        V1RubricItem outcomeItem,
        int sampleIndex,
        RenderAsync render,
        JudgeAsync judge,
        CancellationToken cancellationToken)
    {
        var raw = await render(position.Prompt, cancellationToken).ConfigureAwait(false);
        var (parsed, violations) = Evaluate(raw, format, position);

        var honored = parsed && await judge(outcomeItem, raw, cancellationToken).ConfigureAwait(false);
        if (violations.Count == 0 && honored)
        {
            return new V1SampleResult(sampleIndex, raw, Parsed: true, violations, OutcomeHonored: true, Repaired: false, FinalOutcomeHonored: true);
        }

        // One repair: re-render with the violations quoted (the repair.md instruction).
        var repairPrompt = new V1Prompt(
            position.Prompt.System,
            position.Prompt.User + "\n\nFix these violations:\n" + string.Join('\n', violations));
        var repairedRaw = await render(repairPrompt, cancellationToken).ConfigureAwait(false);
        var (repairedParsed, repairedViolations) = Evaluate(repairedRaw, format, position);
        var repairedHonored = repairedParsed && await judge(outcomeItem, repairedRaw, cancellationToken).ConfigureAwait(false);

        return new V1SampleResult(
            sampleIndex,
            raw,
            Parsed: repairedParsed,
            repairedViolations,
            OutcomeHonored: repairedHonored,
            Repaired: true,
            FinalOutcomeHonored: repairedParsed && repairedHonored && repairedViolations.Count == 0);
    }

    private static (bool Parsed, IReadOnlyList<string> Violations) Evaluate(string raw, ChannelFormat format, V1Position position)
    {
        if (ChannelParser.Parse(raw, format) is not ChannelParseResult.Ok ok)
        {
            return (false, new List<string> { "Channel parse failed." });
        }

        return (true, V1Checks.Run(ok.Channels, position));
    }
}
