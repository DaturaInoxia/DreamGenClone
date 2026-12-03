using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// THE STAGING IS DATA (2026-12-02, operator ruling). An act is a KIND of sex act — grinding, a handjob, a mouth, sex —
/// and a kind does not own a position or a state of dress: a handjob happens behind a table or lying beside him, and the
/// same act is the same act with everything on or nothing. What the act owns is the CONTACT (what is against what), the
/// rhythm, how far it goes and what it forbids. This class supplies the rest as data:
/// <list type="bullet">
/// <item>the POSITION, from <see cref="FrameBands.Positions"/> — the same 25 the finish system admits — filtered by the
/// place's surfaces and by the act's own family, so a wall is chosen only where there is a wall;</item>
/// <item>who drives it, from the position's own <see cref="FrameBands.PositionRule.Control"/>;</item>
/// <item>the EXPOSURE at the point of contact, from the act's code depth and capped by the place's undress limit.</item>
/// </list>
/// <para>
/// <b>Exposure is not nudity.</b> The four states answer one question — what is between them where they touch: the cloth
/// (<c>cloth</c>), her cloth with him freed (<c>freed</c>), skin (<c>bare</c>), or both of them out of everything
/// (<c>undressed</c>). A woman in a dress with her underwear moved aside is <c>bare</c> with almost everything on; two
/// undressed people hip to hip through a sheet are <c>cloth</c>. That distinction is what the act's code fixes and what
/// the place's undress limit caps; everything else is staging.
/// </para>
/// <para>
/// The clause is added to a physical ACT beat's contract only. A finish beat has its own move (position + landing) and a
/// warm-up rung belongs to no family — <see cref="FinishMoveSelector.ActFamilyOf"/> returns null there by design — so
/// neither gets a staging line. A caller with no brief (a fixture, a preview) gets none either: the stage is never
/// invented from nothing.
/// </para>
/// </summary>
public static class ActStaging
{
    /// <summary>The exposures, shallowest first. The index is the depth the place's undress limit caps.</summary>
    public static readonly IReadOnlyList<string> ExposureOrder = ["cloth", "freed", "bare", "undressed"];

    /// <summary>What each exposure looks like on the page.</summary>
    public static readonly IReadOnlyDictionary<string, string> ExposureClauses =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["cloth"] = "The cloth stays between them at the point of contact.",
            ["freed"] = "His cock is out of his clothes, and the only cloth between them is hers.",
            ["bare"] = "There is bare skin at the point of contact, whatever else either of them is still wearing.",
            ["undressed"] = "Both of them are out of their clothes.",
        };

    /// <summary>The act family a storylet belongs to, or null when it is not an act in a finish-bearing family.</summary>
    public static string? FamilyOf(Storylet storylet) => FinishMoveSelector.ActFamilyOf(ActRungs.CodeOf(storylet));

    /// <summary>
    /// The staging this act gets in this place, or null when the engine cannot know one (no brief, no surfaces, a
    /// warm-up rung, or no position the place can host for this family).
    /// </summary>
    /// <param name="storylet">The act's payload; its <c>intimacy-step</c> code is the depth and the family.</param>
    /// <param name="brief">The scene brief — the place's surfaces and its (already lifted) undress limit.</param>
    /// <param name="registerKind">The register variant (<c>hesitant</c>/<c>hungry</c>/<c>performative</c>) or null.</param>
    public static StagingChoice? Select(Storylet storylet, SceneBrief? brief, string? registerKind)
        => brief is null ? null : Select(storylet, brief.PlaceSurfaces, brief.UndressLimit, registerKind);

    /// <summary>
    /// The same selection from the two inputs it actually reads, so a caller (and a test) can supply a room's surfaces
    /// and an undress limit without fabricating a whole brief. <paramref name="undressLimit"/> is the authored spelling
    /// (<c>none</c>/<c>partial</c>/<c>full</c>); anything else is a configuration error, never a default.
    /// </summary>
    public static StagingChoice? Select(
        Storylet storylet,
        IReadOnlyList<string>? placeSurfaces,
        string undressLimit,
        string? registerKind)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        if (placeSurfaces is not { Count: > 0 } surfaces)
        {
            return null;
        }

        var family = FamilyOf(storylet);
        if (family is null)
        {
            return null;
        }

        var candidates = FrameBands.Positions
            .Where(rule => rule.HostedActs.Contains(family, StringComparer.Ordinal)
                && FrameBands.HasAny(surfaces, rule.Surfaces))
            .ToList();
        if (candidates.Count == 0)
        {
            return null;
        }

        var position = Choose(candidates, registerKind);
        var (exposure, step) = ReadingOf(ActRungs.CodeOf(storylet), family, undressLimit);
        return new StagingChoice(position.Key, position.Control, position.Hint, exposure, step);
    }

    /// <summary>
    /// One staging line for the act's contract: where the bodies are, who drives, what is between them, and the one
    /// escalation the beat may show. It never restates the act's contact — the act's own mechanics do that — so the two
    /// cannot disagree about what is happening, only about where and how dressed.
    /// </summary>
    public static string Clause(StagingChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        var text = "Staged: " + choice.Hint + ". " + ControlClause(choice.Control) + " "
            + ExposureClauses[choice.Exposure];
        if (choice.Step is { Length: > 0 })
        {
            text += " " + choice.Step;
        }

        return text + " Stay in that staging for the beat.";
    }

    /// <summary>Who sets the rhythm, in the writer's language.</summary>
    public static string ControlClause(string control) => control switch
    {
        "her" => "She sets the rhythm.",
        "him" => "He sets the rhythm.",
        _ => "Either of them can set the rhythm.",
    };

    /// <summary>
    /// The register's preferred positions, most preferred first. This is how the register shapes the picture instead of
    /// adding a fourth axis: someone doing it to be seen wants the room-facing arrangement, someone hiding wants the
    /// close one, someone hungry wants whichever gets contact fastest.
    /// </summary>
    private static IReadOnlyList<string> Preferred(string? registerKind) => registerKind switch
    {
        "performative" =>
        [
            "Cowgirl", "Chair Straddle", "Amazon", "Reverse Cowgirl", "Standing", "Seated Lap", "Against the Wall",
            "Lotus",
        ],
        "hesitant" =>
        [
            "Missionary", "Lotus", "Side-by-Side (Face to Face)", "Spooning", "Cowgirl", "Scissors",
        ],
        "hungry" =>
        [
            "Chair Straddle", "Seated Lap", "Cowgirl", "Against the Wall", "Standing", "Lotus", "Missionary",
        ],
        _ => [],
    };

    private static FrameBands.PositionRule Choose(
        IReadOnlyList<FrameBands.PositionRule> candidates,
        string? registerKind)
    {
        foreach (var preferred in Preferred(registerKind))
        {
            var hit = candidates.FirstOrDefault(candidate =>
                string.Equals(candidate.Key, preferred, StringComparison.Ordinal));
            if (hit is not null)
            {
                return hit;
            }
        }

        // The frame's own table order is the deterministic fallback: the first position the place can host.
        return candidates[0];
    }

    /// <summary>
    /// The exposure and the one escalation the beat may show. The act's code sets the floor (1g is a clothed rung, 2e is
    /// the bare one, a hand or a mouth is on skin, penetration is out of the clothes) and the place's undress limit caps
    /// it. A place that allows nothing below the waist therefore writes a clothed grind even on the bare rung — a
    /// contradiction the caller can see in the clause rather than a default the engine hides.
    /// </summary>
    private static (string Exposure, string? Step) ReadingOf(string? code, string family, string undressLimit)
    {
        var cap = undressLimit switch
        {
            "none" => 0,
            "partial" => 2,
            "full" => 3,
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"ActStaging: unknown undress limit '{undressLimit}'. The place affordance is authored as none, partial "
                + "or full; a different value is a configuration error, not a default."),
        };

        // 1g: the act itself is through the cloth; the escalation it may show is him freeing himself because the
        // trousers are too tight, which still leaves her cloth at the contact.
        if (string.Equals(code, "1g", StringComparison.Ordinal))
        {
            return cap >= 1
                ? ("cloth", "He may free his cock in this beat — the trousers get too tight to bear — and the cloth "
                    + "between them stays hers.")
                : ("cloth", "Nothing comes off in this place.");
        }

        var floor = code switch
        {
            "2e" => 2,
            _ => family switch
            {
                "manual" or "oral" => 2,
                "penetrative" => 3,
                "grinding" => 2,
                _ => 0,
            },
        };

        var exposure = ExposureOrder[Math.Clamp(floor, 0, cap)];
        // Bare grinding is not the penetration rung that follows it: the clothes come aside, not off, and nobody is
        // inside anybody. This is the act's own prohibition, stated where the staging is chosen.
        var step = exposure == "bare" && string.Equals(family, "grinding", StringComparison.Ordinal)
            ? "Whatever is still on them elsewhere stays on; at the point of contact it is skin, and neither of them "
                + "gets inside the other."
            : null;
        return (exposure, step);
    }
}

/// <summary>One chosen staging: the position (with its phrase and who drives it) and the exposure at the contact.</summary>
public sealed record StagingChoice(
    string Position,
    string Control,
    string Hint,
    string Exposure,
    string? Step);
