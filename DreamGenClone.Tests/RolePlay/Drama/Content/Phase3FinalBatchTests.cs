using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// EROTIC-ARC PHASE 3, FINAL BATCH (2026-12-02): THE REGISTERS ARE ALTERNATIVES, NOT A LADDER.
/// <para>
/// The phase's whole mechanism is one sentence: a register is the SAME beat at the SAME moment, done for a different
/// reason. The lint (<see cref="SiblingInterestLintTests"/>) proves the pivots' top dimensions are disjoint; this class
/// proves the other half — that each register shares its base's gate and its base's committed fact, so a night that
/// takes the register takes the identical beat and the base's one-shot guard closes the whole pivot either way. It
/// covers the final batch's twenty-eight small-family rows and, derived from the converter's own table, all ninety act
/// register variants.
/// </para>
/// </summary>
public sealed class Phase3FinalBatchTests
{
    /// <summary>
    /// The final batch's small-family registers: the variant, the base it varies, and the base's committed fact (the
    /// substring its effects write). <c>affair.cover-story</c>'s fact carries a <c>what</c>; the rest are keyed on the
    /// pair or the wife alone.
    /// </summary>
    private static readonly (string Variant, string Base, string CommittedFact)[] SmallFamilyRegisters =
    [
        ("brief.slip-away.hungry", "brief.slip-away", "fact('slipped-away'"),
        ("brief.slip-away.escaping", "brief.slip-away", "fact('slipped-away'"),
        ("brief.hide-mark.brazen", "brief.hide-mark", "fact('mark-hidden'"),
        ("brief.hide-mark.ashamed", "brief.hide-mark", "fact('mark-hidden'"),
        ("discovery.someone-notices.wounded", "discovery.someone-notices", "fact('noticed'"),
        ("discovery.someone-notices.suspicious", "discovery.someone-notices", "fact('noticed'"),
        ("discovery.evidence-appears.certain", "discovery.evidence-appears", "fact('evidence-found'"),
        ("discovery.evidence-appears.unbelieving", "discovery.evidence-appears", "fact('evidence-found'"),
        ("frame.cover.fail.mortified", "frame.cover.fail", "fact('cover'"),
        ("frame.cover.fail.giddy", "frame.cover.fail", "fact('cover'"),
        ("frame.camera.plant.watching", "frame.camera.plant", "fact('recorded'"),
        ("frame.camera.plant.proving", "frame.camera.plant", "fact('recorded'"),
        ("frame.camera.found.humiliated", "frame.camera.found", "fact('evidence-found'"),
        ("frame.camera.found.glad", "frame.camera.found", "fact('evidence-found'"),
        ("frame.near.miss.breathless", "frame.near.miss", "fact('near-discovery'"),
        ("frame.near.miss.shaken", "frame.near.miss", "fact('near-discovery'"),
        ("conceal.watcher.take.predatory", "conceal.watcher.take", "fact('concealed'"),
        ("conceal.watcher.take.reluctant", "conceal.watcher.take", "fact('concealed'"),
        ("conceal.watcher.follow.hunting", "conceal.watcher.follow", "move_to('husband', 'wife')"),
        ("conceal.watcher.follow.ashamed", "conceal.watcher.follow", "move_to('husband', 'wife')"),
        ("affair.cover-story.practised", "affair.cover-story", "fact('alibi'"),
        ("affair.cover-story.guilty", "affair.cover-story", "fact('alibi'"),
        ("affair.double-life.cold", "affair.double-life", "fact('excuse-cover'"),
        ("affair.double-life.tender", "affair.double-life", "fact('excuse-cover'"),
        ("awaken.asks-for-it.ashamed", "awaken.asks-for-it", "fact('initiative-taken'"),
        ("awaken.asks-for-it.certain", "awaken.asks-for-it", "fact('initiative-taken'"),
        ("awaken.directs-him.tender", "awaken.directs-him", "fact('shared-pleasure'"),
        ("awaken.directs-him.commanding", "awaken.directs-him", "fact('shared-pleasure'"),
    ];

    /// <summary>
    /// Each small-family register is legal at the same moment as its base (identical precondition), writes the base's
    /// committed fact (so the base's one-shot guard closes the pivot whichever row fired), and adds exactly one state
    /// delta beside the base's own effects. The base's contract clause is carried first, so the act is the base's act.
    /// </summary>
    [Fact]
    public void TheSmallFamilyRegisters_ShareTheirBasesGateAndCommittedFact()
    {
        var checkedRegisters = 0;
        foreach (var (variant, baseId, committedFact) in SmallFamilyRegisters)
        {
            var basePayload = Payload(baseId);
            var register = Payload(variant);

            Assert.Equal(basePayload.Preconditions, register.Preconditions);
            Assert.Equal(basePayload.Initiator.Role, register.Initiator.Role);
            Assert.Equal(
                basePayload.Roles.Select(role => (role.Name, role.Renders)),
                register.Roles.Select(role => (role.Name, role.Renders)));
            Assert.Equal(basePayload.IntensityBand, register.IntensityBand);
            Assert.Equal(
                basePayload.Tags.Order(StringComparer.Ordinal),
                register.Tags.Order(StringComparer.Ordinal));

            Assert.Contains(
                register.Effects,
                effect => effect.Contains(committedFact, StringComparison.Ordinal));
            Assert.Equal(basePayload.Effects.Count + 1, register.Effects.Count);
            for (var index = 0; index < basePayload.Effects.Count; index++)
            {
                Assert.Equal(basePayload.Effects[index], register.Effects[index]);
            }

            // The contract's clause is the register's own sentence and names the register — a reworded base clause
            // would let the pivot's two rows read identically on the page.
            Assert.NotEqual(basePayload.Contract.MustInclude[0], register.Contract.MustInclude[0]);
            Assert.Contains(
                variant[(baseId.Length + 1)..],
                register.Contract.MustInclude[0],
                StringComparison.OrdinalIgnoreCase);
            checkedRegisters++;
        }

        Assert.Equal(28, checkedRegisters);
    }

    /// <summary>
    /// Every act register variant of the whole ladder shares its base act's gate and tags (the rung is the same act at
    /// the same moment) and carries the base's own effects after its <c>intimacy-step</c> and register record. Derived
    /// from the converter table, so a future base cannot be added without its variants inheriting the rule.
    /// <para>
    /// D-379 S2c (2026-12-15): the pack is the content's source and the converter table is the historical generator,
    /// so the pack's authored content edits are applied to the generated text before the comparison: the undress
    /// window no longer admits a bare <c>slipped-away</c> fact (the place is the gate), and the acts' legacy
    /// <c>private-if-needed</c> relocation is retired (the route is the producers' beat). Both edits are named here,
    /// never silently re-generated over.
    /// </para>
    /// </summary>
    [Fact]
    public void EveryActRegisterVariant_SharesItsBasesGateTagsAndEffects()
    {
        var checkedVariants = 0;
        foreach (var baseAct in ActRegisterConverter.AllBaseActs)
        {
            var basePayload = Payload(baseAct.Id);
            Assert.Equal(basePayload.Preconditions, D379ContentEdit(baseAct.Id, ActRegisterConverter.Preconditions(baseAct)));
            foreach (var register in ActRegisterConverter.RegisterSpecs)
            {
                var id = ActRegisterConverter.EntryIdOf(baseAct, register);
                var variant = Payload(id);

                Assert.True(
                    string.Equals(basePayload.Preconditions, variant.Preconditions, StringComparison.Ordinal),
                    $"base={baseAct.Id} variant={id}: "
                    + $"base='{basePayload.Preconditions}' variant='{variant.Preconditions}'");
                Assert.Equal(
                    basePayload.Tags.Order(StringComparer.Ordinal),
                    variant.Tags.Order(StringComparer.Ordinal));
                Assert.Equal(basePayload.IntensityBand, variant.IntensityBand);

                // The variant's effects: the base act's intimacy-step, then the register record, then the base's own
                // deltas verbatim (so the physical and mechanical act does not change).
                Assert.Equal(baseAct.IntimacyStep, variant.Effects[0]);
                Assert.Contains(
                    "fact('act-register', {a: wife, b: other, kind: '" + register.Kind + "'}",
                    variant.Effects[1],
                    StringComparison.Ordinal);
                Assert.Equal(baseAct.Effects.Count + 2, variant.Effects.Count);
                for (var index = 0; index < baseAct.Effects.Count; index++)
                {
                    Assert.Equal(baseAct.Effects[index], variant.Effects[index + 2]);
                }

                Assert.Equal(baseAct.BetrayalGravity, variant.BetrayalGravity);
                Assert.Equal(baseAct.BetrayalWhat, variant.BetrayalWhat);
                checkedVariants++;
            }
        }

        Assert.Equal(90, checkedVariants);
    }

    /// <summary>
    /// D-379 S2c/S3 (2026-12-15): the pack's authored content edit over the converter's generated act gate. S2c retired
    /// the undress window's bare <c>slipped-away</c> disjunct; S3 retired it from EVERY exposed act and replaced the
    /// occupation clause with the live visible-occupancy reading (<c>visible_alone(wife, other)</c>): the place's own
    /// privacy, a dyad cover, or being visibly alone is the window, never a slip fact. The canonical arm is the same for
    /// every window-gated act, and the acts' relocation retirement is not part of the gate text
    /// (<see cref="ActRelocationTests"/> pins it).
    /// </summary>
    private static string S2cContentEdit(string baseActId, string converterPreconditions)
    {
        const string armStart = " and (exists(fact('cover', {a: wife, b: other}))";
        if (!converterPreconditions.Contains(armStart, StringComparison.Ordinal))
        {
            return converterPreconditions;
        }

        var index = converterPreconditions.IndexOf(armStart, StringComparison.Ordinal);
        return converterPreconditions[..index]
            + " and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 "
            + "or visible_alone(wife, other))";
    }

    /// <summary>
    /// D-379 correction (2026-12-15, session 1e56d413): the 2a/2d rows now carry the canonical exposure window arm too.
    /// The converter table predates that content correction, so the historical expected gate is extended for exactly
    /// those two base acts; the variants must still equal their base.
    /// </summary>
    private static string D379ContentEdit(string baseActId, string converterPreconditions)
    {
        var expected = S2cContentEdit(baseActId, converterPreconditions);
        if (baseActId is not ("act.bare-skin" or "act.breast"))
        {
            return expected;
        }

        const string arm = " and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 "
            + "or visible_alone(wife, other))";
        return expected.Contains(arm, StringComparison.Ordinal) ? expected : expected + arm;
    }

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<Storylet>(payload);
    }
}
