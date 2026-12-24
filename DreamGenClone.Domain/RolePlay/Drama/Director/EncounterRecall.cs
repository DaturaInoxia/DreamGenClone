using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// OPERATOR REQUIREMENT (§14, 2026-12-03): a telling is a RECALL OF THE RECORD, not a new event invented at confession
/// time. This builds the contract clause from the encounter the session actually played — the act, its words, its code,
/// the clock, and (when the engine's move recorded it) where it ended.
/// <para>
/// It reads the journal, so replay reconstructs the same clause. It returns null when the session has no encounter to
/// recall: a tell beat with nothing behind it must not be written as if there were one.
/// </para>
/// </summary>
public static class EncounterRecall
{
    /// <summary>The recall clause for the newest encounter, or null when the session recorded none.</summary>
    public static string? Clause(IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        Fact? act = null;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "act-in-progress", StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal))
            {
                act = fact;
            }
        }

        if (act is null)
        {
            return null;
        }

        var rawWhat = Text(act, "what");
        var code = Text(act, "code");
        var hasWhat = !string.IsNullOrWhiteSpace(rawWhat);
        string action;
        if (hasWhat)
        {
            action = rawWhat!;
        }
        else if (!string.IsNullOrWhiteSpace(code))
        {
            action = "carried out act code " + code;
        }
        else
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Encounter recall: fact '{act.FactId}' ({act.FactTypeId}) has neither 'what' nor 'code'; recall cannot invent an act description.");
        }

        var scene = Arg(act, "scene");

        Fact? finish = null;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal) || fact.StepIndex < act.StepIndex)
            {
                continue;
            }

            finish = fact;
        }

        var text = "Recall from the record: at "
            + Time(act.ClockMinute)
            + " she " + action
            + (hasWhat && !string.IsNullOrWhiteSpace(code) ? " (code " + code + ")" : string.Empty)
            + (scene is null
                ? string.Empty
                : ", scene " + Convert.ToString(scene, System.Globalization.CultureInfo.InvariantCulture));

        if (finish is not null && Text(finish, "place") is { Length: > 0 } place)
        {
            text += ", and it ended " + place;
        }

        text += ". Her account must match that record; if she leaves something out or changes it, that is a lie.";
        return text;
    }

    private static string Time(int clockMinute)
    {
        var hour = (clockMinute / 60) % 24;
        var minute = clockMinute % 60;
        return hour.ToString("00", System.Globalization.CultureInfo.InvariantCulture)
            + ":"
            + minute.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static object? Arg(Fact fact, string key)
        => fact.Args.TryGetValue(key, out var value) ? value : null;

    private static string? Text(Fact fact, string key)
        => fact.Args.TryGetValue(key, out var value) ? value as string : null;
}
