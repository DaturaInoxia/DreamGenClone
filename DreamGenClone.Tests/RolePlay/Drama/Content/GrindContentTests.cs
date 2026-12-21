using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// 2026-12-02 (operator correction): the two grind rungs describe the act as hip-to-hip — cock against pussy, through
/// the cloth at 1g and skin to skin at 2e — not as her riding his thigh. The old mechanics ("one of his thighs between
/// hers", "straddling his thigh") let the writer turn a grind into thigh-riding, a different act at the wrong depth.
/// <para>
/// These pins are the correction's own guard: the bases name the contact and never a thigh, and every register of them
/// keeps the base's physical act and changes only her answer (the register's sentence on the response). The register
/// mechanics are emitted from <see cref="ActRegisterConverter"/>'s restated bases, so this also proves the converter
/// table and the published files say the same thing.
/// </para>
/// </summary>
public sealed class GrindContentTests
{
    [Theory]
    [InlineData("act.grind.through-cloth", "1g", false)]
    [InlineData("act.grind.bare", "2e", true)]
    public void TheGrindBases_AreHipToHip_NotThighRiding(string id, string code, bool naked)
    {
        var payload = Payload(id);

        Assert.Contains($"code: '{code}'", string.Join("\n", payload.Effects), StringComparison.Ordinal);

        // No thigh. The act is their hips and the contact between them, not her weight on his leg.
        Assert.DoesNotContain("thigh", payload.Mechanics.Body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("thigh", payload.Mechanics.Response, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("thigh", payload.Contract.MustInclude[0], StringComparison.OrdinalIgnoreCase);

        // The contact is named, on both sides of it.
        Assert.Contains("cock", payload.Mechanics.Body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("cock", payload.Contract.MustInclude[0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains(naked ? "hips rolling into the drag" : "hips pushed into his", payload.Mechanics.Body,
            StringComparison.OrdinalIgnoreCase);
        if (naked)
        {
            Assert.Contains("pussy", payload.Mechanics.Body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("pussy", payload.Contract.MustInclude[0], StringComparison.OrdinalIgnoreCase);
            // Bare grinding is not the act that follows it: nobody is inside anybody.
            Assert.Contains("inside the other", payload.Contract.MustInclude[0], StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("act.grind.through-cloth")]
    [InlineData("act.grind.bare")]
    public void EveryGrindRegister_KeepsTheBasesPhysicalAct_AndChangesOnlyHerAnswer(string baseId)
    {
        var basePayload = Payload(baseId);
        var checkedRegisters = 0;

        foreach (var baseAct in ActRegisterConverter.AllBaseActs.Where(act => act.Id == baseId))
        {
            foreach (var register in ActRegisterConverter.RegisterSpecs)
            {
                var variant = Payload(ActRegisterConverter.EntryIdOf(baseAct, register));

                Assert.Equal(basePayload.Mechanics.Hands, variant.Mechanics.Hands);
                Assert.Equal(basePayload.Mechanics.Body, variant.Mechanics.Body);
                Assert.Equal(basePayload.Mechanics.Sound, variant.Mechanics.Sound);
                Assert.Equal(basePayload.Mechanics.Pacing, variant.Mechanics.Pacing);
                Assert.Equal(basePayload.Mechanics.StopHint, variant.Mechanics.StopHint);
                Assert.Equal(
                    basePayload.Mechanics.Response + " " + register.ResponseSuffix,
                    variant.Mechanics.Response);

                // The base's clauses come first, verbatim, and the register's own sentence is last.
                Assert.Equal(basePayload.Contract.MustInclude.Count + 1, variant.Contract.MustInclude.Count);
                for (var index = 0; index < basePayload.Contract.MustInclude.Count; index++)
                {
                    Assert.Equal(basePayload.Contract.MustInclude[index], variant.Contract.MustInclude[index]);
                }

                Assert.Equal(register.MustInclude, variant.Contract.MustInclude[^1]);
                checkedRegisters++;
            }
        }

        Assert.Equal(3, checkedRegisters);
    }

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
