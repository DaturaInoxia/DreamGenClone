using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

public sealed class ScenarioCastValidatorTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public void Validate_AcceptsConfiguredCapacityWithinOneThroughNine(int capacity)
    {
        var setup = SetupWithOtherMen(capacity, capacity);

        var exception = Record.Exception(() => ScenarioCastValidator.Validate(setup, GenesisTestData.ScenarioId));

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_RejectsMissingCapacityWithConfigurationDiagnostic()
    {
        var setup = GenesisTestData.Setup() with { MaxOtherMen = null };

        var exception = Assert.Throws<DramaConfigurationException>(
            () => ScenarioCastValidator.Validate(setup, GenesisTestData.ScenarioId));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("Field='maxOtherMen'", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void Validate_RejectsCapacityOutsideOneThroughNine(int capacity)
    {
        var setup = GenesisTestData.Setup() with { MaxOtherMen = capacity };

        var exception = Assert.Throws<DramaConfigurationException>(
            () => ScenarioCastValidator.Validate(setup, GenesisTestData.ScenarioId));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("Field='maxOtherMen'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_RejectsOverCapacityCastWithoutTruncatingIt()
    {
        var setup = SetupWithOtherMen(otherManCount: 2, capacity: 1);

        var exception = Assert.Throws<DramaConfigurationException>(
            () => ScenarioCastValidator.Validate(setup, GenesisTestData.ScenarioId));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("2 other men", exception.Message, StringComparison.Ordinal);
        Assert.Contains("other-1, other-2", exception.Message, StringComparison.Ordinal);
        Assert.Contains("not truncated", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GenesisDraftBuilder_RejectsMissingScenarioCapacity()
    {
        var input = GenesisTestData.Input() with
        {
            Setup = GenesisTestData.Setup() with { MaxOtherMen = null },
        };

        var exception = Assert.Throws<DramaConfigurationException>(() => GenesisDraftBuilder.Build(input));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("Field='maxOtherMen'", exception.Message, StringComparison.Ordinal);
    }

    private static ScenarioSetup SetupWithOtherMen(int otherManCount, int capacity)
    {
        var setup = GenesisTestData.Setup();
        var cast = setup.Cast
            .Where(member => !DramaRoles.IsOtherMan(member.Role))
            .ToList();

        for (var index = 1; index <= otherManCount; index++)
        {
            cast.Add(new CastMember(
                $"other-{index}",
                $"Other {index}",
                $"char.other-{index}",
                index == 1 ? "other" : $"other{index}",
                CastControl.Engine,
                true,
                []));
        }

        return setup with
        {
            Cast = cast,
            MaxOtherMen = capacity,
        };
    }
}
