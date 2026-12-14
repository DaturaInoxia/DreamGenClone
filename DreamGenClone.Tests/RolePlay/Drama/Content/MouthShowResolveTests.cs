using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-287 (2026-12-09, operator): `finishresolve.mouth.show` is the DISPLAY of the swallow, not a choice to spit. The
/// operator, on session `a3290526` step 12 where the page had her spit it into her cupped palm: "should swallow not spit
/// into her hands. it should be show swallow show prose". The beat still resolves the `In Mouth No Swallow` finish - she
/// shows him the cum, swallows it, and shows him the empty mouth; the hand-spit is forbidden by name.
/// </summary>
public sealed class MouthShowResolveTests
{
    [Fact]
    public void TheMouthShow_IsShowSwallowShow_NotASpit()
    {
        var payload = Load("finishresolve.mouth.show");
        var must = string.Join(" | ", payload.Contract.MustInclude);

        // Show -> swallow -> show.
        Assert.Contains("shows him first", must, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Then she swallows", must, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("shows him again", must, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("empty mouth", must, StringComparison.OrdinalIgnoreCase);

        // The operator's ruling: no spitting into her hands, no holding it back.
        Assert.Contains(payload.Contract.MustNot, item => item.Contains("spitting", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(payload.Contract.MustNot, item => item.Contains("instead of swallowing", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("spit it into her hand, or keep holding it", must, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheMouthShow_StillResolvesTheInMouthNoSwallowFinish()
    {
        var payload = Load("finishresolve.mouth.show");
        Assert.Contains("In Mouth No Swallow", payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains(payload.Effects, effect => effect.Contains("finish-resolved", StringComparison.Ordinal) && effect.Contains("how: 'show'", StringComparison.Ordinal));
        Assert.Contains("swallow", payload.Contract.StopCondition, StringComparison.OrdinalIgnoreCase);
    }

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
