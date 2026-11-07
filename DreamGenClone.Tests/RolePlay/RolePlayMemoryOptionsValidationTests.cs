using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-171: the encounter-confidence thresholds have no code-level fallback. They must be configured (in (0, 1]) or
/// startup fails with a message that names the missing key. These tests exercise the exact registration
/// <c>Program.cs</c> uses, so a passing suite proves the fail-fast path is the one shared registration.
/// </summary>
public sealed class RolePlayMemoryOptionsValidationTests
{
    private const string StartKey = "RolePlayMemory:EncounterStartConfidenceThreshold";
    private const string EndKey = "RolePlayMemory:EncounterEndConfidenceThreshold";

    [Theory]
    [InlineData("0.70", "0.70")]
    [InlineData("1", "0.70")]
    [InlineData("0.70", "1")]
    public void ValidThresholds_Resolve(string start, string end)
    {
        var options = Resolve(start, end);

        Assert.Equal(decimal.Parse(start), options.EncounterStartConfidenceThreshold);
        Assert.Equal(decimal.Parse(end), options.EncounterEndConfidenceThreshold);
    }

    [Fact]
    public void StartMissing_FailsValidationNamingTheKey()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => Resolve(start: null, end: "0.70"));

        Assert.Contains("EncounterStartConfidenceThreshold", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EndMissing_FailsValidationNamingTheKey()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => Resolve(start: "0.70", end: null));

        Assert.Contains("EncounterEndConfidenceThreshold", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0", "0.70")]
    [InlineData("1.01", "0.70")]
    [InlineData("0.70", "0")]
    [InlineData("0.70", "1.01")]
    public void OutOfRangeThreshold_FailsValidation(string start, string end)
    {
        Assert.Throws<OptionsValidationException>(() => Resolve(start, end));
    }

    private static RolePlayMemoryOptions Resolve(string? start, string? end)
    {
        var values = new Dictionary<string, string?>();
        if (start is not null) values[StartKey] = start;
        if (end is not null) values[EndKey] = end;

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        RolePlayMemoryOptionsRegistration.Add(services, configuration);

        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<RolePlayMemoryOptions>>().Value;
    }
}
