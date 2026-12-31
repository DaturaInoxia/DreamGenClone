using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// D-618: a reason entry/exit may name the cast roles (e.g. <c>exists(fact('facilitated', {a: husband}))</c>). Genesis and
/// mid-session admission must bind them the way the runtime reason pass does, or session creation fails with
/// <c>DRAMA-CEL-003: unknown binding 'husband'</c>.
/// </summary>
public sealed class ReasonEntryRoleBindingsTests
{
    [Fact]
    public void Genesis_EvaluatesARoleNamingReasonEntry_WithTheCastRolesBound()
    {
        var reasons = new SortedDictionary<string, ReasonDefinition>(StringComparer.Ordinal)
        {
            ["reason.permission"] = new ReasonDefinition(
                "wife",
                "exists(fact('facilitated', {a: husband, b: 'wife'}))",
                "agent(self).disposition.conscience >= 60",
                [],
                "0"),
        };
        var input = GenesisTestData.Input() with { Reasons = reasons };

        var draft = GenesisDraftBuilder.Build(input);

        var seed = Assert.Single(draft.Seed.Reasons, reason => reason.ReasonId == "reason.permission");
        Assert.Equal(GenesisTestData.Becky, seed.AgentId);
        Assert.False(seed.Active);
    }
}
