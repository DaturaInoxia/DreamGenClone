using System.Text.Json;

namespace DreamGenClone.SessionHarness.Reporting;

/// <summary>A model's dated price per 1M tokens. Missing model -> no price (never guessed).</summary>
internal sealed record ModelPrice(decimal InputPerMillion, decimal OutputPerMillion);

/// <summary>Dated model price table from <c>tools/drama-harness/pricing.json</c>.</summary>
internal sealed class PricingTable
{
    private readonly IReadOnlyDictionary<string, ModelPrice> _prices;

    internal PricingTable(IReadOnlyDictionary<string, ModelPrice> prices)
        => _prices = new Dictionary<string, ModelPrice>(prices, StringComparer.OrdinalIgnoreCase);

    internal ModelPrice? PriceFor(string modelIdentifier)
        => _prices.TryGetValue(modelIdentifier, out var price) ? price : null;

    internal static PricingTable Load(string json)
    {
        var root = JsonDocument.Parse(json).RootElement;
        var prices = new Dictionary<string, ModelPrice>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in root.GetProperty("models").EnumerateObject())
        {
            var input = prop.Value.GetProperty("input").GetDecimal();
            var output = prop.Value.GetProperty("output").GetDecimal();
            prices[prop.Name] = new ModelPrice(input, output);
        }

        return new PricingTable(prices);
    }
}

/// <summary>Pure metrics. Reported for visibility; pass/fail lives in the gate checks, not here.</summary>
internal static class MetricsCalculator
{
    /// <summary>Nearest-rank percentile (1-indexed rank = ceil(p * n)).</summary>
    internal static long Percentile(IReadOnlyList<long> values, double percentile)
    {
        if (values.Count == 0)
        {
            throw new ArgumentException("Cannot compute a percentile over an empty list.", nameof(values));
        }

        if (percentile <= 0 || percentile > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(percentile), percentile, "Percentile must be in (0, 1].");
        }

        var sorted = values.OrderBy(v => v).ToList();
        var rank = (int)Math.Ceiling(percentile * sorted.Count);
        return sorted[rank - 1];
    }

    /// <summary>Character/4 token estimate, labelled "estimated" by callers.</summary>
    internal static int EstimatedTokens(int characters) => characters / 4;

    /// <summary>Cost in USD for a completion, or null when the model has no dated price (never guessed).</summary>
    internal static decimal? EstimatedCost(int inputChars, int outputChars, ModelPrice? price)
    {
        if (price is null)
        {
            return null;
        }

        var inputTokens = EstimatedTokens(inputChars);
        var outputTokens = EstimatedTokens(outputChars);
        return (inputTokens / 1_000_000m * price.InputPerMillion)
             + (outputTokens / 1_000_000m * price.OutputPerMillion);
    }

    /// <summary>Distinct phase sequences / total runs.</summary>
    internal static double Diversity(IReadOnlyList<IReadOnlyList<string>> phaseSequences)
    {
        if (phaseSequences.Count == 0)
        {
            return 0;
        }

        var distinct = phaseSequences
            .Select(s => string.Join("->", s))
            .Distinct(StringComparer.Ordinal)
            .Count();
        return (double)distinct / phaseSequences.Count;
    }

    /// <summary>Number of refusal markers (case-insensitive substring) present in the text.</summary>
    internal static int CountRefusalMarkers(string text, IReadOnlyList<string> markers)
        => markers.Count(marker => text.Contains(marker, StringComparison.OrdinalIgnoreCase));
}
