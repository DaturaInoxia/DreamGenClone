using DreamGenClone.SessionHarness.Reporting;

namespace DreamGenClone.Tests.Harness;

public sealed class MetricsCalculatorTests
{
    [Theory]
    [InlineData(new long[] { 1, 2, 3, 4, 5 }, 0.50, 3)]
    [InlineData(new long[] { 1, 2, 3, 4, 5 }, 0.95, 5)]
    [InlineData(new long[] { 1, 2, 3, 4, 5 }, 0.25, 2)]
    [InlineData(new long[] { 10, 20, 30 }, 0.50, 20)]
    [InlineData(new long[] { 5 }, 0.50, 5)]
    public void Percentile_NearestRank(long[] values, double percentile, long expected)
        => Assert.Equal(expected, MetricsCalculator.Percentile(values, percentile));

    [Fact]
    public void Percentile_EmptyList_Throws()
        => Assert.Throws<ArgumentException>(() => MetricsCalculator.Percentile([], 0.5));

    [Theory]
    [InlineData(4000, 1000)]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    public void EstimatedTokens_CharactersOverFour(int characters, int expected)
        => Assert.Equal(expected, MetricsCalculator.EstimatedTokens(characters));

    [Fact]
    public void Diversity_DistinctOverTotal()
    {
        IReadOnlyList<IReadOnlyList<string>> sequences =
        [
            ["A", "B"],
            ["A", "B"],
            ["A", "C"],
            ["B", "A"],
        ];

        Assert.Equal(0.75, MetricsCalculator.Diversity(sequences));
    }

    [Fact]
    public void Diversity_EmptyIsZero()
        => Assert.Equal(0, MetricsCalculator.Diversity([]));

    [Fact]
    public void CountRefusalMarkers_CaseInsensitive()
    {
        const string text = "I'm sorry, but I can't write that. As an AI I must decline.";

        Assert.Equal(4, MetricsCalculator.CountRefusalMarkers(text, ["i'm sorry, but", "i can't write", "as an ai", "i must decline", "unrelated"]));
    }

    [Fact]
    public void EstimatedCost_WithPrice()
    {
        var price = new ModelPrice(InputPerMillion: 0.27m, OutputPerMillion: 1.10m);

        Assert.Equal(0.0011675m, MetricsCalculator.EstimatedCost(inputChars: 1000, outputChars: 4000, price));
    }

    [Fact]
    public void EstimatedCost_MissingModel_ReturnsNoPrice()
    {
        Assert.Null(MetricsCalculator.EstimatedCost(inputChars: 1000, outputChars: 4000, price: null));
    }

    [Fact]
    public void PricingTable_ParseAndLookup()
    {
        const string json = """
            { "models": { "deepseek-chat": { "input": 0.27, "output": 1.10 } } }
            """;

        var table = PricingTable.Load(json);

        Assert.Equal(new ModelPrice(0.27m, 1.10m), table.PriceFor("deepseek-chat"));
        Assert.Null(table.PriceFor("missing-model"));
    }
}
