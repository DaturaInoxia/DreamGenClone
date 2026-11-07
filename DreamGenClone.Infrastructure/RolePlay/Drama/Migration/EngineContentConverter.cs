using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-6 (D/G): the engine-wide catalog entries that no legacy table carries. CONTENT-S2 sections 3.9-3.11:
/// the single <c>verifier.default</c> policy, the three tempos, the Party timeframe, and the one <c>engine</c> entry.
/// These are pure values (no database read), so the converter is deterministic by construction; every value is
/// recorded with its source and the proposed ones carry a rationale in the description so the operator can review them
/// in the guided editor.
/// </summary>
public static class EngineContentConverter
{
    internal const string VerifierPolicyId = "verifier.default";
    internal const string EngineSettingsId = "engine";
    internal const string TimeframeId = "timeframe.the-party";

    // A-35: the channel tag names (the parser wraps them in angle brackets).
    private const string PublicTag = "public";
    private const string CovertTag = "covert";
    private const string PrivateTag = "private";

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();
        return Convert();
    }

    /// <summary>The deterministic entry set (exposed for the tests that assert the values directly).</summary>
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>
        {
            Verifier(),
            // Dwell is what the story clock advances for one beat, and it has to match how long a scene actually takes.
            // steady used to be 15-360 minutes and push 60-1080, so six beats consumed a sixteen-hour night and the
            // story ended at rung 2 having never reached the part of the envelope it was building toward.
            Tempo("tempo.linger", TempoMode.Scene, new WordRange(120, 250), "A short beat: a look, a touch, a line of dialogue."),
            Tempo("tempo.steady", TempoMode.Scene, new WordRange(200, 400), "A normal scene beat inside one location."),
            Tempo("tempo.push", TempoMode.Summary, new WordRange(150, 350), "A longer beat that moves the evening on: the room changes, the party thins."),
            Timeframe(),
            Engine(),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Verifier()
    {
        // OPERATOR DECISION (2026-11-06): the story must flow and a step must not stop the session. ARCHITECTURE-V2
        // section 13 recommended RejectStep for the load-bearing classes, but with `Disclosure` rejecting, the very
        // first beat of every session died: the prose writes what a character says, extraction reads it as a load-bearing
        // disclosure the plan never named, and the reconciler threw away a perfectly good step. Rejecting is now reserved
        // for the hard limits that must never pass - the content boundaries, the format contract, and a covert leak -
        // and everything else is accepted WITH A JOURNALED DEVIATION, which is §13's own treatment for style and tempo.
        // Nothing becomes silent: the deviation is written to the journal and the step plan, so the explanation is
        // always available (A-29's spirit: the engine records what happened, it does not hide it).
        var perClass = new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal)
        {
            ["Crossing"] = VerifierAction.AcceptWithDeviation,
            ["Disclosure"] = VerifierAction.AcceptWithDeviation,
            ["Perception"] = VerifierAction.AcceptWithDeviation,
            ["Commitment"] = VerifierAction.AcceptWithDeviation,
            ["Presence"] = VerifierAction.AcceptWithDeviation,
            ["Style"] = VerifierAction.AcceptWithDeviation,
            ["Tempo"] = VerifierAction.AcceptWithDeviation,
            ["Format"] = VerifierAction.RejectStep,
            ["Leak"] = VerifierAction.RejectStep,
            ["Boundary"] = VerifierAction.RejectStep,
        };

        var payload = new VerifierPolicy(
            MaxRepairs: 2,
            PerClass: perClass,
            // The absent-name check is off: it flags any mention of a character who is elsewhere, and an affair story
            // cannot be written without a wife mentioning her husband. It cannot distinguish "spoken about" from
            // "present", so it rejected legitimate prose. The override is the design's own knob; the better fix is to
            // flag an absent character ACTING, and re-enable it when the check can tell the difference.
            Deterministic: new DeterministicVerifierSettings(
                WordBandTolerancePercent: 15,
                AbsentNameCheck: false,
                CovertLeakCheck: true,
                // Must-include is the LLM verifier's job (ARCHITECTURE-V2 section 13). Matching a clause by its content
                // words reduced "Ask how she is doing and mean it." to the word "mean" and failed renders that
                // delivered the beat in substance.
                MustIncludeTermCheck: false,
                MustNotTermCheck: false));

        return Entry(
            CatalogKinds.VerifierPolicy,
            VerifierPolicyId,
            "Verifier policy (default)",
            "Reject the step on a crossing, disclosure, perception, commitment, presence, format, leak or boundary "
            + "violation; accept style and tempo deviations with a journaled record; at most two repair re-renders.",
            payload);
    }

    private static ContentPackEntry Tempo(string id, TempoMode mode, WordRange wordTarget, string description)
    {
        // Tempo is narrative speed: how a beat relates to story time, plus how many words it takes. No minutes - the
        // story clock advances by the storylet's own duration and gap (TIME-TEMPO-GRANULARITY section 3 and 4).
        var payload = new TempoBounds(
            Mode: mode,
            WordTarget: wordTarget);

        return Entry(CatalogKinds.TempoBounds, id, id, description, payload);
    }

    private static ContentPackEntry Timeframe()
    {
        // The Party: day 0 early evening (19:00) to day 1 late morning (11:00). The envelope permits lower rungs while
        // the party fills and the morning arrives and every rung through the night; the points are contiguous so the
        // envelope covers the whole span (CONTENT-S2 3.9).
        var payload = new TimeframeProfile(
            Start: new TimeOfDay(DayIndex: 0, MinuteOfDay: 1140),
            SpanMinutes: 960,
            EndBehavior: EndBehavior.Close,
            IntensityEnvelope:
            [
                new IntensityEnvelopePoint(FromFraction: 0m, ToFraction: 0.125m, MaxRung: 2),
                new IntensityEnvelopePoint(FromFraction: 0.125m, ToFraction: 0.5m, MaxRung: 4),
                new IntensityEnvelopePoint(FromFraction: 0.5m, ToFraction: 0.8125m, MaxRung: 5),
                new IntensityEnvelopePoint(FromFraction: 0.8125m, ToFraction: 1m, MaxRung: 2),
            ],
            HistoryWindow: new HistoryWindow(Steps: 12, Hours: 6));

        return Entry(
            CatalogKinds.TimeframeProfile,
            TimeframeId,
            "The Party timeframe",
            "Day 0 early evening (19:00) to day 1 late morning (11:00), closing at the end. The intensity envelope "
            + "permits rungs 1-2 while the party fills, up to 4 through the evening, every rung through the night, and "
            + "back to 1-2 in the morning; it permits and never commands.",
            payload);
    }

    private static ContentPackEntry Engine()
    {
        // CONTENT-S2 3.11: every DATA-MODEL 3.2 field. snapshotEveryK = 1 is the documented S2 seed; the remaining
        // numbers are the conversion's proposal (the operator can edit them in the guided editor).
        var payload = new EngineSettings(
            SnapshotEveryK: 1,
            PromptRetentionSteps: 20,
            SuggestionsTopK: 5,
            TendencyInfluenceCap: 0.5m,
            GenesisClickSpread: 20m,
            MaxRepairsGenesis: 1,
            // Safety ceilings, not targets: DramaPromptBuilder never truncates, so a section over budget fails the
            // whole step (DRAMA-BUD-001). Sized for the real converted pack, whose writing styles carry their full
            // legacy prose - style.sultry alone renders ~1650 characters with an intensity rung attached, and the
            // history and belief sections grow with the session. A budget that blocks a legitimate step is worse than
            // a generous ceiling, and the ceiling still catches a runaway prompt.
            SectionBudgets: new SectionBudgets(
                System: 8000,
                Self: 6000,
                Location: 2000,
                History: 12000,
                Beliefs: 4000,
                Contract: 4000,
                Style: 4000,
                Format: 1500),
            ChannelFormat: new ChannelFormat(PublicTag, CovertTag, PrivateTag),
            ModelSeeds:
            [
                new ModelSeed("DramaRender", 0.9m, 0.95m, 1200, "None"),
                new ModelSeed("DramaNarrativeClose", 0.8m, 0.9m, 600, "None"),
                new ModelSeed("DramaVerifier", 0.2m, 0.9m, 1200, "None"),
                new ModelSeed("DramaExtraction", 0.2m, 0.9m, 2000, "None"),
                new ModelSeed("DramaGenesis", 0.8m, 0.95m, 3000, "None"),
                new ModelSeed("DramaContentConversion", 0.7m, 0.95m, 4000, "None"),
            ],
            AutoPlay: new AutoPlay(MaxSteps: 12),
            SessionDefaults: new SessionDefaults(
                TendencyInfluence: 0.5m,
                CrossingPropensityScale: 1.0m,
                IntensityFloor: 1,
                IntensityCeiling: 5,
                GenesisMode: GenesisMode.Review));

        return Entry(
            CatalogKinds.EngineSettings,
            EngineSettingsId,
            "Engine settings",
            "Engine-wide settings: snapshot every committed step, prompt retention 20 steps, top-5 suggestions, tendency "
            + "influence cap 0.5, genesis click spread 20, one genesis repair, the prompt section budgets, the A-35 "
            + "channel tags (public/covert/private), the per-role model seeds, auto-play capped at 12 steps, and session "
            + "defaults with the seeded genesis mode Review.",
            payload);
    }

    private static ContentPackEntry Entry(string kind, string entryId, string title, string description, object payload)
    {
        return new ContentPackEntry(
            kind,
            entryId,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", kind + " " + entryId)),
            MigrationCommon.Serialize(payload));
    }
}
