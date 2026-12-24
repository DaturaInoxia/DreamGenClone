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
    public void Drama_LiveNewSession_RequiresOneUnscriptedRun()
    {
        var command = Assert.IsType<DramaCommand>(HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--session", "source", "--runs", "1",
            "--max-steps", "40", "--live-new-session")));

        Assert.True(command.LiveNewSession);
        Assert.False(command.Scripted);
    }

    [Fact]
    public void Drama_LiveResume_ParsesAndCannotCombineWithNewSession()
    {
        var args = Args(
            "drama", "--source-db", "db.db", "--session", "existing", "--runs", "1",
            "--max-steps", "39", "--live-resume");
        var command = Assert.IsType<DramaCommand>(HarnessCommandLine.Parse(args));

        Assert.True(command.LiveResume);
        Assert.False(command.LiveNewSession);
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(args.Concat(["--live-new-session"]).ToArray()));
    }

    [Theory]
    [InlineData("2", "39", false)]
    [InlineData("1", "41", false)]
    [InlineData("1", "39", true)]
    public void Drama_LiveResume_RejectsUnsafeOptions(string runs, string steps, bool scripted)
    {
        var args = new List<string>
        {
            "drama", "--source-db", "db.db", "--session", "existing", "--runs", runs,
            "--max-steps", steps, "--live-resume",
        };
        if (scripted)
        {
            args.Add("--scripted");
        }

        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(args.ToArray()));
    }

    [Theory]
    [InlineData("2", "40", false)]
    [InlineData("1", "41", false)]
    [InlineData("1", "40", true)]
    public void Drama_LiveNewSession_RejectsUnsafeOptions(string runs, string steps, bool scripted)
    {
        var args = new List<string>
        {
            "drama", "--source-db", "db.db", "--session", "source", "--runs", runs,
            "--max-steps", steps, "--live-new-session",
        };
        if (scripted)
        {
            args.Add("--scripted");
        }

        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(args.ToArray()));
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

    // ── D-527 Phase 7 Slice 7B: fresh-genesis, cast/preset targeting, situation & compare CLI ────────────────────

    [Fact]
    public void DramaCreate_LiveFreshGenesisCastAndConcreteActorPresets_Parse()
    {
        var command = Assert.IsType<DramaCreateCommand>(HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "20", "--seed", "20261223",
            "--scenario", "The Party", "--live-fresh-genesis",
            "--add-other", "char.sam:location=living-room,origin=origin.wife-friend",
            "--remove-other", "old-man",
            "--actor-preset", "wife:personality=wife.uninhibited,sexualSelf=sexself.exhibitionist,vocal=3,explicit=2,adoration=Compare",
            "--actor-preset", "other:1:personality=om.experienced,vocal=2",
            "--actor-preset", "other:2:personality=om.dominant,sexualSelf=sexself.balanced,vocal=4,explicit=3,adoration=Adore,husbandRef=Claim",
            "--introduce-other", "5=char.marcus:personality=om.charmer,sexualSelf=sexself.balanced,origin=origin.wife-friend,location=living-room")));

        Assert.True(command.LiveFreshGenesis);
        Assert.Equal(1, command.Runs);
        Assert.NotNull(command.AddedOthers);
        var added = Assert.Single(command.AddedOthers!);
        Assert.Equal("char.sam", added.CharacterId);
        Assert.Equal("living-room", added.LocationId);
        Assert.Equal("origin.wife-friend", added.OriginTypeId);
        Assert.Equal(["old-man"], command.RemovedOthers);

        Assert.NotNull(command.ActorPresets);
        Assert.Equal(3, command.ActorPresets!.Count);
        Assert.Equal("wife", command.ActorPresets[0].Target);
        Assert.Equal("wife.uninhibited", command.ActorPresets[0].PersonalityPresetId);
        Assert.Equal(3, command.ActorPresets[0].SpeechVocal);
        Assert.Equal(2, command.ActorPresets[0].SpeechExplicit);
        Assert.Equal(DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.SpeechAdoration.Compare, command.ActorPresets[0].SpeechAdoration);

        Assert.Equal("other:1", command.ActorPresets[1].Target);
        Assert.Equal("om.experienced", command.ActorPresets[1].PersonalityPresetId);

        Assert.Equal("other:2", command.ActorPresets[2].Target);
        Assert.Equal("om.dominant", command.ActorPresets[2].PersonalityPresetId);
        Assert.Equal(DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.SpeechHusbandReference.Claim, command.ActorPresets[2].SpeechHusbandReference);

        Assert.NotNull(command.Introductions);
        var intro = Assert.Single(command.Introductions!);
        Assert.Equal(5, intro.StepIndex);
        Assert.Equal("char.marcus", intro.CharacterId);
        Assert.Equal("om.charmer", intro.PersonalityPresetId);
        Assert.Equal("sexself.balanced", intro.SexualSelfPresetId);
        Assert.Equal("origin.wife-friend", intro.OriginTypeId);
        Assert.Equal("living-room", intro.LocationId);
        Assert.False(intro.OffStage);
    }

    [Fact]
    public void DramaCreate_ActorPreset_SupportsConcreteGuidTarget()
    {
        var guid = "4684be8f-73d4-4599-bd9b-3369eddba7d3";
        var command = Assert.IsType<DramaCreateCommand>(HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5",
            "--actor-preset", $"{guid}:personality=om.dominant,husbandRef=Mention")));

        var spec = Assert.Single(command.ActorPresets!);
        Assert.Equal(guid, spec.Target);
        Assert.Equal("om.dominant", spec.PersonalityPresetId);
        Assert.Equal(DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.SpeechHusbandReference.Mention, spec.SpeechHusbandReference);
    }

    [Theory]
    [InlineData("other:personality=om.experienced")]
    [InlineData("other:0:personality=om.experienced")]
    [InlineData("other:10:personality=om.experienced")]
    [InlineData("other:1:")]
    [InlineData("wife:unknownKey=foo")]
    [InlineData("wife:vocal=6")]
    [InlineData("wife:explicit=4")]
    [InlineData("wife:adoration=2")]
    [InlineData("other:1:husbandRef=Bogus")]
    [InlineData("wife:personality=a,personality=b")]
    public void DramaCreate_MalformedActorPreset_Throws(string spec)
    {
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5",
            "--actor-preset", spec)));
    }

    [Fact]
    public void DramaCreate_LiveFreshGenesis_RejectsUnsafeRunsStepsOrStoryletPins()
    {
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "10", "--runs", "2", "--live-fresh-genesis")));
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "41", "--live-fresh-genesis")));
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "10", "--live-fresh-genesis",
            "--pin-storylet", "3=act.touch")));
    }

    [Theory]
    [InlineData("char.sam:")]
    [InlineData(":location=living-room")]
    [InlineData("char.sam:bogus=1")]
    [InlineData("char.sam:location=a,location=b")]
    public void DramaCreate_MalformedAddOther_Throws(string spec)
    {
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5",
            "--add-other", spec)));
    }

    [Theory]
    [InlineData("0=char.sam:personality=om.charmer")]
    [InlineData("notanint=char.sam")]
    [InlineData("3=")]
    [InlineData("3=char.sam:bogus=1")]
    [InlineData("3=char.sam:offStage=true,location=living-room")]
    public void DramaCreate_MalformedIntroduceOther_Throws(string spec)
    {
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5",
            "--introduce-other", spec)));
    }

    [Fact]
    public void Drama_LiveFreshGenesis_ParsesAndEnforcesGuards()
    {
        var command = Assert.IsType<DramaCommand>(HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--live-fresh-genesis", "--scenario", "The Party",
            "--seed", "42", "--max-steps", "15",
            "--actor-preset", "other:1:personality=om.experienced")));

        Assert.True(command.LiveFreshGenesis);
        Assert.Equal("The Party", command.Scenario);
        Assert.Equal(42L, command.Seed);
        Assert.Equal(1, command.Runs);
        Assert.Equal(15, command.MaxSteps);
        Assert.Single(command.ActorPresets!);

        // Rejects missing --scenario, combining with --session, or combining with --live-new-session / --scripted.
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--live-fresh-genesis", "--max-steps", "10")));
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--live-fresh-genesis", "--scenario", "The Party", "--session", "s1", "--max-steps", "10")));
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--live-fresh-genesis", "--live-new-session", "--scenario", "The Party", "--max-steps", "10")));
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama", "--source-db", "db.db", "--live-fresh-genesis", "--scripted", "--scenario", "The Party", "--max-steps", "10")));
    }

    [Fact]
    public void DramaSituation_ParsesAndValidatesCaseIdsAndPinnedSessionRequirement()
    {
        var cmd = Assert.IsType<DramaSituationCommand>(HarnessCommandLine.Parse(Args(
            "drama-situation", "--source-db", "db.db", "--case", "sit.watchful-husband",
            "--max-steps", "20", "--seed", "99", "--live", "--out", "out")));

        Assert.Equal("drama-situation", cmd.Name);
        Assert.Equal("sit.watchful-husband", cmd.CaseId);
        Assert.Equal(20, cmd.MaxSteps);
        Assert.Equal(99L, cmd.Seed);
        Assert.True(cmd.Live);
        Assert.Equal("out", cmd.Out);

        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-situation", "--source-db", "db.db", "--case", "sit.nonexistent", "--max-steps", "10", "--out", "out")));
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-situation", "--source-db", "db.db", "--case", "sit.pinned-genesis-regression", "--max-steps", "10", "--out", "out")));
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-situation", "--source-db", "db.db", "--case", "sit.oblivious-husband", "--max-steps", "41", "--live", "--out", "out")));
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-situation", "--source-db", "db.db", "--case", "sit.pinned-genesis-regression", "--session", "src-1", "--max-steps", "10", "--live", "--scripted", "--out", "out")));

        // Only sit.pinned-genesis-regression allows --scripted; fresh-genesis cases must reject it!
        var scriptedPinned = Assert.IsType<DramaSituationCommand>(HarnessCommandLine.Parse(Args(
            "drama-situation", "--source-db", "db.db", "--case", "sit.pinned-genesis-regression",
            "--session", "src-1", "--max-steps", "10", "--scripted", "--out", "out")));
        Assert.True(scriptedPinned.Scripted);
        Assert.Equal("src-1", scriptedPinned.Session);

        var freshScriptedEx = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-situation", "--source-db", "db.db", "--case", "sit.oblivious-husband", "--max-steps", "10", "--scripted", "--out", "out")));
        Assert.Contains("--scripted", freshScriptedEx.Message, StringComparison.Ordinal);
        Assert.Contains("sit.pinned-genesis-regression", freshScriptedEx.Message, StringComparison.Ordinal);

        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-situation", "--source-db", "db.db", "--case", "sit.group-two-men-start", "--max-steps", "10", "--scripted", "--out", "out")));
    }

    [Fact]
    public void DramaCompare_ParsesAndRejectsIdenticalOrAmbiguousSpecs()
    {
        var cmd = Assert.IsType<DramaCompareCommand>(HarnessCommandLine.Parse(Args(
            "drama-compare", "--source-db", "db.db", "--scenario", "The Party", "--seed", "77", "--max-steps", "15",
            "--actor", "husband",
            "--preset-a", "husband.oblivious",
            "--preset-b", "personality=husband.watchful,sexualSelf=sexself.voyeur",
            "--actor-preset", "wife:personality=wife.uninhibited",
            "--add-other", "char.sam:location=living-room",
            "--out", "out")));

        Assert.Equal("drama-compare", cmd.Name);
        Assert.Equal("husband", cmd.ActorTarget);
        Assert.Equal("husband.oblivious", cmd.PresetA.PersonalityPresetId);
        Assert.Equal("husband.watchful", cmd.PresetB.PersonalityPresetId);
        Assert.Equal("sexself.voyeur", cmd.PresetB.SexualSelfPresetId);
        Assert.Equal(77L, cmd.Seed);
        Assert.Single(cmd.ActorPresets!);
        Assert.Single(cmd.AddedOthers!);

        // Identical A/B rejected.
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-compare", "--source-db", "db.db", "--seed", "77", "--max-steps", "10",
            "--actor", "husband", "--preset-a", "husband.oblivious", "--preset-b", "husband.oblivious", "--out", "out")));
        // Bare 'other' actor rejected.
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-compare", "--source-db", "db.db", "--seed", "77", "--max-steps", "10",
            "--actor", "other", "--preset-a", "om.nice-guy", "--preset-b", "om.dominant", "--out", "out")));
        // Shared --actor-preset colliding with --actor rejected.
        Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-compare", "--source-db", "db.db", "--seed", "77", "--max-steps", "10",
            "--actor", "husband", "--preset-a", "husband.oblivious", "--preset-b", "husband.watchful",
            "--actor-preset", "husband:sexualSelf=sexself.balanced", "--out", "out")));
        // --scripted rejected explicitly on drama-compare (creates fresh genesis via live LLM).
        var compareScriptedEx = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(Args(
            "drama-compare", "--source-db", "db.db", "--seed", "77", "--max-steps", "10",
            "--actor", "husband", "--preset-a", "husband.oblivious", "--preset-b", "husband.watchful",
            "--scripted", "--out", "out")));
        Assert.Contains("--scripted", compareScriptedEx.Message, StringComparison.Ordinal);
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
