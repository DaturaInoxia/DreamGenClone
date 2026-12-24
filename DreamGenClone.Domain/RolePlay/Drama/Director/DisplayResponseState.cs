using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-508: the pair's display-response position. <c>taken</c> is only the other man's answer to the wife's display;
/// it is never an accepted advance. It leaves him owing his own non-contact overture, recorded by
/// <c>advance-started</c>, before any contact can open the encounter.
/// </summary>
public sealed record DisplayResponseSnapshot(
    bool Owed,
    int? AnswerStep = null,
    string? How = null,
    string? DisplayWhat = null,
    int? OvertureStep = null,
    string? OvertureBeat = null)
{
    public static readonly DisplayResponseSnapshot None = new(false);
}

public sealed record DisplayResponseEntry(string WifeId, string ViewerId, DisplayResponseSnapshot Response);

public sealed record DisplayResponseMap(IReadOnlyList<DisplayResponseEntry> Entries)
{
    public static readonly DisplayResponseMap Empty = new([]);

    public DisplayResponseSnapshot For(string wifeId, string viewerId)
    {
        var entry = Entries.FirstOrDefault(entry =>
            string.Equals(entry.WifeId, wifeId, StringComparison.Ordinal)
            && string.Equals(entry.ViewerId, viewerId, StringComparison.Ordinal));
        if (entry is null)
        {
            return DisplayResponseSnapshot.None;
        }

        return entry.Response ?? throw new DramaConfigurationException(
            "DRAMA-CFG-003",
            $"Display-response entry for wife '{wifeId}' and viewer '{viewerId}' has a null Response.");
    }

    public bool IsOwed(string wifeId, string viewerId) => For(wifeId, viewerId).Owed;
}

public static class DisplayResponseState
{
    public const string DisplayAnsweredFactType = "display-answered";
    public const string AdvanceStartedFactType = "advance-started";
    public const string Overture = "overture";
    public const string Formal = "formal";

    /// <summary>
    /// D-520: the single predicate for a storylet that records the other man's own answer to the display. It is read
    /// from top-level effects and check-outcome branches, so an overture cannot be recognized in one consumer and
    /// missed in another. It does not judge the answer: flu, leading-question and proposition can still fall flat
    /// or be refused by their own outcome.
    /// </summary>
    public static bool WritesAdvanceStarted(StoryletEntry entry, string? initiatorRole)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (string.IsNullOrWhiteSpace(initiatorRole))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Storylet '{entry.Id}': WritesAdvanceStarted requires a nonblank initiatorRole.");
        }

        foreach (var effect in entry.Payload.Effects)
        {
            if (WritesAdvanceStarted(effect, initiatorRole))
            {
                return true;
            }
        }

        foreach (var check in entry.Payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    if (WritesAdvanceStarted(effect, initiatorRole))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool WritesAdvanceStarted(string effect, string initiatorRole)
        => effect.Contains("fact('" + AdvanceStartedFactType + "'", StringComparison.Ordinal)
            && Regex.IsMatch(
                effect,
                @"(?<![A-Za-z0-9_])a\s*:\s*" + Regex.Escape(initiatorRole) + @"(?![A-Za-z0-9_])",
                RegexOptions.CultureInvariant)
            && effect.Contains("b: wife", StringComparison.Ordinal);

    public static DisplayResponseMap ReadAll(
        IReadOnlyList<Fact> facts,
        string? wifeId,
        IEnumerable<string> viewerIds)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(viewerIds);
        if (string.IsNullOrWhiteSpace(wifeId))
        {
            return DisplayResponseMap.Empty;
        }

        var entries = viewerIds
            .Where(viewerId => !string.IsNullOrWhiteSpace(viewerId))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(viewerId => viewerId, StringComparer.Ordinal)
            .Select(viewerId => new DisplayResponseEntry(
                wifeId,
                viewerId,
                Read(facts, wifeId, viewerId)))
            .ToList();
        return new DisplayResponseMap(entries);
    }

    /// <summary>
    /// Reads the latest display answer for the selected wife/other pair and, when it was taken, whether the other man
    /// has since made his own overture. Missing required fact arguments are configuration errors; an answer that does
    /// not match a <c>displayed</c> fact is not treated as a display exchange.
    /// </summary>
    public static DisplayResponseSnapshot Read(
        IReadOnlyList<Fact> facts,
        string? wifeId,
        string? otherId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (string.IsNullOrWhiteSpace(wifeId) || string.IsNullOrWhiteSpace(otherId))
        {
            return DisplayResponseSnapshot.None;
        }

        var ordered = facts
                    .OrderBy(fact => fact.StepIndex)
                    .ThenBy(fact => fact.FactId, StringComparer.Ordinal)
                    .ToList();
                Fact? answer = null;
        string? answerHow = null;
        string? answerWhat = null;
                foreach (var fact in ordered)
        {
            if (!string.Equals(fact.FactTypeId, DisplayAnsweredFactType, StringComparison.Ordinal)
                || !IsEngine(fact)
                || !Pair(fact, wifeId, otherId))
            {
                continue;
            }

            answer = fact;
            answerWhat = RequiredText(fact, "what");
            answerHow = RequiredText(fact, "how");
            if (!string.Equals(answerHow, "taken", StringComparison.Ordinal)
                && !string.Equals(answerHow, "refused", StringComparison.Ordinal))
            {
                throw Config(
                    fact,
                    $"display-answered how must be 'taken' or 'refused', got '{answerHow}'.");
            }
        }

        if (answer is null)
        {
            return DisplayResponseSnapshot.None;
        }

        if (!HasMatchingDisplay(ordered, wifeId, otherId, answerWhat!, answer.StepIndex))
        {
            return new DisplayResponseSnapshot(
                false,
                answer.StepIndex,
                answerHow,
                answerWhat);
        }

        if (!string.Equals(answerHow, "taken", StringComparison.Ordinal))
        {
            return new DisplayResponseSnapshot(
                false,
                answer.StepIndex,
                answerHow,
                answerWhat);
        }

        foreach (var fact in ordered)
        {
            if (!string.Equals(fact.FactTypeId, AdvanceStartedFactType, StringComparison.Ordinal)
                || !IsEngine(fact)
                || fact.StepIndex <= answer.StepIndex
                                || !OtherToWife(fact, wifeId, otherId))
            {
                continue;
            }

            var kind = RequiredText(fact, "kind");
            if (!string.Equals(kind, Overture, StringComparison.Ordinal)
                && !string.Equals(kind, Formal, StringComparison.Ordinal))
            {
                throw Config(fact, $"advance-started kind must be 'overture' or 'formal', got '{kind}'.");
            }

            var beat = RequiredText(fact, "beat");
            return new DisplayResponseSnapshot(
                false,
                answer.StepIndex,
                answerHow,
                answerWhat,
                fact.StepIndex,
                beat);
        }

        return new DisplayResponseSnapshot(
            true,
            answer.StepIndex,
            answerHow,
            answerWhat);
    }

    private static bool HasMatchingDisplay(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string otherId,
        string what,
        int answerStep)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, "displayed", StringComparison.Ordinal)
                || !IsEngine(fact)
                || fact.StepIndex > answerStep
                || !Pair(fact, wifeId, otherId)
                || !fact.Args.TryGetValue("what", out var value)
                || value is not string displayedWhat)
            {
                continue;
            }

            if (string.Equals(displayedWhat, what, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool OtherToWife(Fact fact, string wifeId, string otherId)
        => fact.Args.TryGetValue("a", out var a)
            && fact.Args.TryGetValue("b", out var b)
            && string.Equals(a as string, otherId, StringComparison.Ordinal)
            && string.Equals(b as string, wifeId, StringComparison.Ordinal);

    private static bool Pair(Fact fact, string wifeId, string otherId)
        => fact.Args.TryGetValue("a", out var a)
            && fact.Args.TryGetValue("b", out var b)
            && ((string.Equals(a as string, wifeId, StringComparison.Ordinal)
                    && string.Equals(b as string, otherId, StringComparison.Ordinal))
                || (string.Equals(a as string, otherId, StringComparison.Ordinal)
                    && string.Equals(b as string, wifeId, StringComparison.Ordinal)));

    private static string RequiredText(Fact fact, string key)
    {
        if (!fact.Args.TryGetValue(key, out var value) || value is not string text || string.IsNullOrWhiteSpace(text))
        {
            throw Config(fact, $"missing required text argument '{key}'.");
        }

        return text;
    }

    private static bool IsEngine(Fact fact)
        => string.Equals(fact.Provenance, FactProvenance.Engine, StringComparison.Ordinal);

    private static DramaConfigurationException Config(Fact fact, string detail)
        => new(
            "DRAMA-CFG-002",
            $"Fact '{fact.FactId}' ({fact.FactTypeId}) {detail}");
}