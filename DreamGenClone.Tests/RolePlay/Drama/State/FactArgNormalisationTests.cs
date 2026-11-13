using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.State;

/// <summary>
/// DATA-MODEL 6.3 keeps a fact argument to a string or a decimal. A journal or snapshot delivers those as
/// <see cref="JsonElement"/> nodes; <see cref="DramaState.NormaliseFactArgs"/> turns String and Number back into their
/// data-model values, and refuses True, False, and Null with a message naming the fact type and argument instead of a
/// downstream "got a JsonElement". The extraction commit gate does the same for a claim that arrives untyped from any
/// client implementation: it discards it with a recorded reason rather than committing it.
/// </summary>
public sealed class FactArgNormalisationTests
{
    private const string FactType = "wife-desire-others";

    private static object Json(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static Fact FactWith(object value)
        => new(
            "genesis:0002:wife-desire-others(agent=becky,secret=...)",
            FactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["agent"] = "becky",
                ["secret"] = value,
            },
            FactProvenance.Prose,
            "Backstory",
            true,
            0,
            0,
            false,
            null,
            null);

    [Fact]
    public void NormaliseFactArgs_StringNode_BecomesAString()
    {
        var fact = DramaState.NormaliseFactArgs(FactWith(Json("\"a secret\"")));

        var value = Assert.IsType<string>(fact.Args["secret"]);
        Assert.Equal("a secret", value);
    }

    [Fact]
    public void NormaliseFactArgs_NumberNode_BecomesADecimal()
    {
        var fact = DramaState.NormaliseFactArgs(FactWith(Json("2.5")));

        var value = Assert.IsType<decimal>(fact.Args["secret"]);
        Assert.Equal(2.5m, value);
    }

    [Theory]
    [InlineData("true", "true")]
    [InlineData("false", "false")]
    [InlineData("null", "null")]
    public void NormaliseFactArgs_BooleanOrNullNode_ThrowsNamingTheFactTypeAndArg(string node, string observed)
    {
        var exception = Assert.Throws<DramaConfigurationException>(
            () => DramaState.NormaliseFactArgs(FactWith(Json(node))));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains(FactType, exception.Message, StringComparison.Ordinal);
        Assert.Contains("secret", exception.Message, StringComparison.Ordinal);
        Assert.Contains(observed, exception.Message, StringComparison.Ordinal);
        Assert.Contains("journal", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ExtractFactArgs_BooleanJsonElement_IsDiscardedWithTheFactTypeAndArgRatherThanCommitted()
    {
        var valid = new ExtractedFact(
            "becky",
            "saw",
            FactProvenance.Prose,
            "Public",
            null,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "becky" },
            0.8m,
            "She holds his gaze");
        var invalid = valid with
        {
            Args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "becky",
                ["secret"] = Json("true"),
            },
        };

        var discarded = new List<ExtractionDiscard>();
        var accepted = ExtractionFactArgs.Validate([valid, invalid], discarded);

        var fact = Assert.Single(accepted);
        Assert.Equal("saw", fact.FactTypeId);
        var discard = Assert.Single(discarded);
        Assert.Equal("saw", discard.FactTypeId);
        Assert.Contains("secret", discard.Reason, StringComparison.Ordinal);
        Assert.Contains("boolean (true)", discard.Reason, StringComparison.Ordinal);
        Assert.Contains("extraction", discard.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void CoercingABooleanToText_IsUnsafeForCelMatching_AndConflatesPropositionKeys()
    {
        var booleanArgs = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["flag"] = true };
        var textArgs = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["flag"] = "true" };

        // The proposition key formats a bool and the string "true" identically, so it cannot distinguish them; a belief
        // keyed either way collides with the other.
        Assert.Equal(
            CelFunctions.PropositionKey("x", booleanArgs),
            CelFunctions.PropositionKey("x", textArgs));

        // CEL fact matching does distinguish them (StateCelView.QueryFacts compares args with Equals), so a pattern
        // {flag: true} does not match a fact whose arg is the string "true" - coercing true to "true" would make the
        // same logical fact stop matching its own pattern.
        var state = new FakeCelState();
        state.AddFact("x", textArgs, 0);
        Assert.Empty(state.QueryFacts(new FactPattern("x", booleanArgs)));

        state.AddFact("x", booleanArgs, 0);
        Assert.Single(state.QueryFacts(new FactPattern("x", booleanArgs)));
    }

    [Fact]
    public void GenesisValues_BooleanArg_IsRejectedNamingTheFactTypeAndArg()
    {
        var exception = Assert.Throws<DramaConfigurationException>(
            () => GenesisValues.Normalize(
                Json("true"),
                $"Proposed backstory fact of type '{FactType}'",
                "secret"));

        Assert.Equal("GEN-007", exception.Code);
        Assert.Contains(FactType, exception.Message, StringComparison.Ordinal);
        Assert.Contains("secret", exception.Message, StringComparison.Ordinal);
        Assert.Contains("boolean (true)", exception.Message, StringComparison.Ordinal);
        Assert.Contains("genesis", exception.Message, StringComparison.Ordinal);
    }
}
