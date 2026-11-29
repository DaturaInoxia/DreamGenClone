using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// LIVE DEFECT 2026-11-19, session <c>0ebe1b6b</c>, step 3 (<c>ladder.1a</c>, live in the front room at rung 2): the
/// exclusivity declaration was emitted into the scene's <b>must-include</b> list. A must-include is verified as an EVENT
/// the prose must contain, but "no other character present takes either part" is an ABSENCE: every real party has
/// bystanders, so the clause could never be satisfied and the step died after three attempts. Exclusivity now lives on
/// the forbidden channel (must-not) with explicit permission for bystanders, and must-include carries only the positive
/// half (the intimacy belongs to the pair). These tests pin all three properties the fix depends on.
/// </summary>
public sealed class ExclusivePairContractTests
{
    private const string PairProhibition = "No other character touches either of them";

    /// <summary>
    /// (a) A public-room rung with bystanders present and the pair touching only each other PASSES. This is the scene
    /// the live verifier rejected, and it must stay writable: a low rung happens where the party happens.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - the ladder contract split is retired; the acts carry exclusivePair")]
    public void PublicRoomLadderScene_WithBystandersPresent_AndOnlyThePairTouching_Passes()
    {
        var (_, positions) = Ladder1a();
        var scene =
            "<public>The party went on around them in the front room, glasses clinking and laughter rising, and Priya "
            + "and Dana watched from the sofa as Becky and Dean stood close by the window. Dean's fingers found Becky's "
            + "wrist and stayed there; she turned her hand and held his, and neither of them looked away. The room was "
            + "full of people and the charged moment belonged to the two of them alone.</public>";

        var violations = VerifyScene(positions, scene);

        Assert.Empty(violations);
    }

    /// <summary>
    /// (b) A scene in which ANOTHER character touches her is forbidden content. It must fail on the must-not channel
    /// (<c>mustNotPresent</c>), not be silently accepted just because the pair's own positive clause is present.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - the ladder contract split is retired; the acts carry exclusivePair")]
    public void AnotherCharacterTouchingHer_IsForbiddenContent()
    {
        var (_, positions) = Ladder1a();
        // Every content word of the prohibition is present, so the deterministic every-word mirror check fires; the
        // scene is exactly the violation (a third party takes part) rather than an unrelated coincidence.
        var scene =
            "<public>Priya is another character at this party, and she touches Becky's wrist. She joins in with the "
            + "pair and takes part, while the others present watch and do not look away.</public>";

        var violations = VerifyScene(positions, scene);

        var forbidden = Assert.Single(
            violations.Where(violation =>
                violation.Class == VerificationClass.Commitment
                && violation.Evidence.StartsWith(VerificationKinds.MustNotPresent + ": ", StringComparison.Ordinal)));
        Assert.Contains(PairProhibition, forbidden.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// The generated contract names the pair positively in must-include and puts the absence in must-not, with the
    /// bystander permission on the same clause. This is the field split the fix is about, asserted on a real payload.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - the ladder contract split is retired; the acts carry exclusivePair")]
    public void LadderContract_SplitsTheDeclarationAcrossMustIncludeAndMustNot()
    {
        var (_, positions) = Ladder1a();
        foreach (var position in positions)
        {
            var mustInclude = string.Join(" ", position.Contract.MustInclude);
            Assert.Contains("the intimacy is between", mustInclude, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Becky", mustInclude, StringComparison.Ordinal);
            Assert.Contains("Dean", mustInclude, StringComparison.Ordinal);
            // A witness is allowed by design: the positive clause says so, and the prohibition repeats it, so a
            // watching husband is never forbidden by the pair-only rule.
            Assert.Contains("a witness may be present and may watch", mustInclude, StringComparison.Ordinal);
            Assert.DoesNotContain("no other", mustInclude, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => CatalogValidator.RequiresAbsenceOfOthers(clause));

            var prohibition = Assert.Single(
                position.Contract.MustNot,
                clause => clause.Contains(PairProhibition, StringComparison.Ordinal));
            Assert.Contains("others may be present and may watch", prohibition, StringComparison.Ordinal);
            Assert.Contains("or look away", prohibition, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// (c) A GENERAL guard, because this was a class of error rather than one clause: no must-include anywhere in the
    /// pack (storylet contract, per-rung set, or outcome contract) may require the absence of another character. The
    /// tempting old wording is the exact fixture, and a refusal clause stays legal so the guard is not over-broad.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - the ladder contract split is retired; the acts carry exclusivePair")]
    public void NoContractInThePack_PutsAnAbsenceIntoMustInclude()
    {
        var offenders = new List<string>();
        foreach (var (entryId, clauses) in PackMustIncludes())
        {
            foreach (var clause in clauses)
            {
                if (CatalogValidator.RequiresAbsenceOfOthers(clause))
                {
                    offenders.Add($"{entryId}: {clause}");
                }
            }
        }

        Assert.Empty(offenders);

        // The guard recognizes the live wording and the general shapes of the class.
        Assert.True(CatalogValidator.RequiresAbsenceOfOthers(
            "In this beat the two are Becky and Dean: the intimacy is theirs, no other character present takes either "
            + "part, and no other man touches her."));
        Assert.True(CatalogValidator.RequiresAbsenceOfOthers("nobody else is in the room"));
        Assert.True(CatalogValidator.RequiresAbsenceOfOthers("no one else may watch"));

        // A refusal is an EVENT (the attempt fails), and a self-directed negative is an event too: neither is the
        // bystander-absence class, and forbidding them would break the refusal branches the ladder depends on.
        Assert.False(CatalogValidator.RequiresAbsenceOfOthers(
            "The attempt IS made and it does not land: NO lips meet, and she turns her face away."));
        Assert.False(CatalogValidator.RequiresAbsenceOfOthers("No one moves for a while, and the room goes still."));
    }

    private static IReadOnlyList<VerificationViolation> VerifyScene(
        IReadOnlyList<PositionPlan> positions,
        string scene)
    {
        var policy = DramaVerifyFixtures.Policy();
        policy = policy with
        {
            // The seeded catalog leaves the any-word must-include term check off (it false-positives on ordinary
            // prose); the test verifies the same policy the live step used, not a stricter synthetic one.
            Deterministic = policy.Deterministic with { MustIncludeTermCheck = false, MustNotTermCheck = true },
        };

        return DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            positions,
            [],
            Presence(("becky", "Becky", true), ("dean", "Dean", true), ("priya", "Priya", true),
                ("dana", "Dana", true), ("host", "Host", true)),
            [],
            policy,
            DramaVerifyFixtures.Format,
            Scene: new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            ScenePositions: positions,
            SceneWordBand: new WordRange(1, 1000),
            BoundAgentIds: ["becky", "dean"],
            SceneLocationId: DramaFixtures.LivingRoom));
    }

    private static IReadOnlyList<AgentPresence> Presence(
        params (string AgentId, string DisplayName, bool Present)[] entries)
        => entries.Select(entry => new AgentPresence(entry.AgentId, entry.DisplayName, entry.Present)).ToList();

    /// <summary>
    /// The real <c>ladder.1a</c> payload from the committed pack, with the two rendering contracts the live step built:
    /// the wife's position and the other man's, whom the rung's <c>move_to</c> brings to her.
    /// </summary>
    private static (StoryletEntry Storylet, IReadOnlyList<PositionPlan> Positions) Ladder1a()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", "ladder.1a.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        var storylet = new StoryletEntry(entry.EntryId, 1, payload);

        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            ["becky"] = AgentControl.Engine,
            ["dean"] = AgentControl.Engine,
        };
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["becky"] = "Becky",
            ["dean"] = "Dean",
        };

        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Tempo(),
            "tempo.steady",
            Rung: 2,
            [],
            controls,
            names,
            Spouses: null,
            ArrivedAgentIds: ["dean"],
            SceneLocationLabel: "Living room"));

        return (storylet, contracts.Positions);
    }

    private static IEnumerable<(string EntryId, IReadOnlyList<string> Clauses)> PackMustIncludes()
    {
        var dir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        foreach (var file in Directory.EnumerateFiles(dir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.Storylet, StringComparison.Ordinal))
            {
                continue;
            }

            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (payload is not Storylet storylet)
            {
                continue;
            }

            yield return (entry.EntryId, storylet.Contract.MustInclude);
            if (storylet.Contract.MustIncludeByRung is { Count: > 0 } byRung)
            {
                foreach (var clauses in byRung.Values)
                {
                    yield return (entry.EntryId, clauses);
                }
            }

            foreach (var check in storylet.Checks)
            {
                foreach (var outcome in check.Outcomes)
                {
                    yield return (entry.EntryId, outcome.Contract.MustInclude);
                }
            }
        }
    }
}
