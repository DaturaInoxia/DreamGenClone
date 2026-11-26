using DreamGenClone.SessionHarness;

namespace DreamGenClone.Tests.Harness;

public sealed class HarnessCommandLineTests
{
    private static string[] Args(params string[] args) => args;

    [Fact]
    public void Legacy_AllRequiredOptions_Parses()
    {
        var command = Assert.IsType<LegacyCommand>(HarnessCommandLine.Parse(Args(
            "legacy", "--source-db", "db.db", "--recipe", "recipe.json", "--runs", "3", "--max-steps", "30")));

        Assert.Equal("db.db", command.SourceDb);
        Assert.Equal("recipe.json", command.Recipe);
        Assert.Equal(3, command.Runs);
        Assert.Equal(30, command.MaxSteps);
        Assert.Null(command.JudgeTemperature);
        Assert.Null(command.Out);
    }

    [Fact]
    public void Legacy_OptionalOptions_AreParsed()
    {
        var command = Assert.IsType<LegacyCommand>(HarnessCommandLine.Parse(Args(
            "legacy", "--source-db", "db.db", "--recipe", "r.json", "--runs", "1", "--max-steps", "5",
            "--judge-temperature", "0.5", "--out", "C:\\out")));

        Assert.Equal(0.5m, command.JudgeTemperature);
        Assert.Equal("C:\\out", command.Out);
    }

    [Theory]
    [InlineData("--source-db")]
    [InlineData("--recipe")]
    [InlineData("--runs")]
    [InlineData("--max-steps")]
    public void Legacy_MissingRequiredOption_Throws(string missing)
    {
        var args = new[] { "legacy", "--source-db", "db.db", "--recipe", "r.json", "--runs", "1", "--max-steps", "5" };
        args = RemoveOption(args, missing);

        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(args));
        Assert.Contains(missing, ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0", "30")]
    [InlineData("3", "0")]
    public void Legacy_NonPositiveCount_Throws(string runs, string maxSteps)
    {
        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "legacy", "--source-db", "db.db", "--recipe", "r.json", "--runs", runs, "--max-steps", maxSteps)));

        Assert.Contains("positive integer", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void V1_AllRequiredOptions_Parses()
    {
        var command = Assert.IsType<V1Command>(HarnessCommandLine.Parse(Args(
            "v1", "--source-db", "db.db", "--fixtures", "fixtures", "--samples", "10", "--judge-temperature", "0")));

        Assert.Equal("db.db", command.SourceDb);
        Assert.Equal("fixtures", command.Fixtures);
        Assert.Equal(10, command.Samples);
        Assert.Equal(0m, command.JudgeTemperature);
        Assert.Null(command.Only);
        Assert.Null(command.Out);
    }

    [Fact]
    public void V1_OnlyOption_IsParsed()
    {
        var command = Assert.IsType<V1Command>(HarnessCommandLine.Parse(Args(
            "v1", "--source-db", "db.db", "--fixtures", "f", "--samples", "10", "--judge-temperature", "0",
            "--only", "covert-touch/not-noticed")));

        Assert.Equal("covert-touch/not-noticed", command.Only);
    }

    [Theory]
    [InlineData("--source-db")]
    [InlineData("--fixtures")]
    [InlineData("--samples")]
    [InlineData("--judge-temperature")]
    public void V1_MissingRequiredOption_Throws(string missing)
    {
        var args = new[] { "v1", "--source-db", "db.db", "--fixtures", "f", "--samples", "10", "--judge-temperature", "0" };
        args = RemoveOption(args, missing);

        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(args));
        Assert.Contains(missing, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Drama_AllRequiredOptions_Parses()
    {
        var command = Assert.IsType<DramaCommand>(HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--session", "session-1", "--runs", "2", "--max-steps", "12")));

        Assert.Equal("db.db", command.SourceDb);
        Assert.Equal("session-1", command.Session);
        Assert.Equal(2, command.Runs);
        Assert.Equal(12, command.MaxSteps);
        Assert.False(command.Scripted);
        Assert.Null(command.Out);
    }

    [Fact]
    public void Drama_ScriptedFlagAndOut_AreParsed()
    {
        var command = Assert.IsType<DramaCommand>(HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--session", "session-1", "--runs", "1", "--max-steps", "4",
            "--scripted", "--out", "C:\\out")));

        Assert.True(command.Scripted);
        Assert.Equal("C:\\out", command.Out);
    }

    [Fact]
    public void Drama_UnknownOption_Throws()
    {
        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--session", "s", "--runs", "1", "--max-steps", "4", "--bogus", "x")));

        Assert.Contains("--bogus", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--source-db")]
    [InlineData("--session")]
    [InlineData("--runs")]
    [InlineData("--max-steps")]
    public void Drama_MissingRequiredOption_Throws(string missing)
    {
        var args = new[] { "drama", "--source-db", "db.db", "--session", "s", "--runs", "1", "--max-steps", "4" };
        args = RemoveOption(args, missing);

        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(args));
        Assert.Contains(missing, ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0", "4")]
    [InlineData("1", "0")]
    public void Drama_NonPositiveCount_Throws(string runs, string maxSteps)
    {
        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--session", "s", "--runs", runs, "--max-steps", maxSteps)));

        Assert.Contains("positive integer", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownCommand_Throws()
    {
        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args("bogus")));
        Assert.Contains("bogus", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NoArgs_Throws()
    {
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Array.Empty<string>()));
    }

    [Fact]
    public void OptionWithoutValue_Throws()
    {
        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "legacy", "--source-db", "db.db", "--recipe", "r.json", "--runs", "1", "--max-steps")));

        Assert.Contains("--max-steps", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaCreate_RequiredOptions_DefaultsToThePartyAndOneRun()
    {
        var command = Assert.IsType<DramaCreateCommand>(HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "C:\\out", "--max-steps", "25")));

        Assert.Equal("db.db", command.SourceDb);
        Assert.Equal("C:\\out", command.Out);
        Assert.Equal(25, command.MaxSteps);
        Assert.Equal(1, command.Runs);
        Assert.Equal("The Party", command.Scenario);
        Assert.Null(command.Seed);
        Assert.Null(command.WifePersonality);
        Assert.Null(command.WifeSexualSelf);
        Assert.Empty(command.WifeDimensions);
    }

    [Fact]
    public void DramaCreate_ProfileOverridesAndSeed_Parse()
    {
        var command = Assert.IsType<DramaCreateCommand>(HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "25", "--runs", "3",
            "--seed", "20261118", "--scenario", "a3f6e87d-a6b0-4161-9888-efec7db35039",
            "--wife-personality", "wife.uninhibited", "--wife-sexual-self", "sexself.high-libido")));

        Assert.Equal(3, command.Runs);
        Assert.Equal(20261118L, command.Seed);
        Assert.Equal("a3f6e87d-a6b0-4161-9888-efec7db35039", command.Scenario);
        Assert.Equal("wife.uninhibited", command.WifePersonality);
        Assert.Equal("sexself.high-libido", command.WifeSexualSelf);
    }

    [Fact]
    public void DramaCreate_RepeatableDimensionPin_ParsesEveryValue()
    {
        var command = Assert.IsType<DramaCreateCommand>(HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5",
            "--wife-dimension", "disposition.conscience=95",
            "--wife-dimension", "sex.libido=12.5",
            "--wife-dimension", "disposition.boundaryFirmness=-1")));

        Assert.Equal(3, command.WifeDimensions.Count);
        Assert.Equal(new DramaDimensionPin("disposition.conscience", 95m), command.WifeDimensions[0]);
        Assert.Equal(new DramaDimensionPin("sex.libido", 12.5m), command.WifeDimensions[1]);
        Assert.Equal(new DramaDimensionPin("disposition.boundaryFirmness", -1m), command.WifeDimensions[2]);
    }

    [Theory]
    [InlineData("disposition.conscience")]
    [InlineData("=95")]
    [InlineData("disposition.conscience=ninety")]
    public void DramaCreate_MalformedDimensionPin_Throws(string value)
    {
        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5",
            "--wife-dimension", value)));

        Assert.Contains("--wife-dimension", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaCreate_UnknownOption_Throws()
    {
        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5", "--bogus", "x")));

        Assert.Contains("--bogus", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--source-db")]
    [InlineData("--out")]
    [InlineData("--max-steps")]
    public void DramaCreate_MissingRequiredOption_Throws(string missing)
    {
        var args = new[]
        {
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5",
        };
        args = RemoveOption(args, missing);

        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(args));
        Assert.Contains(missing, ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void DramaCreate_NonPositiveCounts_Throw(string value)
    {
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", value)));
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5", "--runs", value)));
    }

    [Fact]
    public void DramaCreate_RepeatedSingleValueOption_Throws()
    {
        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--source-db", "other.db", "--out", "out", "--max-steps", "5")));

        Assert.Contains("--source-db", ex.Message, StringComparison.Ordinal);
    }

    private static string[] RemoveOption(string[] args, string option)
    {
        var list = args.ToList();
        var index = list.IndexOf(option);
        if (index >= 0 && index + 1 < list.Count)
        {
            list.RemoveAt(index);      // the option
            list.RemoveAt(index);      // its value
        }

        return list.ToArray();
    }
}
