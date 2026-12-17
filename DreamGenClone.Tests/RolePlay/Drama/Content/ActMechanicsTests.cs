using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-123 (2026-11-28): THE ACT'S MECHANICS ARE DATA. The payload carries six optional strings (hands, body, sound, response,
/// pacing, stopHint) and the contract builder composes them with the scene's per-character bodies: identity line + mechanics +
/// "use the bodies as described" + stop line. The clause must never name a body, because one storylet serves every cast - that
/// is the BODIES IN THIS SCENE block's job.
/// </summary>
public sealed class ActMechanicsTests
{
    [Fact]
    public void TheExemplar_DeclaresAllSixMechanics()
    {
        var mechanics = Payload("act.manual.him").Mechanics;

        Assert.NotNull(mechanics);
        Assert.False(string.IsNullOrWhiteSpace(mechanics!.Hands));
        Assert.False(string.IsNullOrWhiteSpace(mechanics.Body));
        Assert.False(string.IsNullOrWhiteSpace(mechanics.Sound));
        Assert.False(string.IsNullOrWhiteSpace(mechanics.Response));
        Assert.False(string.IsNullOrWhiteSpace(mechanics.Pacing));
        Assert.False(string.IsNullOrWhiteSpace(mechanics.StopHint));
    }

    [Fact]
    public void TheMechanicsClause_ComposesAllSixAndPointsAtTheBodyBlock()
    {
        var clause = ContractBuilder.MechanicsClause(Payload("act.manual.him"), Payload("act.manual.him").Mechanics!);

        Assert.Contains("Its mechanics:", clause, StringComparison.Ordinal);
        Assert.Contains("hands:", clause, StringComparison.Ordinal);
        Assert.Contains("bodies:", clause, StringComparison.Ordinal);
        Assert.Contains("sound:", clause, StringComparison.Ordinal);
        Assert.Contains("her response:", clause, StringComparison.Ordinal);
        Assert.Contains("pacing:", clause, StringComparison.Ordinal);
        Assert.Contains("BODIES IN THIS SCENE", clause, StringComparison.Ordinal);
        Assert.Contains("Stop at:", clause, StringComparison.Ordinal);
    }

    /// <summary>
    /// The clause must be body-agnostic: it may say what hands do, never how long or thick anyone is. Those words belong to the
    /// per-character block, and a clause that carries them contradicts every other cast.
    /// </summary>
    [Fact]
    public void TheMechanicsClause_NeverHardcodesABody()
    {
        var clause = ContractBuilder.MechanicsClause(Payload("act.manual.him"), Payload("act.manual.him").Mechanics!);

        foreach (var bodyWord in new[] { "inch", "endowment", "circumcised", "girth", "girthy" })
        {
            Assert.DoesNotContain(bodyWord, clause, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// EROTIC-ARC PHASE 3 (2026-12-02): every generated register variant carries the base act's SIX mechanics (the
    /// physical act is unchanged), with the response adjusted for the register, and a must-include that names the
    /// register. The final batch extends the table to the whole ladder: thirty acts × three registers.
    /// </summary>
    [Fact]
    public void EveryActRegisterVariant_CarriesTheBasesSixMechanics_AndNamesItsRegister()
    {
        var checkedVariants = 0;
        foreach (var baseAct in ActRegisterConverter.AllBaseActs)
        {
            var baseMechanics = Payload(baseAct.Id).Mechanics;
            Assert.NotNull(baseMechanics);
            foreach (var register in ActRegisterConverter.RegisterSpecs)
            {
                var id = ActRegisterConverter.EntryIdOf(baseAct, register);
                var storylet = Payload(id);
                var mechanics = storylet.Mechanics;
                Assert.NotNull(mechanics);
                foreach (var text in new[]
                         {
                             mechanics!.Hands, mechanics.Body, mechanics.Sound, mechanics.Response, mechanics.Pacing,
                             mechanics.StopHint,
                         })
                {
                    Assert.False(string.IsNullOrWhiteSpace(text), $"{id}: a mechanics string is empty");
                }

                Assert.NotEqual(baseMechanics!.Response, mechanics.Response);
                Assert.Contains(register.ResponseSuffix, mechanics.Response!, StringComparison.Ordinal);
                Assert.Contains(
                    storylet.Contract.MustInclude,
                    clause => clause.Contains(register.Kind, StringComparison.Ordinal));
                checkedVariants++;
            }
        }

        Assert.Equal(90, checkedVariants);
    }

    /// <summary>
    /// D-410 (2026-12-16): an act's mechanics may not hard-code furniture the place does not host. The bed/sheets
    /// mechanics sent a Hot Tub legs-up beat to a guest room. Position belongs in the act, but the surface belongs to
    /// the staging and the place. The positional acts name their posture explicitly, and pounding names its one
    /// position constraint (he drives; not her on top).
    /// </summary>
    [Fact]
    public void EveryAct_NamesNoFurniture_AndThePositionActsNameTheirPosture()
    {
        var furniture = new Regex(
            @"\b(bed|sheets?|desk|chair|furniture|headboard|mattress|couch|sofa|table|counter|bench|ledge)\b",
            RegexOptions.IgnoreCase);
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        foreach (var path in Directory.GetFiles(directory, "act.*.md"))
        {
            var id = Path.GetFileNameWithoutExtension(path);
            var storylet = Payload(id);
            var mechanics = storylet.Mechanics;
            Assert.NotNull(mechanics);

            var texts = new[]
            {
                mechanics!.Hands, mechanics.Body, mechanics.Sound, mechanics.Response, mechanics.Pacing,
                mechanics.StopHint,
            }.Concat(storylet.Contract.MustInclude);

            foreach (var text in texts)
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    continue;
                }

                Assert.False(
                    furniture.IsMatch(text),
                    $"{id}: mechanics/contract names furniture the place may not host: '{text}'");
            }
        }

        Assert.Contains("lying face down", Payload("act.penetrative.prone").Mechanics!.Body!, StringComparison.Ordinal);
        Assert.Contains("lying on her back", Payload("act.penetrative.legs-up").Mechanics!.Body!, StringComparison.Ordinal);
        Assert.Contains("lying on her back", Payload("act.penetrative.missionary").Mechanics!.Body!, StringComparison.Ordinal);
        Assert.Contains("on her hands and knees", Payload("act.penetrative.behind").Mechanics!.Body!, StringComparison.Ordinal);
        Assert.Contains("on her feet, bent over", Payload("act.penetrative.bent-over").Mechanics!.Body!, StringComparison.Ordinal);
        Assert.Contains("in his lap", Payload("act.penetrative.lap").Mechanics!.Body!, StringComparison.Ordinal);
        Assert.Contains("on their sides", Payload("act.penetrative.spoon").Mechanics!.Body!, StringComparison.Ordinal);
        Assert.Contains("except her on top", Payload("act.penetrative.pounding").Mechanics!.Body!, StringComparison.Ordinal);
        Assert.Contains("he is the one driving", Payload("act.penetrative.pounding").Mechanics!.Body!, StringComparison.Ordinal);
    }

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<Storylet>(payload);
    }

    /// <summary>
    /// D-123 A1/A4 (2026-11-28): BACKWARDS COMPATIBILITY AND A NEVER-EMPTY IDENTITY. An act with no mechanics composes nothing (the
    /// clause is only added when mechanics exist), and an act WITH mechanics whose payload carries neither a `betrayalWhat` nor a
    /// must-include still composes a readable identity instead of "The act: .".
    /// </summary>
    [Fact]
    public void EveryActCarriesMechanics_AndAnEmptyIdentityStillReads()
    {
        // Part B (2026-11-28): every act now carries mechanics, so the "no mechanics" half of this test is a COVERAGE
        // assertion rather than a fixture - and the identity half is proved on a synthetic storylet with an empty must-include.
        foreach (var id in Directory.GetFiles(
                     Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"), "act.*.md")
                     .Select(path => Path.GetFileNameWithoutExtension(path)))
        {
            Assert.NotNull(Payload(id).Mechanics);
        }

        var withoutMechanics = Payload("finish.penetrative.her");
        var synthetic = new Storylet(
            withoutMechanics.Initiator,
            withoutMechanics.Intention,
            withoutMechanics.Roles,
            withoutMechanics.Preconditions,
            withoutMechanics.Interest,
            withoutMechanics.Tags,
            withoutMechanics.Checks,
            withoutMechanics.Effects,
            withContract(withoutMechanics.Contract, []),
            withoutMechanics.Tempo,
            withoutMechanics.Duration,
            withoutMechanics.Gap,
            withoutMechanics.IntensityBand,
            withoutMechanics.Cooldown,
            withoutMechanics.Milestones,
            withoutMechanics.ClosesBasins,
            Mechanics: new StoryletMechanics(Hands: "her hand closes round him"));

        var clause = ContractBuilder.MechanicsClause(synthetic, synthetic.Mechanics!);
        Assert.StartsWith("The act: the act. Its mechanics: hands:", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("The act: .", clause, StringComparison.Ordinal);
    }

    private static StoryletContract withContract(StoryletContract contract, IReadOnlyList<string> mustInclude)
        => new(mustInclude, contract.MustNot, contract.StopCondition, contract.CovertActions, contract.MustIncludeByRung);

    /// <summary>
    /// D-123 C (2026-11-28, operator ruling): A FINISH NEEDS NO MECHANICS AND STILL COMPOSES. The clause exists, carries the bodies
    /// sentence, and ends on the finish's own "It ends ..." line - not a mechanics stopHint and not "stop at the act".
    /// </summary>
    [Fact]
    public void AFinishWithoutMechanics_StillComposes_WithTheBodiesSentenceAndItsOwnEnding()
    {
        var finish = Payload("finish.penetrative.her");
        Assert.Null(finish.Mechanics);
        Assert.True(ContractBuilder.IsPhysicalBeat(finish));

        var clause = ContractBuilder.PhysicalClause(finish, null);

        Assert.Contains("The act: ", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("The act: .", clause, StringComparison.Ordinal);
        Assert.Contains("BODIES IN THIS SCENE", clause, StringComparison.Ordinal);
        Assert.Contains("Stop at: It ends", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Its mechanics:", clause, StringComparison.Ordinal);
    }
}
