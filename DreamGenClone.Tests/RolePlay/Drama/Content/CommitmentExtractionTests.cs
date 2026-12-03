using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-160 T0.2 (2026-12-02). The extractor reported six facts on step 9 of prose session <c>9373e52d</c> and none of
/// them was Ken's promise — "I'll be right behind you and I'll be watching your feet on the gravel" — because the
/// <c>intention</c> hint only described a self-directed plan. Step 5's appointment was reported as <c>planned</c>, and
/// the deferred answer shape ("ask me at two") is not named by that hint either.
/// <para>
/// KIND OF TEST: prompt-level, over the SHIPPED pack. The suite runs no live model, so the assertion is that the hint
/// the model receives names the two commitment shapes and their governing rule (the words make it; the event need not
/// happen here). A live night remains the acceptance for recall.
/// </para>
/// </summary>
public sealed class CommitmentExtractionTests
{
    [Fact]
    public void IntentionHint_NamesAPromiseToAnotherPersonAboutTheNextBeat()
    {
        var hint = LoadFactType("intention").Payload.ExtractionHint;

        Assert.Contains("promise to another person", hint, StringComparison.Ordinal);
        Assert.Contains("I'll be right behind you", hint, StringComparison.Ordinal);
        Assert.Contains("established by the words that make it", hint, StringComparison.Ordinal);
        Assert.Contains("not by the action being carried out later", hint, StringComparison.Ordinal);

        // The pre-existing self-directed plan shape must survive the widening.
        Assert.Contains("I'll choose, but after I've pushed him", hint, StringComparison.Ordinal);
    }

    [Fact]
    public void PlannedHint_NamesADeferredAcceptanceAsAnAppointment()
    {
        var hint = LoadFactType("planned").Payload.ExtractionHint;

        Assert.Contains("deferred acceptance", hint, StringComparison.Ordinal);
        Assert.Contains("ask me at two in the morning", hint, StringComparison.Ordinal);
        Assert.Contains("does not have to happen on this page", hint, StringComparison.Ordinal);

        // The original guard (a wish is not a plan) still holds.
        Assert.Contains("a wish is not a plan", hint, StringComparison.Ordinal);
    }

    private static FactTypeEntry LoadFactType(string entryId)
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.FactType, StringComparison.Ordinal)
                || !string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                continue;
            }

            var payload = Assert.IsType<FactType>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            return new FactTypeEntry(entry.EntryId, payload);
        }

        throw new InvalidOperationException($"FactType '{entryId}' is not in the shipped pack.");
    }
}
