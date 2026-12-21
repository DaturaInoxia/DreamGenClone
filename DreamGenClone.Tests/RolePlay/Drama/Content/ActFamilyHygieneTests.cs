using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-160 (2026-12-02): the four content defects found in the grind family, as guards that stop them recurring anywhere
/// in the pack — an act named one family and coded another, a ladder code with no act behind it, a register sentence
/// that contradicts the act it varies, and a payload that reaches a prompt with mojibake in it.
/// <para>
/// Each of these was a hand correction; these proofs are what makes the correction structural. They read the published
/// pack, so a generated row that drifts from its converter fails here too.
/// </para>
/// </summary>
public sealed class ActFamilyHygieneTests
{
    /// <summary>
    /// The family an act's ID claims, and the family its code must resolve to. The grind family's fourth rank was a
    /// hand act with a grind's name (4c was classified manual); this is the proof that the two can no longer disagree.
    /// </summary>
    [Fact]
    public void EveryActNamedForAFamily_IsCodedInThatFamily()
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["act.grind."] = "grinding",
            ["act.manual."] = "manual",
            ["act.oral."] = "oral",
            ["act.penetrative."] = "penetrative",
        };

        var checkedActs = 0;
        foreach (var payload in ActPayloads())
        {
            var prefix = expected.Keys.FirstOrDefault(candidate => payload.Id.StartsWith(candidate, StringComparison.Ordinal));
            if (prefix is null)
            {
                continue;
            }

            Assert.True(
                string.Equals(expected[prefix], ActStaging.FamilyOf(payload.Storylet), StringComparison.Ordinal),
                $"'{payload.Id}' is named for '{prefix}' but its code '{ActRungs.CodeOf(payload.Storylet)}' resolves to "
                + $"family '{ActStaging.FamilyOf(payload.Storylet) ?? "(none)"}'. A name and a family that disagree is how "
                + "a hand act lived under a grind's name (D-160).");
            checkedActs++;
        }

        // The four finish-bearing families: 3 grind bases + 3 manual + 3 oral + 11 penetrative = 20 wife-facing bases,
        // plus the D-468 other-man counterparts (3 grind + 1 manual + 1 oral + 2 penetrative = 7 bases), each with its
        // three registers.
        Assert.Equal(108, checkedActs);
    }

    /// <summary>
    /// Every code in the ladder has an act behind it, unless it is one of the codes the acts deliberately do not carry
    /// (<see cref="ActRungs.NoActCodes"/>, whose content moved one band earlier when the acts replaced the retired
    /// ladder). A hole that is neither declared nor filled fails here.
    /// </summary>
    [Fact]
    public void EveryLadderCodeHasAnAct_OrIsDeclaredAbsent()
    {
        var implemented = ActPayloads()
            .Select(payload => ActRungs.CodeOf(payload.Storylet))
            .Where(code => code is not null)
            .Select(code => code!)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var code in ActRungs.Order)
        {
            if (ActRungs.NoActCodes.Contains(code, StringComparer.Ordinal))
            {
                Assert.DoesNotContain(code, implemented);
                continue;
            }

            Assert.True(
                implemented.Contains(code),
                $"ladder code '{code}' has no act. Fill it, or declare it in ActRungs.NoActCodes with the reason its "
                + "content is carried elsewhere.");
        }
    }

    /// <summary>
    /// Every register row is its base act plus exactly one register: the base's clauses first, the register's sentence
    /// last, and the response is the base's response plus the register's suffix. The hesitant sentence used to say the
    /// act was interrupted by herself while the same row wrote a finished act's rung and effects.
    /// </summary>
    [Fact]
    public void EveryActRegister_IsItsBasePlusOneRegisterSentence()
    {
        var checkedRegisters = 0;
        foreach (var baseAct in ActRegisterConverter.AllBaseActs)
        {
            var basePayload = Payload(baseAct.Id);
            foreach (var register in ActRegisterConverter.RegisterSpecs)
            {
                var variant = Payload(ActRegisterConverter.EntryIdOf(baseAct, register));

                Assert.Equal(
                    basePayload.Mechanics.Response + " " + register.ResponseSuffix,
                    variant.Mechanics.Response);
                Assert.Equal(register.MustInclude, variant.Contract.MustInclude[^1]);
                Assert.Equal(basePayload.Contract.MustInclude.Count + 1, variant.Contract.MustInclude.Count);
                checkedRegisters++;
            }
        }

        Assert.Equal(90, checkedRegisters);
    }

    /// <summary>
    /// No register row may claim the act did not finish: a beat that interrupts itself cannot write the rung, the
    /// arousal and the betrayal weight the row pays for. The old hesitant sentence is the named case.
    /// </summary>
    [Fact]
    public void NoRegisterRowSaysTheActWasInterrupted()
    {
        foreach (var payload in ActPayloads().Where(payload => payload.Id.EndsWith(".hesitant", StringComparison.Ordinal)))
        {
            Assert.DoesNotContain("interrupted", payload.Storylet.Mechanics.Response, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(
                "interrupted",
                string.Join(" ", payload.Storylet.Contract.MustInclude),
                StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// No entry in the pack may carry mojibake — not the payload (where it reached a live prompt: session 20175167
    /// step 6 carried <c>\u00e2\u20ac\u201d</c> inside a must-include) and not the prose a reviewer reads.
    /// </summary>
    [Fact]
    public void NoPackEntryCarriesMojibake()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var offenders = new List<string>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            // The mangled forms of an em dash/ellipsis: a UTF-8 byte sequence read as cp1252 and written back as UTF-8.
            if (text.Contains('\u00c3') || text.Contains("\u00e2\u20ac", StringComparison.Ordinal)
                || text.Contains("\\u00e2\\u20ac", StringComparison.Ordinal))
            {
                offenders.Add(Path.GetRelativePath(directory, file));
            }
        }

        Assert.True(
            offenders.Count == 0,
            "these entries carry mojibake and would print it to the writer: " + string.Join(", ", offenders));
    }

    private static IReadOnlyList<(string Id, Storylet Storylet)> ActPayloads()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var acts = new List<(string, Storylet)>();
        foreach (var file in Directory.EnumerateFiles(directory, "act.*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (payload is Storylet storylet && ActRungs.CodeOf(storylet) is not null)
            {
                acts.Add((entry.EntryId, storylet));
            }
        }

        return acts;
    }

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
