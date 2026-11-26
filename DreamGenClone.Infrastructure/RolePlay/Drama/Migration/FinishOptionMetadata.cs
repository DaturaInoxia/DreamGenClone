namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>Which vocabulary an option belongs to (FINISH-SYSTEM-DESIGN A.8.1).</summary>
internal enum FinishOptionClass
{
    /// <summary>One of the 16 his-finish locations, converted from <c>RPFinishLocations</c>.</summary>
    FinishLocation,

    /// <summary>One of the 6 her-finish locations (new authoring: hers never existed in the legacy system).</summary>
    HerFinishLocation,

    /// <summary>One of the 25 positions, converted from <c>RPPositions</c>.</summary>
    Position,
}

/// <summary>Who controls an option — the axis the legacy dominance columns encoded.</summary>
internal enum FinishController
{
    Him,
    Her,
    Either,
}

/// <summary>
/// One intimacy option and its SIX metadata fields (FINISH-SYSTEM-DESIGN A.8.1). Positions and finish locations are not
/// different kinds of thing: they are the same admission question projected onto two vocabularies, which is why they
/// share this record.
/// </summary>
internal sealed record FinishOption(
    string Key,
    FinishOptionClass Class,
    IReadOnlyList<string> Acts,
    FinishController Control,
    bool SubmissionFlavoured,
    int Tier,
    string? Requirement,
    string Prose,
    string? AliasOf = null,
    string? FacialState = null)
{
    /// <summary>
    /// The option's own short landing phrase, used for BOTH halves of the contract: the must-include names the place
    /// ("it ends {Prose}") and every forbidden place gets its own must-not clause ("he does not finish {Prose}"). One
    /// phrase, so the two halves cannot describe different places.
    /// </summary>
    public string Landing => Prose;
}

/// <summary>
/// One generated finish storylet (FINISH-SYSTEM-DESIGN C.2). <see cref="Comply"/> false is the will tier, true is the
/// comply twin; <see cref="Finisher"/> is whose finish it is; <see cref="Options"/> is the admitted set, primary first.
/// </summary>
internal sealed record FinishFamily(
    string Id,
    string Act,
    string Finisher,
    bool Comply,
    string Primary,
    IReadOnlyList<string> Options,
    IReadOnlyList<string> ActCodes,
    string Position,
    string? HerRegister = null,
    string? PleasureType = null);

/// <summary>
/// THE authored finish content table (FINISH-SYSTEM-DESIGN A.8.1, C.2, C.3, C.5.1). It is read by
/// <see cref="FinishVocabularyConverter"/> (to fold each option's reading into its vocabulary entry) and by
/// <see cref="FinishStoryletConverter"/> (to expand act evidence, location requirements, contracts and effects), and by
/// the tests that assert the one-surface invariants. There is deliberately no second copy: a location's acts are written
/// once, here, and every generated payload derives from it.
/// <para>
/// <b>What is authored and what is converted.</b> The 16 location keys, the 6 her-location keys and the 25 position keys
/// are the vocabulary; the 16 and the 25 (and their descriptions) are CONVERTED from the database, and this table only
/// attaches the metadata to a name it must already know. A key in the database that is not here is refused by the
/// converter (never silently dropped), and a key here that the database no longer has is refused by the same call.
/// </para>
/// <para>
/// <b>Decision 23.</b> No legacy band string appears anywhere in this table: `DesireBand`/`SelfRespectBand`/
/// `WifeDominanceBand`/`OtherManDominanceBand`/`Any` are evidence for the shape of the rule (`POSITION-MATRIX-FIT`
/// B.4's three thresholds) and are not content. What replaces them is the three-tier evaluation of A.8.2, which reads
/// numbers, and the flags below, which say what an option IS.
/// </para>
/// </summary>
internal static class FinishOptionMetadata
{
    internal const string Other = "other";
    internal const string Wife = "wife";

    /// <summary>The act families a finish can belong to (§B.2's `finish.act` domain).</summary>
    internal static readonly IReadOnlyList<string> ActFamilies = ["clothed", "grinding", "manual", "oral", "penetrative"];

    /// <summary>Requirement tokens this table understands; anything else is a generator error.</summary>
    internal static readonly IReadOnlyList<string> KnownRequirements =
    [
        "penetration", "oral", "manual", "grinding", "ejaculationIntensity>=30", "needs-act:anal", "needs-act:foot",
    ];

    /// <summary>
    /// The two options no act can reach yet (decision 7): kept in the vocabulary, named by no family, and marked so a
    /// generator run before S3 refuses instead of inventing content.
    /// </summary>
    internal static readonly IReadOnlyList<string> NeedsAct = ["In Ass", "On Feet"];

    // ── The 16 his-finish locations, converted keys with authored metadata ─────────────────────────────────────
    private static readonly FinishOption[] FinishLocationOptions =
    [
        new("Creampie", FinishOptionClass.FinishLocation, ["penetrative"], FinishController.Him, false, 3,
            "penetration", "inside her cunt"),
        new("On Pussy", FinishOptionClass.FinishLocation, ["manual", "penetrative", "grinding"], FinishController.Him,
            false, 2, null, "across her pussy"),
        new("On Stomach", FinishOptionClass.FinishLocation, ["manual", "penetrative", "grinding"], FinishController.Him,
            false, 2, null, "across her stomach"),
        new("On Back", FinishOptionClass.FinishLocation, ["manual", "penetrative", "grinding"], FinishController.Him,
            false, 2, null, "across her back"),
        new("On Tits", FinishOptionClass.FinishLocation, ["manual", "oral", "penetrative", "grinding"],
            FinishController.Him, false, 2, null, "across her tits"),
        new("On Thighs", FinishOptionClass.FinishLocation, ["grinding", "manual", "penetrative"], FinishController.Him,
            false, 1, null, "across her thighs"),
        new("Pull-out", FinishOptionClass.FinishLocation, ["manual", "oral", "penetrative", "grinding"],
            FinishController.Him, false, 3, null, "away from her body"),
        new("Pearl Necklace", FinishOptionClass.FinishLocation, ["manual", "oral"], FinishController.Him, true, 4,
            "ejaculationIntensity>=30", "across her collarbone"),
        new("On Ass", FinishOptionClass.FinishLocation, ["manual", "penetrative", "grinding"], FinishController.Him,
            true, 3, null, "across her arse"),
        new("On Face", FinishOptionClass.FinishLocation, ["manual", "oral"], FinishController.Him, true, 4,
            "ejaculationIntensity>=30", "across her face"),
        new("Facial Eyes Closed", FinishOptionClass.FinishLocation, ["manual", "oral"], FinishController.Him, true, 4,
            "ejaculationIntensity>=30", "across her face with her eyes closed", "On Face", "Eyes Closed"),
        new("In Mouth No Swallow", FinishOptionClass.FinishLocation, ["oral"], FinishController.Him, true, 3,
            "oral", "in her mouth and she does not swallow"),
        new("In Mouth Swallow", FinishOptionClass.FinishLocation, ["oral"], FinishController.Him, false, 3,
            "oral", "in her mouth and she swallows"),
        new("Facial Open Mouth", FinishOptionClass.FinishLocation, ["manual", "oral"], FinishController.Him, true, 4,
            "ejaculationIntensity>=30", "across her face with her mouth open", "On Face", "Open Mouth"),
        new("In Ass", FinishOptionClass.FinishLocation, ["penetrative"], FinishController.Him, true, 5,
            "needs-act:anal", "inside her arse"),
        new("On Feet", FinishOptionClass.FinishLocation, ["penetrative", "grinding"], FinishController.Him, false, 4,
            "needs-act:foot", "across her feet"),
    ];

    // ── The 6 her-finish locations (new authoring; hers never existed) ─────────────────────────────────────────
    private static readonly FinishOption[] HerFinishLocationOptions =
    [
        new("His Fingers", FinishOptionClass.HerFinishLocation, ["manual"], FinishController.Him, false, 2,
            "manual", "on his fingers"),
        new("Her Own Hand", FinishOptionClass.HerFinishLocation, ["manual"], FinishController.Her, false, 2,
            "manual", "on her own hand"),
        new("His Thigh", FinishOptionClass.HerFinishLocation, ["grinding"], FinishController.Him, false, 2,
            "grinding", "on his thigh"),
        new("His Mouth", FinishOptionClass.HerFinishLocation, ["oral"], FinishController.Him, false, 3,
            "oral", "against his mouth"),
        new("On His Face", FinishOptionClass.HerFinishLocation, ["oral"], FinishController.Her, false, 4,
            "oral", "on his face"),
        new("Inside Her", FinishOptionClass.HerFinishLocation, ["penetrative"], FinishController.Either, false, 4,
            "penetration", "around him, inside her"),
    ];

    // ── The 25 positions, converted keys with authored metadata (FINISH-SYSTEM-DESIGN C.5.1) ───────────────────
    // 23 are penetrative and 2 are oral (POSITION-MATRIX-FIT C.4). `manual` and `grinding` are authored readings of
    // what the body can do in the position; `submissionFlavoured` is the engine's re-cut, not the legacy correlation.
    private static readonly FinishOption[] PositionOptions =
    [
        new("Missionary", FinishOptionClass.Position, ["penetrative", "manual", "grinding"], FinishController.Either,
            false, 1, "penetration", "on her back beneath him"),
        new("Doggy Style", FinishOptionClass.Position, ["penetrative", "manual"], FinishController.Him, false, 2,
            "penetration", "on her hands and knees"),
        new("Cowgirl", FinishOptionClass.Position, ["penetrative", "grinding"], FinishController.Her, false, 2,
            "penetration", "astride him"),
        new("Reverse Cowgirl", FinishOptionClass.Position, ["penetrative"], FinishController.Her, false, 3,
            "penetration", "astride him facing away"),
        new("Spooning", FinishOptionClass.Position, ["penetrative", "manual", "grinding"], FinishController.Either,
            false, 1, "penetration", "on their sides, behind her"),
        new("Lotus", FinishOptionClass.Position, ["penetrative", "grinding"], FinishController.Either, false, 2,
            "penetration", "in his lap, face to face"),
        new("Standing", FinishOptionClass.Position, ["penetrative", "grinding", "manual"], FinishController.Him, false, 2,
            "penetration", "standing against her"),
        new("Scissors", FinishOptionClass.Position, ["penetrative", "grinding", "manual"], FinishController.Either,
            false, 2, "penetration", "legs scissored together"),
        new("Piledriver", FinishOptionClass.Position, ["penetrative"], FinishController.Him, true, 5,
            "penetration", "legs folded back over her"),
        new("Face-Sitting", FinishOptionClass.Position, ["oral"], FinishController.Her, false, 4,
            "oral", "seated over his mouth"),
        new("Side-by-Side (Face to Face)", FinishOptionClass.Position, ["penetrative", "manual", "grinding"],
            FinishController.Either, false, 1, "penetration", "face to face on their sides"),
        new("Seated Lap", FinishOptionClass.Position, ["penetrative", "grinding", "manual"], FinishController.Her,
            false, 2, "penetration", "in his lap in the chair"),
        new("Against the Wall", FinishOptionClass.Position, ["penetrative", "grinding", "manual"], FinishController.Him,
            false, 3, "penetration", "pressed against the wall"),
        new("Over the Edge", FinishOptionClass.Position, ["penetrative", "manual"], FinishController.Him, false, 3,
            "penetration", "bent over the edge of the surface"),
        new("Butterfly (Legs Raised)", FinishOptionClass.Position, ["penetrative"], FinishController.Him, true, 4,
            "penetration", "legs held up at the edge of the bed"),
        new("Bridge", FinishOptionClass.Position, ["penetrative"], FinishController.Him, true, 5,
            "penetration", "arched up off the surface"),
        new("Prone Bone", FinishOptionClass.Position, ["penetrative"], FinishController.Him, true, 4,
            "penetration", "flat under his weight"),
        new("Wheelbarrow", FinishOptionClass.Position, ["penetrative"], FinishController.Him, true, 5,
            "penetration", "held up on her hands"),
        new("Amazon", FinishOptionClass.Position, ["penetrative", "grinding"], FinishController.Her, false, 4,
            "penetration", "above him over his raised knees"),
        new("Chair Straddle", FinishOptionClass.Position, ["penetrative", "grinding", "manual"], FinishController.Her,
            false, 2, "penetration", "straddling him in the chair"),
        new("Kneeling Behind", FinishOptionClass.Position, ["penetrative", "manual"], FinishController.Him, false, 2,
            "penetration", "kneeling, back against his chest"),
        new("Standing Rear Entry", FinishOptionClass.Position, ["penetrative", "manual"], FinishController.Him, false, 2,
            "penetration", "bent forward, standing"),
        new("Cradle", FinishOptionClass.Position, ["penetrative", "manual"], FinishController.Him, false, 3,
            "penetration", "hips lifted into his lap"),
        new("69 (Mutual Oral)", FinishOptionClass.Position, ["oral"], FinishController.Either, false, 4,
            "oral", "mouth to mouth, reversed"),
        new("Suspended (Lifted)", FinishOptionClass.Position, ["penetrative"], FinishController.Him, true, 5,
            "penetration", "lifted clear off the ground"),
    ];

    internal static readonly IReadOnlyList<FinishOption> Options =
    [
        .. FinishLocationOptions, .. HerFinishLocationOptions, .. PositionOptions,
    ];

    // ── The 12 S1 storylets (FINISH-SYSTEM-DESIGN C.2) ─────────────────────────────────────────────────────────
    // Eight will bases (three his, one hers per family) plus four comply twins (his-direction only: submission is
    // something done to her by permission, and her own climax is never that).
    internal static readonly IReadOnlyList<FinishFamily> Families =
    [
        // grinding — act codes 1c-1g (clothed pressing) and 4c (bare grinding)
        new("finish.grinding", "grinding", Other, false, "On Thighs",
            ["On Thighs", "On Stomach", "On Pussy", "Pull-out"],
            ["1c", "1d", "1e", "1f", "1g", "4c"], "Standing"),
        new("finish.grinding.comply", "grinding", Other, true, "On Ass",
            ["On Ass", "On Stomach", "On Pussy"],
            ["1c", "1d", "1e", "1f", "1g", "4c"], "Standing"),
        new("finish.grinding.her", "grinding", Wife, false, "His Thigh",
            ["His Thigh"], ["4c"], "Standing", HerRegister: "Yielding", PleasureType: "clitoral"),

        // manual on him — 3a first touch of his shaft, 3c reciprocal, 4a sustained, 4d double stimulation
        new("finish.manual.him", "manual", Other, false, "On Stomach",
            ["On Stomach", "On Tits", "On Back", "On Pussy", "On Thighs", "Pull-out"],
            ["3a", "3c", "4a", "4d"], "Missionary"),
        new("finish.manual.him.comply", "manual", Other, true, "On Face",
            ["On Face", "Pearl Necklace", "On Ass"],
            ["3a", "3c", "4a", "4d"], "Missionary"),
        new("finish.manual.her", "manual", Wife, false, "His Fingers",
            ["His Fingers", "Her Own Hand"],
            ["3b", "3c", "4b", "4c", "4d"], "Spooning", HerRegister: "Welcoming", PleasureType: "clitoral"),

        // oral on him — 5b first, 6b building, 7b intense
        new("finish.oral.him", "oral", Other, false, "In Mouth Swallow",
            ["In Mouth Swallow", "On Tits", "Pull-out"],
            ["5b", "6b", "7b"], "69 (Mutual Oral)"),
        new("finish.oral.him.comply", "oral", Other, true, "On Face",
            ["On Face", "In Mouth No Swallow", "Pearl Necklace"],
            ["5b", "6b", "7b"], "69 (Mutual Oral)"),
        new("finish.oral.her", "oral", Wife, false, "His Mouth",
            ["His Mouth", "On His Face"],
            ["5a", "6a", "7a"], "Face-Sitting", HerRegister: "Welcoming", PleasureType: "clitoral"),

        // penetrative — 8b first entry through 8g sustained
        new("finish.penetrative", "penetrative", Other, false, "Creampie",
            ["Creampie", "Pull-out", "On Pussy", "On Back", "On Stomach"],
            ["8b", "8c", "8d", "8e", "8f", "8g"], "Missionary"),
        // A penetrative comply finish cannot land on her face: On Face does not host `penetrative` (it needs a
        // withdrawal/reposition, which S3's reposition beat models — C.3's per-location table). The submission-flavoured
        // landing available from the act itself is On Ass, which is the comply set's primary.
        new("finish.penetrative.comply", "penetrative", Other, true, "On Ass",
            ["On Ass", "On Tits", "Pull-out"],
            ["8b", "8c", "8d", "8e", "8f", "8g"], "Missionary"),
        new("finish.penetrative.her", "penetrative", Wife, false, "Inside Her",
            ["Inside Her"],
            ["8b", "8c", "8d", "8e", "8f", "8g"], "Missionary", HerRegister: "Welcoming", PleasureType: "vaginal"),
    ];

    /// <summary>The content-tier → memory-intensity value. Rank-preserving, one place (§B.1.2's bandValue).</summary>
    internal static decimal BandValueForTier(int tier) => tier switch
    {
        1 => 20m,
        2 => 35m,
        3 => 50m,
        4 => 70m,
        5 => 85m,
        _ => throw new InvalidOperationException($"finish option tier {tier} is outside 1..5."),
    };

    /// <summary>The option for a key in a class, or null when the class has no such option.</summary>
    internal static FinishOption? Find(FinishOptionClass optionClass, string key)
    {
        foreach (var option in Options)
        {
            if (option.Class == optionClass && string.Equals(option.Key, key, StringComparison.Ordinal))
            {
                return option;
            }
        }

        return null;
    }

    /// <summary>The option for a key in a class; a missing key is a generator error naming both (never a silent skip).</summary>
    internal static FinishOption Require(FinishOptionClass optionClass, string key)
        => Find(optionClass, key)
           ?? throw new InvalidOperationException(
               $"FinishOptionMetadata has no {optionClass} option '{key}'; the legacy row and the authored metadata disagree.");

    /// <summary>Every option of one class, in authored order.</summary>
    internal static IReadOnlyList<FinishOption> InClass(FinishOptionClass optionClass)
    {
        var result = new List<FinishOption>();
        foreach (var option in Options)
        {
            if (option.Class == optionClass)
            {
                result.Add(option);
            }
        }

        return result;
    }

    /// <summary>
    /// The invariants the whole unified model rests on, asserted at conversion time so a bad edit cannot reach the pack:
    /// unique keys per class, no key in two classes, every act known, every requirement known, every tier in 1..5, no
    /// option both submission-flavoured and reachable in the will tier, and every family's admitted set legal for its act.
    /// </summary>
    internal static void Validate()
    {
        var seen = new Dictionary<(FinishOptionClass, string), FinishOption>();
        foreach (var option in Options)
        {
            if (!seen.TryAdd((option.Class, option.Key), option))
            {
                throw new InvalidOperationException($"FinishOptionMetadata has duplicate option '{option.Key}'.");
            }

            if (option.Acts.Count == 0)
            {
                throw new InvalidOperationException($"finish option '{option.Key}' hosts no act.");
            }

            foreach (var act in option.Acts)
            {
                if (!ActFamilies.Contains(act, StringComparer.Ordinal))
                {
                    throw new InvalidOperationException($"finish option '{option.Key}' hosts unknown act '{act}'.");
                }
            }

            if (option.Requirement is not null && !KnownRequirements.Contains(option.Requirement, StringComparer.Ordinal))
            {
                throw new InvalidOperationException(
                    $"finish option '{option.Key}' has unknown requirement '{option.Requirement}'.");
            }

            if (option.Tier is < 1 or > 5)
            {
                throw new InvalidOperationException($"finish option '{option.Key}' has tier {option.Tier} outside 1..5.");
            }

            if (option.AliasOf is not null
                && !FinishLocationOptions.Any(o => string.Equals(o.Key, option.AliasOf, StringComparison.Ordinal)))
            {
                throw new InvalidOperationException(
                    $"finish option '{option.Key}' is an alias of unknown location '{option.AliasOf}'.");
            }
        }

        // A key may appear in two classes only when the classes are disjoint vocabularies, which they are by design:
        // his 16, her 6 and the 25 positions share no name. Assert it, because a collision would make `place` ambiguous.
        var byKey = new Dictionary<string, FinishOption>(StringComparer.Ordinal);
        foreach (var option in Options)
        {
            if (!byKey.TryAdd(option.Key, option))
            {
                throw new InvalidOperationException(
                    $"finish option '{option.Key}' appears in two vocabularies; place would be ambiguous.");
            }
        }

        var familyIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var family in Families)
        {
            if (!familyIds.Add(family.Id))
            {
                throw new InvalidOperationException($"duplicate finish family '{family.Id}'.");
            }

            if (!ActFamilies.Contains(family.Act, StringComparer.Ordinal))
            {
                throw new InvalidOperationException($"finish family '{family.Id}' has unknown act '{family.Act}'.");
            }

            if (!string.Equals(family.Finisher, Other, StringComparison.Ordinal)
                && !string.Equals(family.Finisher, Wife, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"finish family '{family.Id}' has unknown finisher '{family.Finisher}'.");
            }

            if (family.Comply && !string.Equals(family.Finisher, Other, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"finish family '{family.Id}' is a comply twin but is not a his-direction family: submission is "
                    + "something done to her by permission, so her own climax never carries the flag (C.2).");
            }

            var optionClass = string.Equals(family.Finisher, Wife, StringComparison.Ordinal)
                ? FinishOptionClass.HerFinishLocation
                : FinishOptionClass.FinishLocation;

            if (family.Options.Count == 0)
            {
                throw new InvalidOperationException($"finish family '{family.Id}' admits no location.");
            }

            if (!string.Equals(family.Options[0], family.Primary, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"finish family '{family.Id}' lists '{family.Primary}' as its primary but does not name it first.");
            }

            if (family.ActCodes.Count == 0)
            {
                throw new InvalidOperationException($"finish family '{family.Id}' has no act evidence codes.");
            }

            var position = Require(FinishOptionClass.Position, family.Position);
            if (!position.Acts.Contains(family.Act, StringComparer.Ordinal))
            {
                throw new InvalidOperationException(
                    $"finish family '{family.Id}' writes position '{position.Key}', which cannot host act "
                    + $"'{family.Act}' - a finish whose position the act cannot reach is a generator error (C.5.1).");
            }

            foreach (var key in family.Options)
            {
                var option = Require(optionClass, key);
                if (!option.Acts.Contains(family.Act, StringComparer.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"finish family '{family.Id}' admits '{key}', which cannot host act '{family.Act}'.");
                }

                if (option.Requirement is not null && option.Requirement.StartsWith("needs-act:", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"finish family '{family.Id}' admits '{key}', which is unreachable until its act exists "
                        + $"({option.Requirement}); no variant may name it (decision 7).");
                }

                // Decision 24: a submission-flavoured option is offered in the comply tier and NEVER the will tier.
                if (!family.Comply && option.SubmissionFlavoured)
                {
                    throw new InvalidOperationException(
                        $"finish family '{family.Id}' is a will-tier storylet but admits the submission-flavoured "
                        + $"option '{key}'; it belongs to the family's comply twin.");
                }
            }
        }
    }

    /// <summary>Every distinct act-evidence code a family needs, so a missing ladder rung is one place to look.</summary>
    internal static IReadOnlyList<string> AllActCodes()
    {
        var codes = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var family in Families)
        {
            foreach (var code in family.ActCodes)
            {
                codes.Add(code);
            }
        }

        return codes.ToList();
    }
}
