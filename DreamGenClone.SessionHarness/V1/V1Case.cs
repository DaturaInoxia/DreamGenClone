using System.Text.Json;

namespace DreamGenClone.SessionHarness.V1;

internal sealed record V1ChannelFormat(string PublicTag, string CovertTag, string PrivateTag);
internal sealed record V1Prompt(string System, string User);
internal sealed record V1WordTarget(int Min, int Max);
internal sealed record V1Contract(
    string[] MustInclude,
    string[] MustNot,
    string StopCondition,
    V1WordTarget WordTarget,
    string[] CovertActionIds);
internal sealed record V1Position(
    string AgentId,
    string DisplayName,
    V1Prompt Prompt,
    V1Contract Contract,
    string[] LeakTerms);
internal sealed record V1RubricItem(string Id, string Question, string Expected);
internal sealed record V1Case(
    string CaseId,
    string Situation,
    string DecidedOutcome,
    V1ChannelFormat ChannelFormat,
    V1Position[] Positions,
    V1RubricItem[] JudgeRubric);

/// <summary>Loads and validates the V1 Wizard-of-Oz fixtures (B-178).</summary>
internal static class V1FixtureLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    internal static IReadOnlyList<V1Case> Load(string fixturesDirectory)
    {
        var files = Directory.GetFiles(fixturesDirectory, "*.json")
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();
        if (files.Count == 0)
        {
            throw new InvalidOperationException($"No fixture JSON files found in '{fixturesDirectory}'.");
        }

        return files.Select(LoadFile).ToList();
    }

    internal static V1Case LoadFile(string path)
    {
        var v1Case = JsonSerializer.Deserialize<V1Case>(File.ReadAllText(path), Options)
            ?? throw new InvalidOperationException($"Fixture '{path}' is null or empty.");
        Validate(v1Case, Path.GetFileName(path));
        return v1Case;
    }

    private static void Validate(V1Case v1Case, string name)
    {
        void Fail(string message) => throw new InvalidOperationException($"Fixture '{name}': {message}");

        if (string.IsNullOrWhiteSpace(v1Case.CaseId)) Fail("caseId is missing.");
        if (string.IsNullOrWhiteSpace(v1Case.Situation)) Fail("situation is missing.");
        if (string.IsNullOrWhiteSpace(v1Case.DecidedOutcome)) Fail("decidedOutcome is missing.");
        if (v1Case.ChannelFormat is null
            || string.IsNullOrWhiteSpace(v1Case.ChannelFormat.PublicTag)
            || string.IsNullOrWhiteSpace(v1Case.ChannelFormat.CovertTag)
            || string.IsNullOrWhiteSpace(v1Case.ChannelFormat.PrivateTag))
        {
            Fail("channelFormat must define publicTag, covertTag and privateTag.");
        }

        if (v1Case.Positions is null || v1Case.Positions.Length == 0) Fail("positions is empty.");
        foreach (var position in v1Case.Positions)
        {
            if (string.IsNullOrWhiteSpace(position.AgentId)) Fail("a position is missing agentId.");
            if (position.Prompt is null || string.IsNullOrWhiteSpace(position.Prompt.System) || string.IsNullOrWhiteSpace(position.Prompt.User))
            {
                Fail($"position '{position.AgentId}' is missing prompt.system or prompt.user.");
            }

            if (position.Contract is null || string.IsNullOrWhiteSpace(position.Contract.StopCondition))
            {
                Fail($"position '{position.AgentId}' is missing contract.stopCondition.");
            }

            if (position.Contract.WordTarget is null || position.Contract.WordTarget.Min <= 0 || position.Contract.WordTarget.Max < position.Contract.WordTarget.Min)
            {
                Fail($"position '{position.AgentId}' has an invalid contract.wordTarget.");
            }
        }

        if (v1Case.JudgeRubric is null || v1Case.JudgeRubric.Length == 0) Fail("judgeRubric is empty.");
        foreach (var item in v1Case.JudgeRubric)
        {
            if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.Question))
            {
                Fail("a judge rubric item is missing id or question.");
            }

            if (item.Expected is not ("yes" or "no"))
            {
                Fail($"judge rubric item '{item.Id}' has an invalid expected value '{item.Expected}'.");
            }
        }
    }
}
