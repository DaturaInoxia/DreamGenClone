using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class SparkFormulasTests
{
    [Theory]
    [InlineData(true, "true", "Boolean")]
    [InlineData(false, "true", "Boolean")]
    [InlineData(true, "'not-a-number'", "String")]
    [InlineData(false, "'not-a-number'", "String")]
    public void Score_NonNumericFormulaFailsWithNamedConfigurationDiagnostic(
        bool wife, string expression, string resultType)
    {
        var formula = Formula(wife, expression);

        var error = Assert.Throws<DramaConfigurationException>(() => Score(formula, wife));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("test-family", error.Message);
        Assert.Contains(wife ? "WifeCel" : "HusbandCel", error.Message);
        Assert.Contains(expression, error.Message);
        Assert.Contains(resultType, error.Message);
    }

    [Theory]
    [InlineData(true, "0", 0)]
    [InlineData(false, "0", 0)]
    [InlineData(true, "-1", 0)]
    [InlineData(false, "-1", 0)]
    [InlineData(true, "2", 1)]
    [InlineData(false, "2", 1)]
    public void Score_NumericZeroAndClampingArePreserved(bool wife, string expression, int expected)
    {
        Assert.Equal((decimal)expected, Score(Formula(wife, expression), wife));
    }

    private static SparkFormula Formula(bool wife, string expression)
        => new("test-family", wife ? expression : "0", wife ? "0" : expression, false, "test");

    private static decimal Score(SparkFormula formula, bool wife)
    {
        var state = new FakeCelState();
        var bindings = new Dictionary<string, object>();
        return wife ? formula.WifeScore(state, bindings) : formula.HusbandScore(state, bindings);
    }
}
