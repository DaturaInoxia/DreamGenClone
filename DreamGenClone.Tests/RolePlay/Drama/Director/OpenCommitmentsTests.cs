using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-161 §6 B2/B3 (2026-12-02). Prose session <c>9373e52d</c> loaded a 2 a.m. appointment in step 5 and walked past it for
/// the rest of the night: nothing read the commitment, nothing made it due, and nothing ever closed it. These tests pin the
/// reader that fixes the first two: which commitments are open, when they fall due (the commit clock plus the authored band
/// offset), how they rank, and how a settlement closes exactly one of them.
/// </summary>
public sealed class OpenCommitmentsTests
{
    private static readonly CommitmentsSettings Settings = new(
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["soon"] = 90,
            ["later-tonight"] = 240,
            ["tomorrow"] = 720,
        },
        30,
        ["critical", "major", "minor"],
        2);

    [Fact]
    public void APromisedAppointment_IsOpenAndDueAtItsBand()
    {
        var state = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            facts:
            [
                DramaFixtures.MakeFact(
                    "test:planned",
                    OpenCommitments.PlannedFactType,
                    clockMinute: 120,
                    args:
                    [
                        ("a", (object)"dean"),
                        ("b", (object)"becky"),
                        ("when", (object)"two in the morning"),
                        ("what", (object)"meet alone in the kitchen"),
                        ("horizon", (object)"later-tonight"),
                        ("importance", (object)"critical"),
                    ]),
            ]);

        var open = Assert.Single(OpenCommitments.For(DramaFixtures.View(state), Settings));
        Assert.Equal("dean", open.AgentId);
        Assert.Equal("becky", open.AimedAtAgentId);
        Assert.Equal(120 + 240, open.DueMinute);

        Assert.Empty(OpenCommitments.Due(DramaFixtures.View(state), Settings, 200));
        Assert.Single(OpenCommitments.Due(DramaFixtures.View(state), Settings, 360));
    }

    [Fact]
    public void ASettlement_ClosesTheOldestOpenCommitmentOfThatPair()
    {
        var state = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            facts:
            [
                DramaFixtures.MakeFact("test:p1", OpenCommitments.PlannedFactType, 100,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("what", (object)"first"), ("horizon", (object)"soon"), ("importance", (object)"minor")]),
                DramaFixtures.MakeFact("test:p2", OpenCommitments.PlannedFactType, 110,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("what", (object)"second"), ("horizon", (object)"soon"), ("importance", (object)"minor")]),
                DramaFixtures.MakeFact("test:s1", OpenCommitments.SettledFactType, 120,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("outcome", (object)"kept")]),
            ]);

        var open = Assert.Single(OpenCommitments.For(DramaFixtures.View(state), Settings));
        Assert.Equal("second", open.What);
    }

    /// <summary>
    /// D-179 (2026-12-03, session <c>c8bc01b4</c> steps 8/10): the extractor re-stated one standing appointment as a
    /// second <c>planned</c> fact, in slightly different words, and the reader surfaced BOTH as due clauses in the same
    /// beat's contract. Operator ruling: the newest statement of a promise to the same person supersedes the older one.
    /// </summary>
    [Fact]
    public void AReStatedPromise_IsOneOpenCommitment_TheNewest()
    {
        var state = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            facts:
            [
                DramaFixtures.MakeFact("test:first", OpenCommitments.PlannedFactType, 100,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("what", (object)"meet in the bathroom off the hall"), ("horizon", (object)"soon"), ("importance", (object)"major")]),
                DramaFixtures.MakeFact("test:restated", OpenCommitments.PlannedFactType, 110,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("what", (object)"meet in the hall bathroom"), ("horizon", (object)"soon"), ("importance", (object)"critical")]),
            ]);

        var open = Assert.Single(OpenCommitments.For(DramaFixtures.View(state), Settings));
        Assert.Equal("test:restated", open.FactId);
        Assert.Equal("meet in the hall bathroom", open.What);
    }

    /// <summary>
    /// The settlement rule survives the collapse: a settlement written between the two statements still closes the
    /// commitment that was open WHEN IT WAS WRITTEN, and the promise made after it stays open.
    /// </summary>
    [Fact]
    public void ASettlement_StillClosesTheStatementThatWasOpenWhenItWasWritten()
    {
        var state = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            facts:
            [
                DramaFixtures.MakeFact("test:first", OpenCommitments.PlannedFactType, 100,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("what", (object)"meet in the bathroom off the hall"), ("horizon", (object)"soon"), ("importance", (object)"major")]),
                DramaFixtures.MakeFact("test:kept", OpenCommitments.SettledFactType, 105,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("outcome", (object)"kept")]),
                DramaFixtures.MakeFact("test:later", OpenCommitments.PlannedFactType, 110,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("what", (object)"meet in the hall bathroom"), ("horizon", (object)"soon"), ("importance", (object)"critical")]),
            ]);

        var open = Assert.Single(OpenCommitments.For(DramaFixtures.View(state), Settings));
        Assert.Equal("test:later", open.FactId);
    }

    [Fact]
    public void Rank_PutsImportanceBeforeTime()    {
        var later = new OpenCommitment("f1", "dean", "soon but minor", "becky", "soon", "minor", 100);
        var sooner = new OpenCommitment("f2", "dean", "later but critical", "becky", "later-tonight", "critical", 300);

        var ranked = OpenCommitments.Rank([later, sooner], Settings);

        Assert.Equal(["f2", "f1"], ranked.Select(commitment => commitment.FactId));
    }

    /// <summary>
    /// The vocabulary is required at write time; an absent or unknown band is a named configuration error, never a guessed
    /// due time (the old <c>intention.horizon</c> carried free text such as "tonight").
    /// </summary>
    [Fact]
    public void AnUnknownOrMissingHorizon_IsANamedConfigurationError()
    {
        var unknown = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            facts:
            [
                DramaFixtures.MakeFact("test:bad", OpenCommitments.PlannedFactType, 10,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("what", (object)"x"), ("horizon", (object)"tonight"), ("importance", (object)"minor")]),
            ]);
        var unknownError = Assert.Throws<DramaConfigurationException>(
            () => OpenCommitments.For(DramaFixtures.View(unknown), Settings));
        Assert.Contains("tonight", unknownError.Message, StringComparison.Ordinal);

        var missing = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            facts:
            [
                DramaFixtures.MakeFact("test:missing", OpenCommitments.PlannedFactType, 10,
                    [("a", (object)"dean"), ("b", (object)"becky"), ("what", (object)"x"), ("importance", (object)"minor")]),
            ]);
        var missingError = Assert.Throws<DramaConfigurationException>(
            () => OpenCommitments.For(DramaFixtures.View(missing), Settings));
        Assert.Contains("horizon", missingError.Message, StringComparison.Ordinal);
    }
}
