using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S2 (SCENE-FRAMING DESIGN E.1(c)): the <c>PacingBudget</c> content kind — three Global entries, one per
/// <see cref="DramaGranularity"/> role. It is the same shape of engine-level tunable as <c>TempoBounds</c> (a Global kind
/// with no storylet), and it is authored here ONCE so every scenario compresses identically: a party and a campground must
/// agree about what "Normal" means.
/// <para>
/// The numbers are the settled pacing (SCENE-FRAMING §0 constraint 1): Collapse 1-2 beats over many stages, Normal ~4-8
/// with 2-3 stages each, PlayOut up to 32 with one stage each. <c>targetBeats.max</c> is the number the brief prints after
/// "of up to"; nothing reads it as a gate, and no field is minutes.
/// </para>
/// </summary>
public static class PacingBudgetConverter
{
    internal const string CollapseId = "pacing.collapse";

    internal const string NormalId = "pacing.normal";

    internal const string PlayOutId = "pacing.playout";

    public static IReadOnlyList<ContentPackEntry> Convert() =>
    [
        Entry(
            CollapseId,
            "Collapse — 1-2 beats, many stages each",
            "One or two compressed beats carry the whole encounter: the most stages per beat and the shortest prose "
            + "(wordScale 0.5). The budget is narrative granularity, never a duration.",
            new PacingBudget(
                DramaGranularity.Collapse,
                new BeatRange(1, 2),
                new BeatRange(4, 8),
                PacingDensity.Summary,
                0.5m)),
        Entry(
            NormalId,
            "Normal — 4-8 beats, 2-3 stages each",
            "The story's own scale: four to eight beats, each carrying two or three stages, at the full word band "
            + "(wordScale 1.0).",
            new PacingBudget(
                DramaGranularity.Normal,
                new BeatRange(4, 8),
                new BeatRange(2, 3),
                PacingDensity.Scene,
                1.0m)),
        Entry(
            PlayOutId,
            "PlayOut — up to 32 beats, one stage each",
            "The encounter played out at its smallest steps: up to 32 beats with one stage each. Thirty-two beats is not "
            + "eight hours — a 30-minute encounter is 30 minutes however many beats it is cut into.",
            new PacingBudget(
                DramaGranularity.PlayOut,
                new BeatRange(8, 32),
                new BeatRange(1, 1),
                PacingDensity.Scene,
                0.75m)),
    ];

    private static ContentPackEntry Entry(string id, string title, string description, PacingBudget payload)
        => new(
            CatalogKinds.PacingBudget,
            id,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem("generated", "SCENE-FRAMING-DESIGN.md", "E.1(c) / C.2")),
            MigrationCommon.Serialize(payload));
}
