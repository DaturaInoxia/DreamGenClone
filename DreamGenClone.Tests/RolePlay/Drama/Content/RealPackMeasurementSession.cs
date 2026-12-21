using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Shared setup for the real-pack MEASUREMENT tests (selection variety, escalation mechanics, pacing). Those tests play
/// twenty to thirty ordinary beats and measure what the director selected or what a landed rung did to state.
/// <para>
/// ARCHITECTURE-V2 section 11.12 now ends a session as soon as every active arc instance rests in a basin, so a real
/// session can reach its closing long before those measurement windows. Selection, checks and intensity never read arcs
/// (I-18), so the measurement sessions retire the pack's arc recognizers before the session is created: recognition and
/// completion are then out of scope for the measurement and stop cutting it short. The state-driven ending itself is
/// covered by <c>CompletionCheckTests</c> and <c>CompletionKindTests</c>.
/// </para>
/// </summary>
internal static class RealPackMeasurementSession
{
    internal static async Task RetireArcRecognizersAsync(DramaTestDb db, CancellationToken cancellationToken = default)
    {
        var recognizers = await db.Catalog.QueryAsync(
            CatalogKinds.ArcRecognizer,
            "Global",
            DramaCatalogStatus.Active,
            cancellationToken);

        foreach (var recognizer in recognizers)
        {
            await db.Catalog.RetireAsync(CatalogKinds.ArcRecognizer, recognizer.EntryId, cancellationToken);
        }
    }
}
