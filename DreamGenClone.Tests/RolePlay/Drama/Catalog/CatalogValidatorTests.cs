using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Tests.RolePlay.Drama.Catalog;

public sealed class CatalogValidatorTests
{
    private static void Validate(params CatalogEntryPayload[] entries)
        => CatalogValidator.Validate(entries);

    private static CatalogEntryPayload Entry(string kind, string entryId, object payload, string sourceJson = "")
        => new(kind, entryId, sourceJson, payload);

    private static Storylet WorldStorylet() => new(
        new StoryletInitiator(null, true),
        null,
        Array.Empty<StoryletRole>(),
        "true",
        "0",
        Array.Empty<string>(),
        Array.Empty<StoryletCheck>(),
        Array.Empty<string>(),
        new StoryletContract(Array.Empty<string>(), Array.Empty<string>(), "stop", Array.Empty<CovertAction>()),
        "tempo.t",
        new MinuteRange(10, 30),
        new MinuteRange(0, 0),
        new IntensityBand(1, 1),
        new StoryletCooldown(0, null, new StoryletScope()),
        Array.Empty<StoryletMilestone>(),
        null);

    private static Storylet RoleStorylet(string role) => new(
        new StoryletInitiator(role, null),
        new StoryletIntention("true", "0.5"),
        Array.Empty<StoryletRole>(),
        "true",
        "0",
        Array.Empty<string>(),
        Array.Empty<StoryletCheck>(),
        Array.Empty<string>(),
        new StoryletContract(Array.Empty<string>(), Array.Empty<string>(), "stop", Array.Empty<CovertAction>()),
        "tempo.t",
        new MinuteRange(10, 30),
        new MinuteRange(0, 0),
        new IntensityBand(1, 1),
        new StoryletCooldown(0, null, new StoryletScope()),
        Array.Empty<StoryletMilestone>(),
        null);

    private static CharacterPreset EmptyPreset(PresetLayer layer) => new(
        layer,
        Array.Empty<string>(),
        Array.Empty<DimensionRange>(),
        null,
        null,
        null,
        null,
        null,
        null,
        null);

    private static CharacterDefinition Character(string entryId, string personalityPreset, string sexualSelfPreset, IReadOnlyList<string> hardLimits) => new(
        new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, null),
        new CharacterPresets(
            new PresetOptions(new[] { new PresetOption(personalityPreset, 1m) }),
            new PresetOptions(new[] { new PresetOption(sexualSelfPreset, 1m) }),
            null),
        null,
        hardLimits,
        Array.Empty<PropositionSeed>(),
        "voice",
        Description: null,
        PhysicalAttributes: null,
        BaseStats: null);

    private static RoleDefinition Role(string roleId) => new(
        roleId,
        new[] { "agenda:a", "agenda:b" },
        Array.Empty<string>(),
        new[] { PresetLayer.Personality },
        Array.Empty<DimensionRange>());

    private static TimeframeProfile Timeframe() => new(
        new TimeOfDay(0, 600),
        240,
        EndBehavior.Close,
        Array.Empty<IntensityEnvelopePoint>(),
        new HistoryWindow(5, 2, new MemoryWindow(1, 4, 2, 400)),
        TimeframeProfile.ChapterUnitNight,
        1);

    private static WritingStyle Style() => new(Array.Empty<string>(), "third", "past", Array.Empty<string>());

    private static TempoBounds Tempo() => new(TempoMode.Scene, new WordRange(50, 200));

    private static CastMember Cast(string agentId, string role) => new(
        agentId,
        agentId,
        "char.becky",
        role,
        CastControl.Engine,
        true,
        Array.Empty<PropositionSeed>());

    private static ScenarioSetup Setup(IReadOnlyList<CastMember> cast) => new(
        "tf.1",
        "ws.1",
        cast,
        Array.Empty<PairDefinition>(),
        Array.Empty<CoupleDefinition>(),
        null,
        Array.Empty<LocationDefinition>(),
        Array.Empty<Presence>(),
        Array.Empty<string>(),
        Array.Empty<TendencyWeight>(),
        Array.Empty<string>(),
        null,
        "A party in a house, on the night it begins.");

    // V-001: unknown path.
    [Fact]
    public void ReasonProgressCondition_AcceptsDeclaredFactArgs_AndRejectsAnUndeclaredName()
    {
        var factType = new FactType(
            FactCategory.LoadBearing,
            FactObservability.Observable,
            OutcomeClass.Perception,
            [new FactArg("mode", FactArgType.Text, false)],
            [],
            [],
            false,
            "test");
        var valid = new ReasonDefinition(
            "wife",
            "true",
            "false",
            [new ReasonProgress("fact.mode", "mode == 'no-watch'", "8")],
            null);
        var invalid = valid with
        {
            Progress = [new ReasonProgress("fact.mode", "nonsense == 'no-watch'", "8")],
        };

        // The catalog may go on to report missing global structure; what matters here is that the reason CEL itself
        // accepted the declared arg and rejected the undeclared one.
        var declared = Record.Exception(() => Validate(
            Entry(CatalogKinds.FactType, "fact.mode", factType),
            Entry(CatalogKinds.ReasonDefinition, "reason.test", valid)));
        if (declared is not null)
        {
            Assert.NotEqual("DRAMA-CEL-002", Assert.IsType<DramaConfigurationException>(declared).Code);
        }

        var ex = Assert.Throws<DramaConfigurationException>(() => Validate(
            Entry(CatalogKinds.FactType, "fact.mode", factType),
            Entry(CatalogKinds.ReasonDefinition, "reason.test", invalid)));
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("nonsense", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReasonLiteral_MustNameAPinnedReasonDefinitionForTheRole()
    {
        var reason = new ReasonDefinition("wife", "true", "false", [], null);
        var storylet = RoleStorylet("wife") with
        {
            Preconditions = "reason(wife, 'reason.permission').progress > 0",
        };

        var missing = Assert.Throws<DramaConfigurationException>(() => Validate(
            Entry(CatalogKinds.ReasonDefinition, "reason.other", reason),
            Entry(CatalogKinds.Storylet, "s1", storylet)));
        Assert.Equal("DRAMA-CFG-002", missing.Code);
        Assert.Contains("reason.permission", missing.Message, StringComparison.Ordinal);

        var wrongRole = Assert.Throws<DramaConfigurationException>(() => Validate(
            Entry(CatalogKinds.ReasonDefinition, "reason.permission", new ReasonDefinition("husband", "true", "false", [], null)),
            Entry(CatalogKinds.Storylet, "s1", storylet)));
        Assert.Equal("DRAMA-CFG-002", wrongRole.Code);
        Assert.Contains("subjectRole", wrongRole.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void V001_UnknownPath_Throws()
    {
        var storylet = WorldStorylet() with { Preconditions = "agent('wife').need.nonsense > 5" };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.Storylet, "s1", storylet)));

        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-001", ex.Message);
        Assert.Contains("s1", ex.Message);
    }

    // V-002: type mismatch.
    [Fact]
    public void V002_TypeMismatch_Throws()
    {
        var storylet = WorldStorylet() with { Interest = "agent('wife').need.intimacy + 'x'" };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.Storylet, "s1", storylet)));

        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-002", ex.Message);
    }

    // V-003: arc(...) outside an arc recognizer.
    [Fact]
    public void V003_ArcOutsideRecognizer_Throws()
    {
        var storylet = WorldStorylet() with { Preconditions = "arc('wife').milestone('m').achieved" };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.Storylet, "s1", storylet)));

        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-003", ex.Message);
    }

    // V-004: storylet without an initiator.
    [Fact]
    public void V004_StoryletWithoutInitiator_Throws()
    {
        var storylet = WorldStorylet() with { Initiator = null! };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.Storylet, "s1", storylet)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-004", ex.Message);
    }

    [Fact]
    public void JoinStorylet_RequiresPinnedEncounterJoinedFactType()
    {
        var storylet = RoleStorylet("wife") with
        {
            Tags = ["advance:join"],
            JoinPath = "invitation",
        };

        var error = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.Storylet, "group.invite-join", storylet)));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("encounter-joined", error.Message, StringComparison.Ordinal);
    }

    // V-005: arc recognizer with fewer than two basins.
    [Fact]
    public void V005_ArcRecognizerWithFewerThanTwoBasins_Throws()
    {
        var recognizer = new ArcRecognizer(
            Array.Empty<ArcRole>(),
            Array.Empty<Milestone>(),
            null,
            new[] { new Basin("b1", "Ending one", "end.1", "true", Array.Empty<string>()) },
            new UnnamedBasin("Other", Array.Empty<string>()));

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.ArcRecognizer, "rec.1", recognizer)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-005", ex.Message);
    }

    // V-006: contract text containing an arc-direction-lexicon term.
    [Fact]
    public void V006_ContractTextMatchesLexicon_Throws()
    {
        var vocabulary = new Vocabulary(
            "arc-direction-lexicon",
            new[] { new VocabularyEntry("eventually", "Eventually", "Arc-direction phrase.") });
        var storylet = WorldStorylet() with
        {
            Contract = new StoryletContract(new[] { "she eventually gives in" }, Array.Empty<string>(), "stop", Array.Empty<CovertAction>()),
        };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(
                Entry(CatalogKinds.Vocabulary, "vocab.lexicon", vocabulary),
                Entry(CatalogKinds.Storylet, "s1", storylet)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-006", ex.Message);
    }

    // V-007: reference to an unknown entry (role).
    [Fact]
    public void V007_UnknownRoleReference_Throws()
    {
        var storylet = RoleStorylet("nobody");

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.Storylet, "s1", storylet)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-007", ex.Message);
    }

    // V-008: preset range min > max.
    [Fact]
    public void V008_PresetRangeMinExceedsMax_Throws()
    {
        var preset = new CharacterPreset(
            PresetLayer.Personality,
            Array.Empty<string>(),
            new[] { new DimensionRange("need.intimacy", 90m, 80m) },
            null,
            null,
            null,
            null,
            null,
            null,
            null);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.CharacterPreset, "p1", preset)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-008", ex.Message);
    }

    // V-009: since(...) without a named none: argument.
    [Fact]
    public void V009_SinceWithoutNone_Throws()
    {
        var storylet = WorldStorylet() with { Interest = "since(fact('kissed', {a: 'wife'}))" };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.Storylet, "s1", storylet)));

        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-009", ex.Message);
    }

    // V-010: effect writing a read-only path.
    [Fact]
    public void V010_EffectOnReadOnlyPath_Throws()
    {
        var storylet = WorldStorylet() with { Effects = new[] { "set(world.clock.minute, 5)" } };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(CatalogKinds.Storylet, "s1", storylet)));

        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-010", ex.Message);
    }

    // V-011: a character's hard limit listed in a preset.
    [Fact]
    public void V011_HardLimitListedInPreset_Throws()
    {
        var preset = EmptyPreset(PresetLayer.Personality) with { SoftLimits = new[] { "blood" } };
        var character = Character("char.c", "p", "p", new[] { "blood" });

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(
                Entry(CatalogKinds.CharacterPreset, "p", preset),
                Entry(CatalogKinds.CharacterDefinition, "char.c", character)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-011", ex.Message);
    }

    // V-012: a principal agent that can initiate fewer than two agendas.
    [Fact]
    public void V012_PrincipalWithTooFewAgendas_Throws()
    {
        var entries = new[]
        {
            Entry(CatalogKinds.RoleDefinition, "role.wife", Role("wife")),
            Entry(CatalogKinds.CharacterPreset, "p.personality", EmptyPreset(PresetLayer.Personality)),
            Entry(CatalogKinds.CharacterPreset, "p.sexual", EmptyPreset(PresetLayer.SexualSelf)),
            Entry(CatalogKinds.CharacterDefinition, "char.becky", Character("char.becky", "p.personality", "p.sexual", Array.Empty<string>())),
            Entry(CatalogKinds.TimeframeProfile, "tf.1", Timeframe()),
            Entry(CatalogKinds.WritingStyle, "ws.1", Style()),
            Entry(CatalogKinds.ScenarioSetup, "setup", Setup(new[] { Cast("becky", "wife") })),
        };

        var ex = Assert.Throws<DramaConfigurationException>(() => Validate(entries));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-012", ex.Message);
    }

    // V-013: scenario setup without a starting cast.
    [Fact]
    public void V013_ScenarioWithoutStartingCast_Throws()
    {
        var entries = new[]
        {
            Entry(CatalogKinds.TimeframeProfile, "tf.1", Timeframe()),
            Entry(CatalogKinds.WritingStyle, "ws.1", Style()),
            Entry(CatalogKinds.ScenarioSetup, "setup", Setup(Array.Empty<CastMember>())),
        };

        var ex = Assert.Throws<DramaConfigurationException>(() => Validate(entries));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-013", ex.Message);
    }

    // V-014: a legacy source that does not name a table + row id.
    [Fact]
    public void V014_LegacySourceWithoutRowId_Throws()
    {
        var style = Style();

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Validate(Entry(
                CatalogKinds.WritingStyle,
                "ws.1",
                style,
                "[{\"type\":\"legacy\",\"ref\":\"ClimaxBeatEntries\",\"detail\":null}]")));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-014", ex.Message);
    }

    // Sanity: a minimal valid set passes every rule.
    [Fact]
    public void ValidSet_DoesNotThrow()
    {
        var entries = new[]
        {
            Entry(CatalogKinds.TempoBounds, "tempo.t", Tempo()),
            Entry(CatalogKinds.Storylet, "s1", WorldStorylet()),
        };

        Validate(entries);
    }
}
