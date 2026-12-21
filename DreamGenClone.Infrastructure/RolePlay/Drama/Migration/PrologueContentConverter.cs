using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// The catalog entry the prologue's declared-aspect completion needs and no legacy table carries: the
/// <c>prologue-aspect</c> <c>FactType</c>. The extraction reports one fact per established aspect; the fact is
/// bookkeeping about coverage, so it has no effects and no influence, and the reconciler accepts it without a prose
/// deviation (see <see cref="PrologueAspectProgress"/>).
/// </summary>
public static class PrologueContentConverter
{
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var payload = new FactType(
            Category: FactCategory.LoadBearing,
            // ARCHITECTURE-V2 section 14 (amended 2026-11-10): the prologue-aspect claim is about prose the round actually
            // showed - the extraction reports an aspect only when the scene established it - so it is Observable. The
            // reconciler accepts it before the prose-originated path either way (PrologueAspectProgress).
            Observability: FactObservability.Observable,
            // Commitment is the least specific class and the Party policy accepts it with a journaled deviation; the
            // reconciler special-cases this bookkeeping fact type so no deviation is actually recorded.
            OutcomeClass: OutcomeClass.Commitment,
            Args: [new FactArg(PrologueAspectProgress.CodeArg, FactArgType.Tag, Required: true)],
            Effects: [],
            Influence: [],
            MilestoneCandidate: false,
            ExtractionHint:
                "USE ONLY IN A PROLOGUE BEAT: report one fact for each declared prologue aspect the prose actually "
                + "established, with args.code set to that aspect's code exactly as declared. Do not report an aspect the "
                + "prose does not establish; an aspect that is missing is reported by its absence, never guessed.");

        return
        [
            new ContentPackEntry(
                CatalogKinds.FactType,
                PrologueAspectProgress.FactTypeId,
                "Global",
                "Prologue aspect coverage",
                "Bookkeeping fact the prologue extraction reports for each declared prologue aspect the prose "
                + "established: it has no effects, decides no outcome, and is accepted without a prose deviation.",
                MigrationCommon.Source(
                    new SourceItem("generated", "CONTENT-S2.md", "FactType " + PrologueAspectProgress.FactTypeId)),
                MigrationCommon.Serialize(payload)),
        ];
    }
}
