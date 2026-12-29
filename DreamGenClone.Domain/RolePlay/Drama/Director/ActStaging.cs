using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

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

    /// <summary>The place's undress cap, from its authored limit (<c>none</c>/<c>partial</c>/<c>full</c>).</summary>
    public static int CapOf(string undressLimit) => undressLimit switch
    {
        "none" => 0,
        "partial" => 2,
        "full" => 3,
        _ => throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"ActStaging: unknown undress limit '{undressLimit}'. The place affordance is authored as none, partial or "
            + "full; a different value is a configuration error, not a default."),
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
        string? registerKind,
        CharacterWardrobe? him = null,
        CharacterWardrobe? her = null,
        string? entryId = null,
        CoverZone? facadeCoverZone = null)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        if (placeSurfaces is not { Count: > 0 } surfaces)
        {
            return null;
        }

        var reading = ActExposure.For(storylet, entryId ?? "(act)");
        if (reading is null || reading.Tier == ExposureTier.None)
        {
            return null;
        }

        var code = ActRungs.CodeOf(storylet);

        // FINISH/UNDRESS GAP (2026-12-03, session b820505c step 21): the undress act is the one warm-up that changes
        // the wardrobe, and it had no staging line and no declared transition — the page taking her lace off was then a
        // wardrobe regression. It gets an explicit staging and a removal assertion for every garment still on her.
        // Slice 2: the exposure is the act's authored metadata; the place gate is the selector's job, never a clamp here.
        if (string.Equals(code, "2b", StringComparison.Ordinal))
        {
            var undress = StagingGarments.ForUndress(him, her);
            return new StagingChoice(
                "Standing",
                "her",
                "standing, undressing for him",
                "undressed",
                "She undresses for him: the garment comes off and she does not cover herself after.",
                undress,
                StagingGarments.Clause(undress),
                // D-380: the special 2b branch returns early; it must still carry the act's own contact naming, or the
                // clause falls to the generic organ list the undress never uses.
                ContactNaming(code));
        }

        var family = FamilyOf(storylet);
        if (family is null)
        {
            return null;
        }

        // D-293 (2026-12-10, session b7ed8b7b step 18): when a position names the CODES it is honest for, the family
        // alone is not enough. The oral family is three different contacts (5a him on her, 5b her on him, 6a mutual);
        // staging 6a in a one-way position was a contract contradiction the writer could not satisfy.
        // D-594: 3a's mechanics require sitting or kneeling at his hip, so family-wide positions cannot stage it.
        var standingFacadeCover = facadeCoverZone is not null
            && !facadeCoverZone.Covers.Contains("whole-body", StringComparer.Ordinal)
            && facadeCoverZone.Covers.Contains("standing-grope", StringComparer.Ordinal);
        var candidates = FrameBands.Positions
            .Where(rule => rule.HostedActs.Contains(family, StringComparer.Ordinal)
                && FrameBands.HasAny(surfaces, rule.Surfaces)
                && (rule.HostedCodes is null
                    || (code is not null && rule.HostedCodes.Contains(code, StringComparer.Ordinal)))
                && (!string.Equals(code, "3a", StringComparison.Ordinal)
                    || rule.HostedCodes?.Contains("3a", StringComparer.Ordinal) == true)
                && (!string.Equals(rule.Key, "Standing Close", StringComparison.Ordinal)
                    || standingFacadeCover))
            .ToList();
        if (candidates.Count == 0)
        {
            return null;
        }

        // D-192 (operator, 2026-12-05, session abb4649d step 25): the act's IDENTITY names the position. The lap act
        // must be a lap (Seated Lap / Cowgirl), not "on her back beneath him" - the writer was told to ride him in his
        // lap and then told the staging was on her back, so the two clauses contradicted. The act's own id carries the
        // word; derive the position from it before falling back to the register/order.
        //
        // D-243 (2026-12-08, session 2f921cd8 step 10): the same defect where the ID does not carry the word but the
        // act's own MECHANICS do. `act.grind.her` says "keeping her over him; she is over him" in its body, and the
        // fallback staged it "on her back beneath him" - the writer followed the act (her on top) and the verifier
        // failed the staging; the repair then oscillated between the two contradictory clauses for three attempts.
        // When the act's body says she is over him, the top positions are the honest staging.
        var overHim = storylet.Mechanics?.Body?.Contains("over him", StringComparison.OrdinalIgnoreCase) == true;
        // D-250 (2026-12-08, session 090d789d step 10): the same rule for the STANDING acts. `act.grind.through-cloth`
        // says "his hands on her hips, holding her in to him ... her hips pushed into his" - a standing clothed grind -
        // and the fallback staged it "on her back beneath him ... the fall onto the bed" in a facade scene whose mustNot
        // forbids leaving the shared space. The writer resolved the contradiction by finding a bed in the potting shed.
        var standing = storylet.Mechanics?.Body?.Contains("pushed into his", StringComparison.OrdinalIgnoreCase) == true;
        // D-285 (2026-12-09, session a3290526 step 9): the manual act's body names a SECOND position ("on her back or
        // braced against him"). The chooser only saw the first, staged her on her back, and the writer's bench version
        // (she sits braced, he kneels in front) then failed the hard Staged: clause for three attempts. When the body
        // names the braced variant and the place has a bench, that is the act's own position.
        var braced = storylet.Mechanics?.Body?.Contains("braced against him", StringComparison.OrdinalIgnoreCase) == true;
        var position = ChooseForFacadeCover(candidates, facadeCoverZone);
        if (position is null)
        {
            position = ChooseForAct(candidates, entryId, code, registerKind, overHim, standing, braced);
        }

        // D-577 (2026-12-26): the other-initiated grind is his act ("he grinds her", "he moves first"). The Cowboy
        // position's default control ("She sets the rhythm") is the base/wife-initiated staging; the storylet's
        // initiator and content own the active actor. The other-initiated grind is staged with him controlling it.
        var control = IsOtherInitiatedGrind(storylet) ? "him" : position.Control;
        var exposure = ActExposure.TierName(reading.Tier);
        var step = StepFor(code, family, exposure, undressLimit);

        // Q5/A3 (2026-12-03): the exposure stays the act code's; the wardrobe supplies the transition that reaches it,
        // declared as facts committed with the step. Nothing recorded asserts nothing (D-135 rule 7).
        var desired = exposure switch
        {
            "cloth" => ContactExposure.Cloth,
            "freed" => ContactExposure.Freed,
            "bare" => ContactExposure.Bare,
            "undressed" => ContactExposure.Undressed,
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"ActStaging: unknown exposure '{exposure}'."),
        };
        var garments = StagingGarments.For(desired, WardrobeExposure.Of(him, her), him, her);

        return new StagingChoice(
            position.Key,
            control,
            position.Hint,
            exposure,
            step,
            garments,
            StagingGarments.Clause(garments),
            ContactNaming(code));
    }

    /// <summary>
    /// One staging line for the act's contract: where the bodies are, who drives, what is between them, and the one
    /// escalation the beat may show. It never restates the act's contact — the act's own mechanics do that — so the two
    /// cannot disagree about what is happening, only about where and how dressed.
    /// </summary>
    public static string Clause(StagingChoice choice, bool continuesInStaging = false)
        => string.Join(' ', Clauses(choice, continuesInStaging));

    /// <summary>The move-into-staging instruction, when the previous page did not already put them there.</summary>
    public const string StagingEntryClause =
        "Get them into it from where the previous page left them: show the small move that takes them there (the "
        + "turn, the step, the push) before the act - do not open already in this staging.";

    /// <summary>
    /// D-505 (session cfaf5d9f step 5): the pair are already in this staging from the previous page. The act continues
    /// in it; asking for the move that reaches it contradicts the Continue: clause and made the writer replay the page.
    /// </summary>
    public const string StagingContinuationClause =
        "They are already in this staging from the previous page: continue in it and do not replay the move that took "
        + "them there.";

    /// <summary>
    /// D-601 (session 227283c1): the cover beat already placed the pair at this cover zone. The act begins directly at
    /// that cover without moving them to another spot or replaying getting into cover.
    /// </summary>
    public const string FacadeCoverContinuationClause =
        "They are already in position at the cover from the previous beat: stay there and begin the contact without "
        + "moving them to another spot or replaying getting into cover.";

    /// <summary>
    /// The staging as SEPARATE must-include clauses, one instruction per clause (2026-12-08, session <c>a68df937</c>
    /// step 16). The verifier promotes a missed clause that quotes "Staged:" to the HARD <c>Staging</c> class; when the
    /// whole staging (position + the way into it + control + exposure + the body naming + the stay) was one clause, a
    /// model that found only the body naming missing quoted the whole clause and the act was refused after three
    /// repairs even though it had staged the position. The short POSITION clause is the one the hard class judges; the
    /// transition, the control, the body naming and the stay are ordinary, repairable must-includes. <see cref="Clause"/>
    /// keeps the joined form for callers that print it as one line.
    /// </summary>
    public static IReadOnlyList<string> Clauses(
        StagingChoice choice,
        bool continuesInStaging = false,
        bool continuesAtFacadeCover = false)
    {
        ArgumentNullException.ThrowIfNull(choice);

        var transitionClause = continuesInStaging
            ? StagingContinuationClause
            : continuesAtFacadeCover
                ? FacadeCoverContinuationClause
                : StagingEntryClause;
        var clauses = new List<string>(8)
        {
            "Staged: " + choice.Hint + ".",
            transitionClause,
            ControlClause(choice.Control),
            ExposureClauses[choice.Exposure],
        };

        if (choice.Step is { Length: > 0 })
        {
            clauses.Add(choice.Step);
        }

        if (choice.GarmentClause is { Length: > 0 })
        {
            clauses.Add(choice.GarmentClause);
        }

        // 2026-12-02 (the b27823f8 read): "the drag of her" is not the act. At skin contact the contract names the
        // bodies, in the pack's own words, or the page reads as rubbing between vague shapes.
        //
        // D-179 (2026-12-04, session c8bc01b4 step 18): the negative examples are GONE. The clause listed "a drag, a seam
        // or a length of him" and the writer echoed the last one back ("her palm round the long heat of him" / "the length
        // of him") on every attempt — a long anti-example is copied as readily as a positive one, the same echo the
        // contract's other clauses already measured. What remains is the positive rule: name the bodies, in their words.
        if (choice.Exposure is "bare" or "undressed")
        {
            // D-285 (2026-12-09, session a3290526 step 9): the generic list ("his cock, her pussy, the hand, the mouth")
            // names organs that are NOT in a manual act, and the writer answered "his fingers found her" - the act was
            // refused on the body's word three times. The act's own family decides what is touching what; a caller that
            // did not derive it (a fixture) keeps the generic list.
            clauses.Add(choice.ContactNaming is { Length: > 0 } naming
                ? "Name what is touching what, in the body's own words: " + naming + "."
                : "Name what is touching what: his cock, her pussy, the hand, the mouth — the body's own word for it.");
        }

        clauses.Add("Stay in that staging for the beat.");
        return clauses;
    }

    /// <summary>
    /// D-285 (2026-12-09): the body's own words for the act's contact, from its own intimacy code. The clause exists to
    /// stop "the drag of her" readings; a list that names his cock in a fingering act invites the wrong picture instead.
    /// </summary>
    internal static string? ContactNaming(string? code) => code switch
    {
        // D-380 (2026-12-14, session b1ed44a5 step 13): the 2x family fell to the generic list ("his cock, her pussy,
        // the hand, the mouth"), which names organs the undress/bare-skin/breast acts do not put in the scene. Each
        // act's own contact decides its words, as D-285 does for the manual/mouth acts.
        "2a" => "his hands, her bare skin",
        "2b" => "her hand, his cock, her breasts, her bare skin",
        "2d" => "his hands and his mouth, her breasts",
        "3a" => "her hand and her fingers, his cock",
        "3b" => "his hand and his fingers, her pussy, her clit",
        "3c" => "his hand and her hand, his cock and her pussy",
        "5a" => "his mouth and his tongue, her pussy, her clit",
        "5b" => "her mouth, his cock",
        "6a" => "his mouth and her mouth, his cock and her pussy",
        "1g" => "his cock and her pussy, through the cloth",
        "2e" or "4c" => "his cock against her pussy, bare skin",
        // D-492 (session 933d9c50 step 27, 2026-12-19): the pack's system prompt already names the body's words as
        // "his cock, her pussy/cunt", but the penetrative clause offered only "her pussy"; the writer used "cunt" and
        // the verifier failed the clause on the synonym for three attempts. Offer both words the prompt allows.
        _ when code is { Length: >= 2 } && code[0] >= '6' && code[0] <= '8' => "his cock, her pussy/cunt",
        _ => null,
    };

    /// <summary>D-577 (2026-12-26): the other-initiated grind is the other man's act; the base/position control is the
    /// wife's. The storylet's initiator and its authored act words decide, so the other-initiated grind is his.</summary>
    private static bool IsOtherInitiatedGrind(Storylet storylet)
        => string.Equals(storylet.Initiator?.Role, "other", StringComparison.Ordinal)
            && storylet.BetrayalWhat?.StartsWith("grinding", StringComparison.OrdinalIgnoreCase) == true;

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

    /// <summary>
    /// D-192: the act's id names the position when it does. `act.penetrative.lap` -> a lap; `...cowgirl`/`...riding` ->
    /// the riding positions; `...doggy`/`...behind` -> the rear-entry. Only when the act's id names nothing does the
    /// register/order fallback run, so the staging can never tell the writer to ride in his lap on her back.
    /// </summary>
    private static FrameBands.PositionRule ChooseForAct(
        IReadOnlyList<FrameBands.PositionRule> candidates,
        string? entryId,
        string? code,
        string? registerKind,
        bool overHim = false,
        bool standing = false,
        bool braced = false)
    {
        var id = string.IsNullOrWhiteSpace(entryId) ? (code ?? string.Empty) : entryId;
        var named = id switch
        {
            _ when id.Contains("lap", StringComparison.OrdinalIgnoreCase)
                => new[] { "Seated Lap", "Cradle", "Cowgirl" },
            _ when id.Contains("cowgirl", StringComparison.OrdinalIgnoreCase)
                || id.Contains("ride", StringComparison.OrdinalIgnoreCase)
                => new[] { "Cowgirl", "Reverse Cowgirl", "Amazon", "Seated Lap" },
            _ when id.Contains("doggy", StringComparison.OrdinalIgnoreCase) || id.Contains("behind", StringComparison.OrdinalIgnoreCase)
                => new[] { "Doggy Style", "Kneeling Behind", "Standing Rear Entry" },
            // D-427 (session 8adaf99c step 9, 2026-12-17): act.penetrative.prone is face-down; without this the fallback
            // staged it "on her back" (Missionary) while the act's own contract said "On her front, lying face down". The
            // writer followed the act and the verifier failed the contradictory Staged: clause.
            _ when id.Contains("prone", StringComparison.OrdinalIgnoreCase)
                => new[] { "Prone Bone", "Doggy Style", "Kneeling Behind" },
            // D-492 (session 933d9c50 step 27, 2026-12-19): act.penetrative.bent-over names bent over on her feet, him
            // behind her, but ChooseForAct had no mapping, so the fallback staged the base act Missionary ("on her back")
            // and the performative register Cowgirl ("astride him, facing him", "She sets the rhythm"). The writer
            // followed the act's own body and the verifier failed the contradictory Staged clause for three attempts.
            _ when id.Contains("bent-over", StringComparison.OrdinalIgnoreCase)
                || id.Contains("bent over", StringComparison.OrdinalIgnoreCase)
                => new[] { "Standing Rear Entry", "Over the Edge", "Standing", "Doggy Style" },
            _ when id.Contains("spoon", StringComparison.OrdinalIgnoreCase)
                => new[] { "Spooning" },
            _ when id.Contains("missionary", StringComparison.OrdinalIgnoreCase)
                => new[] { "Missionary" },
            _ when id.Contains("wall", StringComparison.OrdinalIgnoreCase)
                => new[] { "Against the Wall", "Standing" },
            // D-493 (app session 933d9c50 step 39, 2026-12-19): the remaining penetrative position ids were not in the
            // map, so the register fallback contradicted the acts: act.penetrative.standing (step 39) staged Cowgirl
            // ("astride him, facing him", "She sets the rhythm") against its "lifted against the wall, her feet off the
            // floor"; the same hole left act.penetrative.ride (her on top) falling to Missionary in non-performative
            // registers, act.penetrative.legs-up to Missionary/Cowgirl, and act.penetrative.pounding (a PACE, its body
            // says "in any position except her on top") to Cowgirl. Each now maps to the positions its body names.
            _ when id.Contains("standing", StringComparison.OrdinalIgnoreCase)
                => new[] { "Suspended (Lifted)", "Against the Wall", "Standing" },
            _ when id.Contains("legs-up", StringComparison.OrdinalIgnoreCase)
                || id.Contains("legs up", StringComparison.OrdinalIgnoreCase)
                => new[] { "Butterfly (Legs Raised)", "Piledriver", "Missionary" },
            _ when id.Contains("pounding", StringComparison.OrdinalIgnoreCase)
                => new[] { "Doggy Style", "Against the Wall", "Standing", "Prone Bone", "Butterfly (Legs Raised)", "Missionary" },
            // D-527 (session f17bcda1 step 8, 2026-12-23): act.oral.her (5a) mechanics state she is on her back with
            // hips lifted to his mouth; stage On Her Back (Oral) unless the act explicitly places her over him.
            _ when (id.Contains("oral.her", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(code, "5a", StringComparison.Ordinal))
                && !overHim
                => new[] { "On Her Back (Oral)", "Face-Sitting" },
            _ => [],
        };
        foreach (var key in named)
        {
            var hit = candidates.FirstOrDefault(candidate => string.Equals(candidate.Key, key, StringComparison.Ordinal));
            if (hit is not null)
            {
                return hit;
            }
        }

        // D-243: the act's own body says she is over him; stage her over him. The id did not carry the word, and the
        // register/order fallback picked a position the act's mechanics contradict.
        if (overHim)
        {
            foreach (var key in new[] { "Cowgirl", "Seated Lap", "Chair Straddle", "Amazon", "Lotus", "Reverse Cowgirl" })
            {
                var hit = candidates.FirstOrDefault(candidate =>
                    string.Equals(candidate.Key, key, StringComparison.Ordinal));
                if (hit is not null)
                {
                    return hit;
                }
            }
        }

        // D-285: the act's body names the braced bench version ("on her back or braced against him"); stage the bench when
        // the place has one, instead of the bed version the act also allows.
        if (braced)
        {
            foreach (var key in new[] { "Seated Braced", "Seated Lap", "Chair Straddle", "Missionary" })
            {
                var hit = candidates.FirstOrDefault(candidate =>
                    string.Equals(candidate.Key, key, StringComparison.Ordinal));
                if (hit is not null)
                {
                    return hit;
                }
            }
        }

        // D-250: the act's body says the hips are pushed into his; stage it standing, where the shared space can host it.
        if (standing)
        {
            foreach (var key in new[] { "Standing", "Against the Wall", "Seated Lap", "Chair Straddle" })
            {
                var hit = candidates.FirstOrDefault(candidate =>
                    string.Equals(candidate.Key, key, StringComparison.Ordinal));
                if (hit is not null)
                {
                    return hit;
                }
            }
        }

        return Choose(candidates, registerKind);
    }

    private static readonly HashSet<string> LyingOrFloorPositions = new(StringComparer.Ordinal)
    {
        "Missionary",
        "Doggy Style",
        "Spooning",
        "Scissors",
        "Prone Bone",
        "Butterfly (Legs Raised)",
        "Piledriver",
        "On Her Back (Oral)",
        "Face-Sitting",
    };

    /// <summary>
    /// D-601: behind a partial facade cover (waist/chest/lap cover that does not hide whole-body), prefer a position
    /// consistent with that cover's posture instead of dropping the pair onto the floor or her back.
    /// </summary>
    private static FrameBands.PositionRule? ChooseForFacadeCover(
        IReadOnlyList<FrameBands.PositionRule> candidates,
        CoverZone? facadeCoverZone)
    {
        if (facadeCoverZone is null
            || facadeCoverZone.Covers.Contains("whole-body", StringComparer.Ordinal))
        {
            return null;
        }

        var upright = candidates
            .Where(candidate => !LyingOrFloorPositions.Contains(candidate.Key))
            .ToList();
        if (upright.Count == 0)
        {
            return null;
        }

        if (facadeCoverZone.Covers.Contains("standing-grope", StringComparer.Ordinal))
        {
            foreach (var key in new[] { "Standing Close", "Standing", "Against the Wall" })
            {
                var hit = upright.FirstOrDefault(candidate =>
                    string.Equals(candidate.Key, key, StringComparison.Ordinal));
                if (hit is not null)
                {
                    return hit;
                }
            }
        }

        if (facadeCoverZone.Covers.Contains("seated-act", StringComparer.Ordinal))
        {
            foreach (var key in new[] { "Seated Lap", "Chair Straddle", "Seated Braced", "At His Hip" })
            {
                var hit = upright.FirstOrDefault(candidate =>
                    string.Equals(candidate.Key, key, StringComparison.Ordinal));
                if (hit is not null)
                {
                    return hit;
                }
            }
        }

        return upright[0];
    }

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
    /// The one staging detail the act's own code adds beside its authored exposure tier. The tier itself comes only from
    /// <see cref="ActExposure"/>; this never changes it. The 1g clothed grind can free him only where the place's
    /// authored limit allows that staging detail.
    /// </summary>
    private static string? StepFor(string? code, string family, string exposure, string undressLimit)
    {
        if (string.Equals(code, "1g", StringComparison.Ordinal))
        {
            var cap = CapOf(undressLimit);
            return cap >= 1
                ? "He may free his cock in this beat — the trousers get too tight to bear — and the cloth between them "
                    + "stays hers."
                : "Nothing comes off in this place.";
        }

        return exposure == "bare" && string.Equals(family, "grinding", StringComparison.Ordinal)
            ? "Whatever is still on them elsewhere stays on; at the point of contact it is skin, and neither of them "
                + "gets inside the other."
            : null;
    }
}

/// <summary>One chosen staging: the position (with its phrase and who drives it) and the exposure at the contact.</summary>
public sealed record StagingChoice(
    string Position,
    string Control,
    string Hint,
    string Exposure,
    string? Step,
    IReadOnlyList<GarmentAssertion>? Garments = null,
    string? GarmentClause = null,
    /// <summary>
    /// D-285 (2026-12-09): the body's own words for THIS act's contact (his fingers and her pussy for 3b, his cock and
    /// her pussy for penetration, ...). Null for a caller that did not derive it (a fixture), which keeps the generic
    /// list the clause has always printed.
    /// </summary>
    string? ContactNaming = null);
