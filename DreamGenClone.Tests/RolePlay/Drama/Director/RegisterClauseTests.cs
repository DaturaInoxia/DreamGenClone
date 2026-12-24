using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// B5 (2026-11-28, session 4b579265, `OM-FAMILY-DESIGN` section 4): the same move reads differently from a dominant man, a
/// charmer, an awkward man and a vulnerable one, and a clause that says only "he proposes" leaves the writer to invent the voice.
/// The register is resolved from the other man's own dimensions at plan time.
/// </summary>
public sealed class RegisterClauseTests
{
    [Fact]
    public void ADominantMan_SaysItPlainlyAndWaits()
    {
        var clause = RegisterClause.Of(Other(assertiveness: 80m, selfRegard: 70m, sexualConfidence: 70m));

        Assert.NotNull(clause);
        Assert.Contains("declarative", clause!, StringComparison.Ordinal);
        Assert.Contains("then waits", clause!, StringComparison.Ordinal);
    }

    [Fact]
    public void ACharmer_IsObliqueButUnmistakable()
    {
        var clause = RegisterClause.Of(Other(assertiveness: 55m, selfRegard: 40m, sexualConfidence: 40m));

        Assert.NotNull(clause);
        Assert.Contains("oblique but unmistakable", clause!, StringComparison.Ordinal);
    }

    [Fact]
    public void AVulnerableMan_PaysForIt()
    {
        var clause = RegisterClause.Of(Other(assertiveness: 35m, selfRegard: 60m, sexualConfidence: 40m));

        Assert.NotNull(clause);
        Assert.Contains("honest and exposed", clause!, StringComparison.Ordinal);
        Assert.Contains("costs him something", clause!, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAwkwardMan_FumblesIt()
    {
        var clause = RegisterClause.Of(Other(assertiveness: 20m, selfRegard: 20m, sexualConfidence: 20m, confidence: 20m));

        Assert.NotNull(clause);
        Assert.Contains("fumbled", clause!, StringComparison.Ordinal);
    }

    [Fact]
    public void FourDifferentMen_GetFourDifferentRegisters()
    {
        var registers = new[]
        {
            RegisterClause.Of(Other(assertiveness: 80m, selfRegard: 70m, sexualConfidence: 70m)),
            RegisterClause.Of(Other(assertiveness: 55m, selfRegard: 40m, sexualConfidence: 40m)),
            RegisterClause.Of(Other(assertiveness: 35m, selfRegard: 60m, sexualConfidence: 40m)),
            RegisterClause.Of(Other(assertiveness: 20m, selfRegard: 20m, sexualConfidence: 20m, confidence: 20m)),
        };

        Assert.Equal(4, registers.Distinct(StringComparer.Ordinal).Count());
        Assert.All(registers, register => Assert.NotNull(register));
    }

    [Fact]
    public void WhenNoOtherAgentIsPresent_ThereIsNoRegister()
    {
        Assert.Null(RegisterClause.Of(null));
    }

    [Fact]
    public void PresentManWithMissingDimension_FailsWithNamedConfigurationError()
    {
        var other = Other(assertiveness: 80m, selfRegard: 70m, sexualConfidence: 70m);
        other.Dims.Remove("disposition.assertiveness");

        var error = Assert.Throws<DramaConfigurationException>(() => RegisterClause.Of(other));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(other.AgentId, error.Message, StringComparison.Ordinal);
        Assert.Contains("disposition.assertiveness", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyTheSpokenOmActs_CarryARegister()
    {
        Assert.True(RegisterClause.Applies("om.proposition"));
        Assert.True(RegisterClause.Applies("om.claim"));
        Assert.False(RegisterClause.Applies("om.socialize"));
    }

    private static AgentRuntime Other(
        decimal assertiveness,
        decimal selfRegard,
        decimal sexualConfidence,
        decimal confidence = 55m)
        => new(
            "dean",
            DramaRoles.Other,
            AgentControl.Engine,
            Principal: false,
            DisplayName: "Dean",
            CharacterDefinitionId: null,
            LocationId: "living-room",
            Dims: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["disposition.assertiveness"] = assertiveness,
                ["disposition.selfRegard"] = selfRegard,
                ["sex.sexualConfidence"] = sexualConfidence,
                ["affect.confidence"] = confidence,
            },
            Enums: new SortedDictionary<string, string>(StringComparer.Ordinal),
            Desires: [],
            Fantasies: [],
            Limits: [],
            Attractions: [],
            TraitTags: []);
}
