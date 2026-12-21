using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// THE CHEATING GRADIENT (2026-11-23): the two engine-written fact types of the per-act betrayal scale.
/// <para>
/// <b><c>betrayal-act</c></b> is the journaled record of one act and how much of a betrayal it was: <c>a</c> the wife,
/// <c>b</c> the man she was with, <c>what</c> the act in plain words ("a handjob", "a blowjob", "intercourse", "a group
/// act"), <c>gravity</c> the authored weight (1-100) and <c>band</c> its reading (contact / hands / mouth / sex). It is
/// written by <see cref="DreamGenClone.Domain.RolePlay.Drama.Journal.BetrayalPass"/> at commit, once per landed act, and
/// is scene-scoped like every other act fact. It replaces the binary "cheated": the confession, the discovery and the
/// arc's consummation milestone read the weight.
/// </para>
/// <para>
/// <b><c>self-justified</c></b> is her reasoning that it is not really cheating, available ONLY below the sex threshold
/// (<see cref="BetrayalGravity.SexThreshold"/>): at 80+ the fact is not written and the guilt lands in full. It is
/// LoadBearing/Interpretive because it names a reading of the scene (the thought she has), not an event the page shows
/// directly - the page shows it because the beat's contract requires it (<see cref="BetrayalGravity.JustificationClause"/>).
/// Its observable consequences are the guilt and conscience the pass damps, which are journaled dimension updates, so
/// nothing here relies on a second writer.
/// </para>
/// </summary>
public static class BetrayalFactTypeConverter
{
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(2)
        {
            Entry(
                BetrayalGravity.ActFactType,
                "Betrayal act",
                "One landed intimate act and its authored betrayal weight: a the wife, b the man she was with, what the "
                + "act in plain words ('a handjob', 'a blowjob', 'intercourse', 'a group act'), gravity its weight on the "
                + "one 1-100 scale (clothes 10, undressing 15, hands 25-42, oral 45-50, intercourse 80, group 85-95) and "
                + "band the weight's reading (contact / hands / mouth / sex). The engine writes it at commit (BetrayalPass); "
                + "it is what her confession, his discovery and the arc read instead of the binary 'cheated'.",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Interpretive,
                    OutcomeClass.Crossing,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, false),
                        new FactArg("what", FactArgType.Text, true),
                        new FactArg("gravity", FactArgType.Number, true),
                        new FactArg("band", FactArgType.Text, true),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: false,
                    ExtractionHint: "The engine's record of one intimate act and its betrayal weight. Never extracted: the "
                        + "act's own intimacy-step/finish/group/collection fact is the prose event, and this is the reading "
                        + "of how much of a betrayal it was.",
                    PresenceEffect: null)),
            Entry(
                BetrayalGravity.JustifiedFactType,
                "Self-justified",
                "Her own reasoning that what they just did is not really cheating: 'it was only a handjob, it is not like "
                + "we had sex'. Available ONLY below the sex threshold (gravity < 80); at 80+ it is not written and the "
                + "guilt lands. The contract requires the prose to show the thought (BetrayalGravity.JustificationClause), "
                + "and the commit pass damps the act's guilt to a quarter and spends one point of conscience, so the "
                + "justification is a mechanism, not a label.",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Interpretive,
                    OutcomeClass.Disclosure,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, false),
                        new FactArg("what", FactArgType.Text, true),
                        new FactArg("gravity", FactArgType.Number, true),
                        new FactArg("band", FactArgType.Text, true),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: false,
                    ExtractionHint: "Her private justification that the act did not count as cheating because it was not "
                        + "sex. Never extracted: the engine writes it from the act's betrayal weight, and the prose shows "
                        + "it because the contract requires it.",
                    PresenceEffect: null)),
        };

        return entries;
    }

    private static ContentPackEntry Entry(string factTypeId, string title, string description, FactType payload)
        => new(
            CatalogKinds.FactType,
            factTypeId,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "THE CHEATING GRADIENT (2026-11-23)",
                "the " + factTypeId + " record (written by BetrayalPass at commit)")),
            MigrationCommon.Serialize(payload));
}
