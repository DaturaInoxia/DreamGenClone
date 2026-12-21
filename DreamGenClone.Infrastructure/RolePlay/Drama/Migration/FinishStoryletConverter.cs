using System.Text;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S1 (FINISH-SYSTEM-DESIGN C.2/C.3, decisions 22-24): the twelve finish storylets — the eight <c>will</c> bases and the
/// four <c>comply</c> twins — generated from <see cref="FinishOptionMetadata"/>.
/// <para>
/// <b>One willingness surface.</b> Every storylet's precondition is the SAME three-tier evaluation (A.8.2): the willing
/// base prefix (A.7), the family's act evidence, and its tier's own terms. There is no register variant and no band
/// predicate: the register is descriptive metadata and the tier is the gate. The comply twins are the only place a
/// submission-flavoured option is offered, and they are the only place the assertiveness margin and the
/// <c>selfRegard &gt;= 40</c> floor appear — the engine's reversal of the legacy "low self-regard gets the used
/// repertoire" correlation.
/// </para>
/// <para>
/// <b>Location availability in CEL.</b> The storylet writes ONE primary <c>place</c> (the design's "collapse to one per act
/// family, location chosen at render from the available set"), the precondition carries the PRIMARY's hard requirement
/// expanded (§C.3 — e.g. <c>agent(other).sex.ejaculationIntensity &gt;= 30</c> for a facial comply twin), and the contract
/// names the admitted set with one must-not clause per forbidden option of the same class. A location whose metadata
/// requirement is <c>needs-act:*</c> is refused at generation, so no storylet can name <c>In Ass</c>/<c>On Feet</c> before
/// S3 authors their acts (decision 7).
/// </para>
/// </summary>
public static class FinishStoryletConverter
{
    /// <summary>The tag the whole family shares, so its cooldown is family-wide (a second finish is possible, not consecutive).</summary>
    internal const string FinishTag = "finish";

    // ── The three-tier constants (FINISH-SYSTEM-DESIGN A.8.2): one place, so the gate, the panel and the tests cannot
    //    drift apart. ──────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Comply requires his assertiveness over hers BY THIS MARGIN — "she allows it when he leads".</summary>
    internal const decimal ComplyAssertivenessMargin = 15m;

    internal const decimal WillArousalFloor = 50m;
    internal const decimal WillThrillFloor = 25m;
    internal const decimal ComplyArousalFloor = 40m;
    internal const decimal ComplyThrillFloor = 35m;

    /// <summary>Destroyed self-regard refuses (decision 24, A.7's gate): submission is not reached by emptying her out.</summary>
    internal const decimal ComplySelfRegardFloor = 40m;

    /// <summary>Her finish needs her not to be flooded (A.5's gate, the value the her-finish variants use).</summary>
    internal const decimal HerOversensitivityCeiling = 55m;

    /// <summary>An anorgasmic character is not written to climax (A.5).</summary>
    internal const decimal HerOrgasmicCapacityFloor = 20m;

    // ── D-136a (2026-11-29): HIS STATE IN THE FINISH FAMILY ──────────────────────────────────────────────────────
    // The finish family's own gate has always read HER arousal/thrill. The man's readiness (FINISH-SYSTEM-DESIGN A.4)
    // was designed but never wired: until D-136a no finish precondition read his arousal, and no finish effect moved it.

    /// <summary>
    /// FINISH-SYSTEM-DESIGN A.4's "his readiness": a high-stamina man needs more arousal to be at the edge, a low-stamina
    /// one needs less. It is a READ, not a stored dimension — arousal is the state, stamina is the body property.
    /// </summary>
    internal const string HisReadinessExpression =
        "agent(other).affect.arousal >= 45 + 0.35 * agent(other).sex.stamina";

    /// <summary>His arousal/tension on a finish of HIS (the release is the peak; the refractory is the fact/beats gate).</summary>
    internal const decimal HisFinishArousal = 4m;
    internal const decimal HisFinishTension = 2m;

    /// <summary>His arousal/tension on a finish of HERS (he is heated by it; he has not released).</summary>
    internal const decimal HerFinishHisArousal = 6m;
    internal const decimal HerFinishHisTension = 4m;

    /// <summary>The leadership floors the ladder's own willingness gate uses (LadderConverter's constants, verbatim).</summary>
    internal const string ResistanceLow = "0.40";
    internal const string ResistanceHigh = "0.80";

    /// <summary>
    /// The refractory, in BEATS: how long this man needs before his next finish (2026-11-21, recalibrated 2026-11-21
    /// night). It is derived from <c>agent(other).sex.recovery</c> so a high-recovery man still waits two beats (the
    /// measured default night finished at beats 18, 21 and 23 because recovery 100 gave a 1.0-beat gap) and a very-slow
    /// one waits a scene, and it is read with <c>beats_since</c> (committed steps), never with the clock. The values are
    /// the profile table the task reports; the expression is one place so the generator and the tests cannot drift.
    /// <para>
    /// The curve: recovery 100 -> 2.0, 85 -> 3.05, 70 -> 4.1, 50 -> 5.5, 25 -> 7.25, 5 -> 8.0 (floor 2, ceiling 8). The
    /// floor is the operator's ruling that no finish may follow another within two beats whatever the recovery; the
    /// ceiling keeps a very-slow man from being unable to finish twice in a night.
    /// </para>
    /// </summary>
    internal const string RefractoryBeatsExpression = "clamp(9 - 0.07 * agent(other).sex.recovery, 2, 8)";

    /// <summary>
    /// S1b (FINISH-SYSTEM-DESIGN §H.4, §H.7): the six intensity bands, as ONE table. A her variant writes the band label
    /// that belongs to the constant intensity it also writes, so the two args of one fact cannot disagree — the redundancy
    /// §H.7 accepts on purpose. H (S5) replaces the constant with the §H.3 expression; the band edges stay here so there
    /// is one source.
    /// </summary>
    internal static readonly IReadOnlyList<(decimal Upper, string Key)> HerTiers =
    [
        (15m, "faint"),
        (35m, "weak"),
        (55m, "normal"),
        (75m, "strong"),
        (90m, "eyes-rolled"),
        (100m, "overwhelm"),
    ];

    private const string Wife = FinishOptionMetadata.Wife;
    private const string Other = FinishOptionMetadata.Other;

    /// <summary>
    /// THE CHEATING GRADIENT (2026-11-23): one finish family's authored betrayal weight and act words. The weight is the
    /// same scale the ladder and the group/collection acts use: a bare grind 20, fingering 35, a handjob 40, oral 45 and
    /// intercourse 80. It drives the family's per-act resistance ceiling (a handjob finish is offered where intercourse is
    /// refused) and the commit-stage record, so a manual/oral finish is a lesser betrayal AND a complete scene.
    /// </summary>
    internal static (int Gravity, string What) BetrayalOf(FinishFamily family) => family.Id switch
    {
        "finish.grinding" or "finish.grinding.comply" => (20, "grinding against him"),
        "finish.grinding.her" => (20, "grinding against him"),
        "finish.manual.him" or "finish.manual.him.comply" => (40, "a handjob"),
        "finish.manual.her" => (35, "fingering"),
        "finish.oral.him" or "finish.oral.him.comply" => (45, "a blowjob"),
        "finish.oral.her" => (45, "his mouth on her"),
        "finish.penetrative" or "finish.penetrative.comply" or "finish.penetrative.her" => (80, "intercourse"),
        _ => throw new DramaConfigurationException(
            "DRAMA-SEED-001",
            $"FinishStoryletConverter: finish family '{family.Id}' has no authored betrayal weight. The cheating gradient "
            + "authors one for every act-bearing family; a missing weight is a conversion error, not a zero."),
    };

    /// <summary>
    /// True for the families whose finish ENDS the encounter as a complete scene: manual (a handjob or fingering) and oral
    /// (a mouth finish). Intercourse and grinding keep the old boundary behaviour; the operator's point is that the
    /// lesser acts must be able to stand as scenes of their own.
    /// </summary>
    internal static bool EndsSceneAtHandOrOral(FinishFamily family)
        => string.Equals(family.Act, "manual", StringComparison.Ordinal)
            || string.Equals(family.Act, "oral", StringComparison.Ordinal);

    private const string FinishHappensHis =
        "It ends, and where: the moment of his finish written plainly, no fade and no cut away.";

    private const string FinishHappensHer =
        "It ends, and where: the moment of her climax written plainly, and what it does to her, no fade and no cut away.";

    private const string WillClause =
        "She wants this: show her wanting it in her body and in what she says, so the page is a woman choosing.";

    private const string ComplyClause =
        "She does not choose this one; he leads and she allows it. Show her inside it: her arousal, her thrill and her "
        + "own yes in the room — the beat is a power exchange she is in, not something done to her.";

    private const string TransitionClause =
        "If the position they are in cannot put it there, reposition first and then let it end there.";

    private const string TransitionInstruction =
        "If current positioning does not allow the finish location, include an explicit repositioning beat before the "
        + "finish.";

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        FinishOptionMetadata.Validate();

        var entries = new List<ContentPackEntry>(FinishOptionMetadata.Families.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var family in FinishOptionMetadata.Families)
        {
            if (!seen.Add(family.Id))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"FinishStoryletConverter: two finish families share the id '{family.Id}'.");
            }

            entries.Add(Storylet(family));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Storylet(FinishFamily family)
    {
        var isHer = string.Equals(family.Finisher, Wife, StringComparison.Ordinal);
        var optionClass = isHer ? FinishOptionClass.HerFinishLocation : FinishOptionClass.FinishLocation;
        var primary = FinishOptionMetadata.Require(optionClass, family.Primary);
        var admitted = new List<FinishOption>(family.Options.Count);
        foreach (var key in family.Options)
        {
            var option = FinishOptionMetadata.Require(optionClass, key);
            if (!option.Acts.Contains(family.Act, StringComparer.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"FinishStoryletConverter: '{family.Id}' admits '{key}', which cannot host act '{family.Act}'.");
            }

            admitted.Add(option);
        }

        var bandValue = FinishOptionMetadata.BandValueForTier(primary.Tier);
        var betrayal = BetrayalOf(family);
        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention(
                "agent(wife).affect.arousal >= 10",
                "agent(wife).affect.arousal"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "agent(other).disposition.receptivity >= 0", true, 1),
            ],
            Preconditions: Preconditions(family, primary, betrayal.Gravity),
            Interest: Interest(family),
            Tags: [FinishTag, "agenda:intimacy"],
            Checks: [],
            Effects: Effects(family, primary, admitted, bandValue),
            Contract: Contract(family, primary, admitted),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(10, 25),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(3, 4),
            Cooldown: new StoryletCooldown(null, 0, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            Location: null,
            Relocation: null,
            ExclusivePair: true,
            // THE CHEATING GRADIENT: the family's weight and act words. A manual/oral finish is a lesser betrayal than
            // intercourse, records itself that way, and (below) is a complete scene rather than a step toward penetration.
            BetrayalGravity: betrayal.Gravity,
            BetrayalWhat: betrayal.What);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            family.Id,
            "Global",
            Title(family, primary),
            Description(family, primary, admitted),
            MigrationCommon.Source(new SourceItem("generated", "FINISH-SYSTEM-DESIGN.md", "C.2 " + family.Id)),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// The three-tier precondition (A.8.2): the willing base prefix, then the family's act evidence, then the tier's own
    /// terms, then the primary option's hard requirement. Every term is expanded from a constant or from the metadata, so
    /// no comparison is hand-written twice.
    /// </summary>
    internal static string Preconditions(FinishFamily family, FinishOption primary, int betrayalGravity)
    {
        var isHer = string.Equals(family.Finisher, Wife, StringComparison.Ordinal);
        var sb = new StringBuilder();

        // ---- the willing BASE (A.7), shared with the ladder: the same expression, the same constants.
        sb.Append("present(wife) and present(other) and together(wife, other)");

        // S1b (decision 10's consequence, AWARENESS-PROFILES-FIT section 2): the act must be UNOBSERVABLE - nobody in the
        // room can perceive either of them. That is not `alone`: a pair under cover in a crowd is unobservable, and a
        // concealed watcher keeps them observable. It is the predicate the concealment content exists to satisfy.
        sb.Append(" and unobservable(wife, other)");
        sb.Append(" and clamp(1 - (((agent(wife).disposition.boundaryFirmness / 100");
        sb.Append(" + agent(wife).disposition.conscience / 100) / 2) - ");
        sb.Append(ResistanceLow);
        sb.Append(") / (");
        sb.Append(ResistanceHigh);
        sb.Append(" - ");
        sb.Append(ResistanceLow);
        sb.Append("), 0, 1) > 0");

        // THE CHEATING GRADIENT (2026-11-23): the same weight the ladder and the group/collection acts carry, as this
        // family's own eligibility ceiling. A hand/mouth finish is offered where intercourse is refused: at resistance
        // 0.68, finish.manual.him (40, shuts at 0.71) and finish.oral.him (45, shuts at 0.69875) are eligible while
        // finish.penetrative (80, shuts at 0.62) is not - the per-ACT half of "she may allow a handjob and refuse sex".
        sb.Append(" and ");
        sb.Append(BetrayalGravity.EligibilityCeiling(betrayalGravity));

        // S1b (decision 24, §A.7): the refusal that starves the family is SESSION-scoped in S1 — one `boundary-asserted`
        // between the pair made every finish storylet ineligible for the rest of the night (measured: 2 runs, 5 and 10
        // extraction finishes, 0 storylet finishes). Decision 24 says "no boundary-asserted THIS SCENE", so the refusal
        // read is scene-scoped: world.scene.number is the derived identity (count(fact('scene-open'))), the boundary pass
        // stamps every refusal with the scene in force, and a refusal in a previous scene cannot poison this one.
        sb.Append(" and ");
        sb.Append(SceneBoundary.SceneScopedAbsence(
            SceneBoundary.BoundaryAssertedFactType, Wife, Other));
        sb.Append(" and ");
        sb.Append(SceneBoundary.SceneScopedAbsence(
            SceneBoundary.AdvanceRefusedFactType, Wife, Other));

        // ---- the act evidence: the family enumerates its OWN codes, read in the CURRENT scene (S1b follow-up: the
        // session-scoped form let a finish land after a separation closed the scene). The "reaching the deepest code
        // implies the earlier ones" shortcut is false once entry is state-based (S2), so every family lists its codes
        // (C.3).
        sb.Append(" and (");
        sb.Append(ActEvidence(family));
        sb.Append(')');

        // ---- the tier.
        if (family.Comply)
        {
            sb.Append(" and agent(other).disposition.assertiveness >= agent(wife).disposition.assertiveness + ");
            sb.Append(MigrationCommon.FormatDecimal(ComplyAssertivenessMargin));
            sb.Append(" and agent(wife).affect.arousal >= ");
            sb.Append(MigrationCommon.FormatDecimal(ComplyArousalFloor));
            sb.Append(" and agent(wife).affect.thrill >= ");
            sb.Append(MigrationCommon.FormatDecimal(ComplyThrillFloor));
            sb.Append(" and agent(wife).disposition.selfRegard >= ");
            sb.Append(MigrationCommon.FormatDecimal(ComplySelfRegardFloor));
        }
        else
        {
            sb.Append(" and agent(wife).affect.arousal >= ");
            sb.Append(MigrationCommon.FormatDecimal(WillArousalFloor));
            sb.Append(" and agent(wife).affect.thrill >= ");
            sb.Append(MigrationCommon.FormatDecimal(WillThrillFloor));
        }

        if (isHer)
        {
            sb.Append(" and agent(wife).affect.oversensitivity <= ");
            sb.Append(MigrationCommon.FormatDecimal(HerOversensitivityCeiling));
            sb.Append(" and agent(wife).sex.orgasmicCapacity >= ");
            sb.Append(MigrationCommon.FormatDecimal(HerOrgasmicCapacityFloor));
        }
        else
        {
            // D-136a (2026-11-29): HIS READINESS. No finish of his is offered unless his own arousal is at the edge for
            // his body (FINISH-SYSTEM-DESIGN A.4). This is the read the act family's `add(agent(other).affect.arousal, n)`
            // writes arm: before D-136a his arousal had no writer after genesis, so the predicate would have been dead.
            sb.Append(" and ");
            sb.Append(HisReadinessExpression);

            // THE REFRACTORY (2026-11-21, the every-rung climax defect). A man who has just finished needs a recovery
            // before the finish family may write his next one; the number of BEATS is his own sex.recovery, not a
            // duration. `beats_since` is the non-temporal twin of `since` (one committed step = one beat), so the
            // expression reads committed facts and never the clock. The design's minutes formula was rejected by the
            // operator ("a 30-minute encounter is 30 minutes however many beats it takes").
            //
            //   0.07 * recovery over a base of 9, clamped to [2, 8]: recovery 100 -> 2.0 beats, 85 -> 3.05,
            //   70 -> 4.1, 50 -> 5.5, 25 -> 7.25, 5 -> 8.0. The floor is absolute: no finish may follow another
            //   within two beats, whatever the recovery (the measured night had finishes at 18, 21 and 23 on the old
            //   1-beat floor). A very-slow man waits most of a scene but can still finish twice in a night.
            sb.Append(" and (count(fact('finish', {a: other})) == 0 or ");
            sb.Append("beats_since(fact('finish', {a: other}), none: 9999) >= ");
            sb.Append(RefractoryBeatsExpression);
            sb.Append(')');
        }

        // ---- the primary location's hard requirement, expanded (C.3's per-location table, authored in metadata).
        switch (primary.Requirement)
        {
            case null:
                break;
            case "ejaculationIntensity>=30":
                sb.Append(" and agent(other).sex.ejaculationIntensity >= 30");
                break;
            case "penetration":
            case "oral":
            case "manual":
            case "grinding":
                // The act evidence above already establishes the act; the requirement is named on the option so the
                // metadata is complete, not because it needs a second test.
                break;
            default:
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"FinishStoryletConverter: primary option '{primary.Key}' has requirement '{primary.Requirement}', "
                    + "which no S1 family can expand.");
        }

        return sb.ToString();
    }

    /// <summary>
    /// S1b follow-up: the act evidence is <b>scene-scoped</b>. The S1 expression was session-wide
    /// (<c>exists(fact('intimacy-step', {a: wife, b: other, code: '1c'}))</c>), so after a separation closed the scene at
    /// an intimacy beat and the pair reunited with only a move, the family still admitted the finish and the beat landed
    /// with <c>scene: 0</c> (the measured 2026-11-20 gap, run 33c beats 26/28/33). "She has been intimate with him" is a
    /// session fact; the finish gate needs "THIS scene has intimacy", which is exactly
    /// <c>world.scene.number</c> — the same derived identity the boundary stamps and the refusal read already use
    /// (S1b-6), so the writer's stamp and this read cannot drift.
    /// </summary>
    private static string ActEvidence(FinishFamily family)
    {
        var terms = new List<string>(family.ActCodes.Count);
        foreach (var code in family.ActCodes)
        {
            terms.Add(
                $"exists(fact('intimacy-step', {{a: wife, b: other, code: '{code}', scene: world.scene.number}}))");
        }

        return string.Join(" or ", terms);
    }

    private static string Interest(FinishFamily family)
    {
        var isHer = string.Equals(family.Finisher, Wife, StringComparison.Ordinal);
        var since = isHer ? "fact('finish', {a: wife})" : "fact('finish', {a: other})";
        var sb = new StringBuilder();
        sb.Append("clamp(8");
        sb.Append(" + 18 * (agent(wife).affect.arousal / 100)");
        sb.Append(" + 8 * (location(wife).privacy / 100)");
        sb.Append(" + 10 * (agent(wife).sex.libido / 100)");
        // The scene term (iteration 11, 2026-11-20): once a scene is open the finish family is part of the same
        // escalation the ladder now dominates, and its interest scales with the open scene as the ladder's does. The
        // weight is smaller than the ladder's 24 because a finish is a rarer, terminal beat; the term is additive
        // inside the existing 80 cap and vanishes when the scene closes.
        sb.Append(" + 12 * clamp(count(fact('scene-open', {})) - count(fact('scene-close', {})), 0, 1)");
        sb.Append($" + 12 * clamp(since({since}, none: 9999) / 45, 0, 1)");
        if (isHer)
        {
            // Her finish is louder once she has come before in the session and quieter while she is flooded; the second
            // term is A.5's state read, and it is the same number the precondition gates on.
            sb.Append(" + 6 * clamp(count(fact('finish', {a: wife})) / 3, 0, 1)");
            sb.Append(" - 6 * (agent(wife).affect.oversensitivity / 100)");
        }
        else if (family.Comply)
        {
            // The comply twin is louder for a woman who does not feel in charge — what the margin is measuring.
            sb.Append(" + 8 * (1 - agent(wife).sex.sexualConfidence / 100)");
        }
        else
        {
            sb.Append(" + 10 * (1 - agent(other).sex.stamina / 100)");
        }

        sb.Append(", 0, 80)");
        return sb.ToString();
    }

    /// <summary>
    /// The effects: the ONE event fact (A.3 — no alias, no second event type) plus the two memory dimensions (decision 17).
    /// The finish fact's own effects are empty, so the state moves here; the memory write is a constant per variant
    /// (CEL has no aggregate over facts, so a variant cannot read a past finish's intensity).
    /// </summary>
    internal static IReadOnlyList<string> Effects(
        FinishFamily family,
        FinishOption primary,
        IReadOnlyList<FinishOption> admitted,
        decimal bandValue)
    {
        var isHer = string.Equals(family.Finisher, Wife, StringComparison.Ordinal);
        var finisher = isHer ? Wife : Other;
        var partner = isHer ? Other : Wife;

        var args = new List<string>
        {
            $"a: {finisher}",
            $"b: {partner}",
            $"place: {PlaceExpression(family, primary, admitted)}",
            $"act: '{family.Act}'",
            $"position: '{family.Position}'",
            $"willingness: '{(family.Comply ? "comply" : "will")}'",
        };

        if (isHer)
        {
            if (family.HerRegister is not null)
            {
                args.Add($"herRegister: '{family.HerRegister}'");
            }

            if (family.PleasureType is not null)
            {
                args.Add($"type: '{family.PleasureType}'");
            }

            // §H.7: every her variant writes all three of intensity, tier and type, so a her finish is readable as an
            // event without a band function (CEL has none). The pair is written from ONE constant, so it cannot disagree.
            args.Add($"intensity: {MigrationCommon.FormatDecimal(bandValue)}");
            args.Add($"tier: '{TierOf(bandValue)}'");
        }
        else
        {
            // The register is DESCRIPTIVE (decision 23): the tier a finish was admitted in decides how it reads — the
            // will tier is a finish she wanted and he asked his way into, the comply tier one he led.
            args.Add($"control: '{(family.Comply ? "Leads" : "Asks")}'");
            args.Add($"receptivity: '{(family.Comply ? "Accepting" : "Enthusiastic")}'");
            args.Add("volume: agent(other).sex.ejaculationIntensity");

            if (primary.Key.StartsWith("In Mouth", StringComparison.Ordinal))
            {
                args.Add($"swallow: '{(string.Equals(primary.Key, "In Mouth Swallow", StringComparison.Ordinal) ? "yes" : "no")}'");
            }
        }

        if (primary.FacialState is not null)
        {
            args.Add($"face: '{primary.FacialState}'");
        }

        var band = MigrationCommon.FormatDecimal(bandValue);
        var dyad = $"dyad({finisher}, {partner}).peakFinishIntensity";

        return
        [
            $"fact('finish', {{{string.Join(", ", args)}}}, channel: 'Public')",
            $"set(agent({finisher}).memory.lastFinishIntensity, {band})",
            $"set({dyad}, max({dyad}, {band}))",
            // D-136a (2026-11-29): the man is a live state channel on a finish too. On his own finish the release is
            // the peak; on hers he is heated by it and has not released. Both writes target `other`, the bound male role.
            $"add(agent({Other}).affect.arousal, {MigrationCommon.FormatDecimal(isHer ? HerFinishHisArousal : HisFinishArousal)})",
            $"add(agent({Other}).affect.tension, {MigrationCommon.FormatDecimal(isHer ? HerFinishHisTension : HisFinishTension)})",
        ];
    }

    /// <summary>
    /// The landing place the generated effect records (2026-11-21 night): a per-scene rotation through the beat's ADMITTED
    /// places, primary first. The first finish in a scene records the primary; a second finish by the same person records
    /// the first admitted alternative, a third the second, and so on. The expression reads only committed facts
    /// (<c>count(fact('finish', {a, scene: world.scene.number}))</c>) and no draw, so replay and the journal are
    /// unchanged: it is one more deterministic read of state.
    /// <para>
    /// This is the "if only one is admitted, allow the repeat but vary the location" half of the variation rule: when the
    /// selector must allow the same variant again, the place still moves. When several variants are admitted the
    /// selector excludes the repeat before this expression matters, so the rotation only ever fires on an admitted
    /// repeat.
    /// </para>
    /// </summary>
    internal static string PlaceExpression(
        FinishFamily family,
        FinishOption primary,
        IReadOnlyList<FinishOption> admitted)
    {
        var ordered = new List<string> { primary.Key };
        foreach (var option in admitted)
        {
            if (!string.Equals(option.Key, primary.Key, StringComparison.Ordinal))
            {
                ordered.Add(option.Key);
            }
        }

        if (ordered.Count == 1)
        {
            return "'" + ordered[0] + "'";
        }

        var finisher = string.Equals(family.Finisher, Wife, StringComparison.Ordinal) ? Wife : Other;
        var count = $"count(fact('finish', {{a: {finisher}, scene: world.scene.number}}))";

        // A right-nested conditional: index 0 -> primary, 1 -> first alternative, ... and the last admitted place is the
        // fallback, so a scene that outlives the list repeats the last place rather than an earlier one back to back.
        var expression = "'" + ordered[^1] + "'";
        for (var index = ordered.Count - 2; index >= 0; index--)
        {
            expression = $"({count} == {index} ? '{ordered[index]}' : {expression})";
        }

        return expression;
    }

    private static StoryletContract Contract(
        FinishFamily family,
        FinishOption primary,
        IReadOnlyList<FinishOption> admitted)
    {
        var isHer = string.Equals(family.Finisher, Wife, StringComparison.Ordinal);

        var mustInclude = new List<string>
        {
            isHer ? FinishHappensHer : FinishHappensHis,
            LocationClause(primary, admitted),
            family.Comply ? ComplyClause : WillClause,
            TransitionClause,
        };

        // THE CHEATING GRADIENT (2026-11-23): a hand or mouth finish is a COMPLETE scene. The clause is on the family's
        // contract (not on the boundary) so the writer cannot treat the lesser act as a prelude that has to become
        // intercourse; the boundary's sceneSatiety closes the encounter on the same step, and the escalation reservation
        // treats such a finish as the scene's ceiling.
        if (EndsSceneAtHandOrOral(family))
        {
            mustInclude.Add(BetrayalGravity.HandOralCompleteClause);
        }

        // Below the sex threshold the finish is still a lesser act, so the page must show her telling herself it is not
        // really cheating - the same clause the ladder's below-sex rungs and the collection acts carry. The commit pass
        // writes the self-justified fact on this beat, and this is the contract half that requires the prose to show it.
        if (BetrayalGravity.JustificationAvailable(BetrayalOf(family).Gravity))
        {
            mustInclude.Add(BetrayalGravity.JustificationClause);
        }

        // One must-not clause per option of the SAME class that this family does not admit. Same-class only: forbidding
        // a his-location on a her-finish beat (or the reverse) would police a different event than the one being written.
        var optionClass = isHer ? FinishOptionClass.HerFinishLocation : FinishOptionClass.FinishLocation;
        var admittedKeys = new HashSet<string>(admitted.Select(o => o.Key), StringComparer.Ordinal);
        var frame = isHer ? "climaxing" : "spilling";
        var mustNot = new List<string>();
        foreach (var option in FinishOptionMetadata.InClass(optionClass))
        {
            if (admittedKeys.Contains(option.Key))
            {
                continue;
            }

            mustNot.Add($"{frame} {option.Landing}");
        }

        mustNot.Add(ContractBuilder.ExclusivePairProhibition);

        return new StoryletContract(
            mustInclude,
            mustNot,
            "Stop when the finish is on the page and its aftermath has been shown for one beat.",
            [],
            MustIncludeByRung: null);
    }

    /// <summary>
    /// The admitted set as one sentence the writer can satisfy: the primary landing first, then the alternatives. The
    /// conditional repositioning instruction is a must-include of its OWN (D.2 part 4); it is deliberately not repeated
    /// inside this clause (S1 nit: the sentence appeared twice in every finish contract).
    /// </summary>
    private static string LocationClause(FinishOption primary, IReadOnlyList<FinishOption> admitted)
    {
        var alternatives = new List<string>();
        foreach (var option in admitted)
        {
            if (!string.Equals(option.Key, primary.Key, StringComparison.Ordinal))
            {
                alternatives.Add(option.Landing);
            }
        }

        var text = "It ends " + primary.Landing;
        if (alternatives.Count > 0)
        {
            text += "; it may instead end " + string.Join(", or ", alternatives);
        }

        return text + ".";
    }

    /// <summary>The §H.4 band label for an intensity constant; the band edges live in <see cref="HerTiers"/> only.</summary>
    internal static string TierOf(decimal intensity)
    {
        foreach (var band in HerTiers)
        {
            if (intensity <= band.Upper)
            {
                return band.Key;
            }
        }

        return HerTiers[^1].Key;
    }

    private static string Title(FinishFamily family, FinishOption primary)
    {
        var tier = family.Comply ? "he leads, she allows" : "she wants it";
        return $"Finish ({family.Act}): {tier} — {primary.Key}";
    }

    private static string Description(
        FinishFamily family,
        FinishOption primary,
        IReadOnlyList<FinishOption> admitted)
    {
        var isHer = string.Equals(family.Finisher, Wife, StringComparison.Ordinal);
        var who = isHer ? "her finish" : "his finish";
        var keys = string.Join(", ", admitted.Select(o => o.Key));
        return $"A {family.Act} finish — {who}, {(family.Comply ? "comply tier" : "will tier")}. "
               + $"Primary location: {primary.Key}. Admitted set: {keys}. "
               + $"Action evidence: {string.Join("/", family.ActCodes)}. "
               + "One finish per act family, and the location is chosen at render from the admitted "
               + "set (FINISH-SYSTEM-DESIGN C.2). "
               + TransitionInstruction;
    }
}
