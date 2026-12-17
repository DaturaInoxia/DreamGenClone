using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DramaConfigurationException = DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-379B: the per-kind packet resolves exactly ONE cell, and that cell supplies one budget AND one finish behavior.
/// There is no Ordinary fallback, no first-row default, and no ranking: a missing packet, a selector that names no
/// cell, and a cell that disagrees with its packet are named DRAMA-CFG-002 diagnostics.
/// </summary>
public sealed class ActBudgetPolicyTableTests
{
    private static readonly ActBudgetPolicyTable Table = DramaFixtures.BudgetPolicyTable();

    [Fact]
    public void ThePacket_SelectsExactlyItsOwnCell()
    {
        var selection = Table.Resolve(ActSituationKind.Brief);

        Assert.Equal("budgetpacket.brief", selection.PacketId);
        Assert.Equal("actbudget.brief.ordinary", selection.PolicyId);
        Assert.Equal(ActSituationKind.Brief, selection.SituationKind);
        Assert.Equal(DurationIntentKind.Ordinary, selection.DurationIntent);
        Assert.Equal(2, selection.ActBudget);
        Assert.True(selection.FinishAllowed);
        Assert.Contains("budgetpacket.brief", selection.BudgetReason, StringComparison.Ordinal);
        Assert.Contains("actbudget.brief.ordinary", selection.BudgetReason, StringComparison.Ordinal);
    }

    [Fact]
    public void EachKind_ResolvesItsOwnCell_ToOneBudgetAndOneFinishBehavior()
    {
        var brief = Table.Resolve(ActSituationKind.Brief);
        Assert.Equal(2, brief.ActBudget);
        Assert.True(brief.FinishAllowed);

        var privateRendezvous = Table.Resolve(ActSituationKind.Private);
        Assert.Equal(3, privateRendezvous.ActBudget);
        Assert.True(privateRendezvous.FinishAllowed);

        var facade = Table.Resolve(ActSituationKind.Facade);
        Assert.Equal(2, facade.ActBudget);
        Assert.True(facade.FinishAllowed);

        var open = Table.Resolve(ActSituationKind.Open);
        Assert.Equal(0, open.ActBudget);
        Assert.False(open.FinishAllowed);
    }

    [Fact]
    public void TheSelector_ChoosesTheCell_AnotherCellIsNeverFallenBackTo()
    {
        // The Brief packet's selector moved to the urgent cell: the ordinary cell — whose start-rung mode differs —
        // must not be answered for it, and neither may "first row" or any ranked choice.
        var table = ActBudgetPolicyTable.From(
            DramaFixtures.BudgetPolicies()
                .Where(pair => pair.Id is "actbudget.brief.urgent" or "actbudget.brief.ordinary")
                .ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal),
            new Dictionary<string, ActBudgetPolicyPacket>
            {
                ["budgetpacket.brief"] = new(
                    "budgetpacket.brief",
                    ActSituationKind.Brief,
                    ["actbudget.brief.urgent", "actbudget.brief.ordinary"],
                    "actbudget.brief.urgent"),
            });

        var selection = table.Resolve(ActSituationKind.Brief);
        Assert.Equal("actbudget.brief.urgent", selection.PolicyId);
        Assert.Equal(StartRungMode.Any, selection.StartRungMode);
        Assert.NotEqual(StartRungMode.State, selection.StartRungMode);
    }

    [Fact]
    public void AKindWithoutAPacket_IsCfg002_NeverADefault()
    {
        // Only the Brief packet is authored: resolving any other kind must fail by name.
        var table = ActBudgetPolicyTable.From(
            DramaFixtures.BudgetPolicies()
                .Where(pair => pair.Payload.SituationKind == ActSituationKind.Brief)
                .ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal),
            new Dictionary<string, ActBudgetPolicyPacket>
            {
                ["budgetpacket.brief"] = new(
                    "budgetpacket.brief",
                    ActSituationKind.Brief,
                    ["actbudget.brief.urgent", "actbudget.brief.ordinary", "actbudget.brief.lingering"],
                    "actbudget.brief.ordinary"),
            });

        var error = Assert.Throws<DramaConfigurationException>(() => table.Resolve(ActSituationKind.Private));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Private", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ASelectorOutsideThePacket_IsRejectedAtBuild()
    {
        var error = Assert.Throws<DramaConfigurationException>(() => ActBudgetPolicyTable.From(
            DramaFixtures.BudgetPolicies().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal),
            new Dictionary<string, ActBudgetPolicyPacket>
            {
                ["budgetpacket.brief"] = new(
                    "budgetpacket.brief",
                    ActSituationKind.Brief,
                    ["actbudget.brief.urgent", "actbudget.brief.ordinary"],
                    "actbudget.private.ordinary"),
            }));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("defaultSelector", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACellOfAnotherKindInThePacket_IsRejectedAtBuild()
    {
        var error = Assert.Throws<DramaConfigurationException>(() => ActBudgetPolicyTable.From(
            DramaFixtures.BudgetPolicies().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal),
            new Dictionary<string, ActBudgetPolicyPacket>
            {
                ["budgetpacket.brief"] = new(
                    "budgetpacket.brief",
                    ActSituationKind.Brief,
                    ["actbudget.private.ordinary"],
                    "actbudget.private.ordinary"),
            }));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("actbudget.private.ordinary", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACellWhoseIdDisagreesWithItsAxes_IsRejectedAtBuild()
    {
        // The id is canonical ('actbudget.<kind>.<variation>'): a payload whose variation does not match the id it is
        // stored under cannot be read by kind, so the build refuses it by name.
        var cells = DramaFixtures.BudgetPolicies()
            .ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal);
        cells["actbudget.brief.ordinary"] = cells["actbudget.brief.ordinary"] with { Variation = "mid" };

        var error = Assert.Throws<DramaConfigurationException>(() => ActBudgetPolicyTable.From(
            cells,
            DramaFixtures.BudgetPolicyPackets().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal)));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("actbudget.brief.mid", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheResolver_NeverInventsANumber_TheCellOwnsTheBudgetWhole()
    {
        // The selected cell's budget is the answer as-authored; no window, no dyad reading and no band mapping may
        // enlarge it (the D-227 correction the design proves with the long-place Brief test at SceneBudget level).
        foreach (var kind in new[] { ActSituationKind.Brief, ActSituationKind.Private, ActSituationKind.Facade, ActSituationKind.Open })
        {
            var selection = Table.Resolve(kind);
            var cell = DramaFixtures.BudgetPolicies().Single(pair => pair.Id == selection.PolicyId).Payload;
            Assert.Equal(cell.ActBudget, selection.ActBudget);
            Assert.Equal(cell.FinishAllowed, selection.FinishAllowed);
        }
    }

    [Fact]
    public void APacketPayload_MissingAField_FailsSeed001()
    {
        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(
                CatalogKinds.ActBudgetPolicyPacket,
                "budgetpacket.brief",
                """{"id":"budgetpacket.brief","situationKind":"Brief","policyIds":["actbudget.brief.ordinary"]}"""));

        Assert.Contains("defaultSelector", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void APolicyPayload_WithTheDraftsAllowedBudgets_FailsSeed001()
    {
        // The draft's multi-candidate shape is gone: a payload that still carries allowedBudgets has no actBudget,
        // and the validator names the missing field instead of defaulting.
        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(
                CatalogKinds.ActBudgetPolicy,
                "actbudget.brief.mid",
                """{"id":"actbudget.brief.mid","situationKind":"Brief","durationIntent":"Ordinary","variation":"mid","allowedBudgets":[2,4],"startRungMode":"State","mayRouteToPrivate":true,"routeRequired":false,"privacyFloor":0}"""));

        Assert.Contains("actBudget", error.Message, StringComparison.Ordinal);
    }
}
