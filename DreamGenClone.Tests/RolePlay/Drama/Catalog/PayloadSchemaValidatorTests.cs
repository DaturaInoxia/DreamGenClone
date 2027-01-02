using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using System.Text.Json.Nodes;

namespace DreamGenClone.Tests.RolePlay.Drama.Catalog;

public sealed class PayloadSchemaValidatorTests
{
    public static IEnumerable<object[]> ValidAndInvalidSamples()
    {
        yield return new object[]
        {
            CatalogKinds.DimensionDefinition,
            """{"path":"need.intimacy","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"overflow":"Clamp","writableBy":["Effect","Drift"],"label":"Intimacy need","help":"How much the agent wants closeness.","example":"50"}""",
            """{"path":"need.intimacy","owner":"Agent","type":"Number","min":100,"max":0,"precision":2,"overflow":"Clamp","writableBy":["Effect"],"label":"Intimacy need","help":"How much the agent wants closeness.","example":"50"}""",
        };
        yield return new object[]
        {
            CatalogKinds.FactType,
            """{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true}],"effects":["set('need.intimacy', 50)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Who kissed whom."}""",
            """{"category":"LoadBearing","observability":"Observable","args":[],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"hint"}""",
        };
        yield return new object[]
        {
            CatalogKinds.Storylet,
            """{"initiator":{"role":"wife"},"intention":{"predicate":"agent('wife').need.intimacy > 50","strength":"0.8"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"recent.tension","tags":["agenda:test"],"checks":[],"effects":[],"contract":{"mustInclude":[],"mustNot":[],"stopCondition":"stop","covertActions":[]},"tempo":"tempo.1","duration":{"min":10,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":5,"scope":"Storylet"},"milestones":[],"closesBasins":[]}""",
            """{"initiator":{"role":"wife"},"roles":[],"preconditions":"true","interest":"1","tags":[],"checks":[],"effects":[],"contract":{"mustInclude":[],"mustNot":[],"stopCondition":"s","covertActions":[]},"tempo":"t","duration":{"min":10,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"steps":1,"scope":"Binding"},"milestones":[]}""",
        };
        yield return new object[]
        {
            CatalogKinds.ArcRecognizer,
            """{"roles":[{"name":"a","eligibility":"true"}],"milestones":[],"basins":[{"id":"b1","label":"Ending one","ending":"end.1","predicate":"true","closingTags":[]},{"id":"b2","label":"Ending two","ending":"end.2","predicate":"true","closingTags":[]}],"unnamedBasin":{"label":"Other","closingTags":[]}}""",
            """{"roles":[],"milestones":[],"basins":[{"id":"b1","label":"x","ending":"e","predicate":"true","closingTags":[]}],"unnamedBasin":{"label":"Other","closingTags":[]}}""",
        };
        yield return new object[]
        {
            CatalogKinds.ReasonDefinition,
            // 2026-11-23: `crossingSupport` is retired with the field (no runtime read it). It is not part of the valid
            // sample any more; the invalid sample now fails on an EMPTY required string instead.
            """{"subjectRole":"wife","entry":"agent('self').need.intimacy > 50","exit":"agent('self').need.intimacy < 30","progress":[]}""",
            """{"subjectRole":"","entry":"true","exit":"true","progress":[]}""",
        };
        yield return new object[]
        {
            CatalogKinds.DriftRule,
            """{"owner":"Agent","applies":"true","perHour":["add('need.intimacy', -1)"]}""",
            """{"owner":"Agent","applies":"true"}""",
        };
        yield return new object[]
        {
            CatalogKinds.BoundaryRule,
            """{"scope":"Global","kind":"Tag","tags":["blood"]}""",
            """{"scope":"Global","kind":"Tag"}""",
        };
        yield return new object[]
        {
            CatalogKinds.IntensityRung,
            """{"rung":1,"label":"Warm","directives":{"scene":"s","prose":"p","voice":"v","tone":"t","focus":"f","heat":"h"},"rulesOfThumb":["r"],"avoid":[],"imageNarrativePhase":"Explicit","speechExplicitnessCeiling":1}""",
            """{"rung":0,"label":"Warm","directives":{"scene":"s","prose":"p","voice":"v","tone":"t","focus":"f","heat":"h"},"rulesOfThumb":[],"avoid":[],"imageNarrativePhase":"Explicit","speechExplicitnessCeiling":1}""",
        };
        yield return new object[]
        {
            // D-437 (Â§0 ruling 1): every rung states its explicit-dialogue ceiling; an out-of-range ceiling is a load failure.
            CatalogKinds.IntensityRung,
            """{"rung":2,"label":"Warm","directives":{"scene":"s","prose":"p","voice":"v","tone":"t","focus":"f","heat":"h"},"rulesOfThumb":[],"avoid":[],"imageNarrativePhase":"Explicit","speechExplicitnessCeiling":0}""",
            """{"rung":2,"label":"Warm","directives":{"scene":"s","prose":"p","voice":"v","tone":"t","focus":"f","heat":"h"},"rulesOfThumb":[],"avoid":[],"imageNarrativePhase":"Explicit","speechExplicitnessCeiling":4}""",
        };
        yield return new object[]
        {
            // STEP 10 (TIME-AND-OCCASIONS Â§3.2): a timeframe also declares what one chapter of play is and how many the
            // span holds, so the valid shape carries `chapterUnit` and `days`; the invalid one keeps a zero span.
            CatalogKinds.TimeframeProfile,
            """{"start":{"dayIndex":0,"minuteOfDay":600},"spanMinutes":240,"endBehavior":"Close","intensityEnvelope":[],"historyWindow":{"steps":5,"hours":2,"memory":{"fullRecentBeats":1,"excerptOlderBeats":4,"excerptSentences":2,"excerptMaxChars":400}},"chapterUnit":"night","days":1}""",
            """{"start":{"dayIndex":0,"minuteOfDay":600},"spanMinutes":0,"endBehavior":"Close","intensityEnvelope":[],"historyWindow":{"steps":5,"hours":2,"memory":{"fullRecentBeats":1,"excerptOlderBeats":4,"excerptSentences":2,"excerptMaxChars":400}},"chapterUnit":"night","days":1}""",
        };
        yield return new object[]
        {
            CatalogKinds.TempoBounds,
            """{"mode":"Scene","wordTarget":{"min":50,"max":200}}""",
            """{"mode":"Nonsense","wordTarget":{"min":50,"max":200}}""",
        };
        yield return new object[]
        {
            CatalogKinds.VerifierPolicy,
            """{"maxRepairs":2,"perClass":{"Crossing":"RejectStep","Disclosure":"RejectStep","Perception":"RejectStep","Commitment":"RejectStep","Presence":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","Format":"AcceptWithDeviation","Leak":"RejectStep","Boundary":"RejectStep","WardrobeContinuity":"RejectStep"},"deterministic":{"wordBandTolerancePercent":10,"absentNameCheck":true,"covertLeakCheck":true}}""",
            """{"maxRepairs":2,"perClass":{"Crossing":"RejectStep","Disclosure":"RejectStep","Perception":"RejectStep","Commitment":"RejectStep","Presence":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","Format":"AcceptWithDeviation","Leak":"RejectStep"},"deterministic":{"wordBandTolerancePercent":10,"absentNameCheck":true,"covertLeakCheck":true}}""",
        };
        yield return new object[]
        {
            // GROK-PROSE-FIRST (2026-12-28): the prose-first block is optional (absent = Strict), but when it is
            // present both advisory flags are required — a missing flag is a named validation error, never a false.
            CatalogKinds.VerifierPolicy,
            """{"maxRepairs":1,"perClass":{"Crossing":"RejectStep","Disclosure":"RejectStep","Perception":"RejectStep","Commitment":"RejectStep","Presence":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","Format":"RejectStep","Leak":"RejectStep","Boundary":"RejectStep","WardrobeContinuity":"RejectStep"},"deterministic":{"wordBandTolerancePercent":30,"absentNameCheck":false,"covertLeakCheck":true},"proseFirst":{"advisoryReplay":true,"advisoryRecap":true}}""",
            """{"maxRepairs":1,"perClass":{"Crossing":"RejectStep","Disclosure":"RejectStep","Perception":"RejectStep","Commitment":"RejectStep","Presence":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","Format":"RejectStep","Leak":"RejectStep","Boundary":"RejectStep","WardrobeContinuity":"RejectStep"},"deterministic":{"wordBandTolerancePercent":30,"absentNameCheck":false,"covertLeakCheck":true},"proseFirst":{"advisoryRecap":true}}""",
        };
        yield return new object[]
        {
            CatalogKinds.TendencyBundle,
            """{"tagWeights":[{"tag":"agenda:test","weight":1.5}],"recognizers":["rec.1"],"scenarioDistinction":"note"}""",
            """{"tagWeights":[{"tag":"","weight":1.5}],"recognizers":[]}""",
        };
        yield return new object[]
        {
            CatalogKinds.EngineSettings,
            """{"snapshotEveryK":1,"promptRetentionSteps":5,"suggestionsTopK":10,"tendencyInfluenceCap":0.5,"genesisClickSpread":0.1,"maxRepairsGenesis":2,"sectionBudgets":{"system":100,"self":100,"location":50,"history":50,"beliefs":50,"contract":50,"style":50,"format":50,"anchor":50,"frame":50,"speech":50},"channelFormat":{"publicTag":"public","covertTag":"covert","privateTag":"private"},"modelSeeds":[{"role":"DramaRender","temperature":0.7,"topP":0.9,"maxTokens":2048,"thinking":"on"}],"autoPlay":{"maxSteps":100},"sessionDefaults":{"tendencyInfluence":0.3,"crossingPropensityScale":1.0,"intensityFloor":1,"intensityCeiling":5,"genesisMode":"Review"},"routes":{"privateRoomMinAdmittedBand":1,"willingSlipMinAdmittedBand":1,"minPartyBeatsBeforeWillingRoute":7,"coverRouteAlignment":0.78,"talkSlipRouteAlignment":0.72,"willingSlipRouteAlignment":0.84,"privateRoomRouteAlignment":0.88,"nonFinishEndEnabled":true},"closeExtraction":true,"exposureRisk":{"wifeWillingness":{"weights":{"disposition.exhibitionism":25,"sex.libido":20,"affect.arousal":20,"affect.thrill":15,"disposition.receptivity":10,"disposition.boundaryFirmness":-10},"tierThresholds":{"freed":20,"bare":45,"undressed":70}},"stateBonus":{"maxTiers":1,"threshold":65,"weights":{"affect.arousal":40,"affect.thrill":35,"need.climax":25}},"husbandCaution":{"watchfulFloor":40,"nearWatchfulCap":2,"nearObliviousCap":3,"believedFarCap":3,"unknownCap":2},"otherMan":{"weights":{"disposition.assertiveness":15,"drive.pursuit":15,"disposition.discretion":-15},"maxTierDelta":1},"hardCeilings":{"visibleBystanderCap":0,"walkInUnlockedCap":0,"highTrafficCap":0,"nearbyPeopleCap":0,"maxCoverDiscoverRisk":60}},"advanceResponse":{"bands":[{"band":1,"acceptFloor":0.55,"compromiseFloor":0.35,"deferFloor":0.20},{"band":2,"acceptFloor":0.65,"compromiseFloor":0.45,"deferFloor":0.30}],"formula":{"baseScore":0.5,"differenceScale":1.15,"libidoWeight":0.45,"arousalWeight":0.35,"attractionWeight":0.2,"conscienceWeight":0.4,"boundaryWeight":0.25,"privacyWeight":0.2,"guiltWeight":0.15,"wifeReceptivityWeight":0.15,"wifeAttentionWeight":0.1,"wifeMarriageDissatisfactionWeight":0.2,"otherPursuitWeight":0.2,"otherTrustWeight":0.15,"otherStakesWeight":0.1,"otherAttentionWeight":0.05},"deferralMinutes":60,"nonActBand":1},"finish":{"intenseWifeHeatThreshold":0.65,"refractoryBase":9,"refractoryRecoverySlope":0.07,"refractoryMinBeats":2,"refractoryMaxBeats":8},"postEncounter":{"maxBeats":10,"worldBeatsBeforeRealization":2},"director":{"husbandAlignedUtility":0.80,"husbandUnalignedUtility":0.20,"husbandWatchingScale":0.30,"husbandFacilitateOpenScale":0.25,"husbandFacilitateCovertScale":0.30,"husbandParticipatingScale":0.25,"husbandCoupleScale":0.20,"husbandConfrontScale":0.20,"husbandMaxUtility":1.0,"displayBaseUtility":0.70,"displayExhibitionismScale":0.30,"displayMinUtility":0.70,"displayMaxUtility":1.0,"urgencyMin":0.0,"urgencyMax":1.0,"maxOpenActContinuationBeats":1,"recentActFamilyWindow":8,"recentActFamilyPenalty":0.75,"recentActFamilyPenaltyFloor":0.40,"actBandFitSpread":0.03,"actBandFitFloor":0.79,"recentRouteOpenerDamping":0.50,"hesitantMaxWifeArousal":70},"claimModes":{"attachmentCeiling":100,"facadeThemeBonus":40,"stagThemeBonus":40,"husbandJoinsBonus":70,"husbandWatchesBonus":20,"permittedArrangementWeight":40,"permittedNoArrangementWeight":1},"displayRisk":{"knownAttentiveFloor":40,"attentiveNearRisk":1.0,"obliviousNearRisk":0.5,"believedNearThrillBonus":1.0},"placement":{"quietHouseMultiplier":0.8,"normalHouseMultiplier":1.0},"privateTarget":{"minWords":20,"maxWords":80,"maxSentences":2},"awareness":{"attentivenessPerNoticed":5,"perceptivenessPerNoticed":2,"attentivenessPerNearDiscovery":3,"perceptivenessPerNearDiscovery":1,"maxAttentivenessGainPerStep":10,"maxPerceptivenessGainPerStep":4},"husbandWitness":{"perceptivenessWeight":0.5,"attentivenessWeight":0.5,"attentiveFloor":40},"husbandResponse":{"confrontJealousy":60,"confrontTension":55,"confrontDiscretion":50,"giveSpaceCompersionFloor":55,"giveSpaceVoyeurismCeiling":45,"joinCompersion":60,"joinAssertiveness":60,"watchVoyeurism":60,"watchRiskTolerance":40},"husbandInterrupt":{"baseChance":0.05,"walkInChance":0.1,"trafficChance":0.05,"encounterRiskChance":0.1,"obliviousPerceptivenessCeiling":30}}""",
            """{"snapshotEveryK":1,"promptRetentionSteps":5,"suggestionsTopK":10,"tendencyInfluenceCap":1.5,"genesisClickSpread":0.1,"maxRepairsGenesis":2,"sectionBudgets":{"system":100,"self":100,"location":50,"history":50,"beliefs":50,"contract":50,"style":50,"format":50,"anchor":50,"frame":50},"channelFormat":{"publicTag":"public","covertTag":"covert","privateTag":"private"},"modelSeeds":[],"autoPlay":{"maxSteps":100},"sessionDefaults":{"tendencyInfluence":0.3,"crossingPropensityScale":1.0,"intensityFloor":1,"intensityCeiling":5,"genesisMode":"Review"},"routes":{"privateRoomMinAdmittedBand":1,"willingSlipMinAdmittedBand":1,"minPartyBeatsBeforeWillingRoute":7,"coverRouteAlignment":0.78,"talkSlipRouteAlignment":0.72,"willingSlipRouteAlignment":0.84,"privateRoomRouteAlignment":0.88,"nonFinishEndEnabled":true},"closeExtraction":true,"exposureRisk":{"wifeWillingness":{"weights":{"disposition.exhibitionism":25,"sex.libido":20,"affect.arousal":20,"affect.thrill":15,"disposition.receptivity":10,"disposition.boundaryFirmness":-10},"tierThresholds":{"freed":20,"bare":45,"undressed":70}},"stateBonus":{"maxTiers":1,"threshold":65,"weights":{"affect.arousal":40,"affect.thrill":35,"need.climax":25}},"husbandCaution":{"watchfulFloor":40,"nearWatchfulCap":2,"nearObliviousCap":3,"believedFarCap":3,"unknownCap":2},"otherMan":{"weights":{"disposition.assertiveness":15,"drive.pursuit":15,"disposition.discretion":-15},"maxTierDelta":1},"hardCeilings":{"visibleBystanderCap":0,"walkInUnlockedCap":0,"highTrafficCap":0,"nearbyPeopleCap":0,"maxCoverDiscoverRisk":60}}}""",
        };
        yield return new object[]
        {
            CatalogKinds.WritingStyle,
            """{"directives":["Use vivid prose"],"perspective":"third","tense":"past","avoid":["clichÃ©s"]}""",
            """{"directives":["x"],"perspective":"","tense":"past","avoid":[]}""",
        };
        yield return new object[]
        {
            CatalogKinds.RoleDefinition,
            """{"roleId":"wife","agendaTags":["agenda:a"],"transgressionAgendaTags":["agenda:b"],"presetLayers":["Personality"],"dimensionRanges":[{"path":"need.intimacy","min":0,"max":80}]}""",
            """{"roleId":"wife","agendaTags":[],"transgressionAgendaTags":[],"presetLayers":[],"dimensionRanges":[{"path":"need.intimacy","min":90,"max":80}]}""",
        };
        yield return new object[]
        {
            CatalogKinds.CharacterPreset,
            """{"layer":"Personality","roles":["wife"],"ranges":[{"path":"need.intimacy","min":0,"max":80}]}""",
            """{"layer":"Personality","roles":["wife"],"ranges":[{"path":"need.intimacy","min":90,"max":80}]}""",
        };
        yield return new object[]
        {
            CatalogKinds.CharacterDefinition,
            """{"identity":{"source":"ScenarioCharacter"},"presets":{"personality":{"options":[{"presetId":"p1","weight":1}]},"sexualSelf":{"options":[{"presetId":"s1","weight":1}]}},"hardLimits":[],"statedFacts":[],"voice":"soft","speechProfile":{"vocalMin":0,"vocalMax":3,"explicitMin":0,"explicitMax":2,"adoration":"Praise","husbandReference":"None"}}""",
            """{"identity":{"source":"ScenarioCharacter"},"presets":{"personality":{"options":[{"presetId":"p1","weight":1}]},"sexualSelf":{"options":[{"presetId":"s1","weight":1}]}},"hardLimits":[],"statedFacts":[],"voice":"soft"}""",
        };
        yield return new object[]
        {
            // D-437 (Â§0 ruling 11): optional weighted speech options; an authored list may not be empty and every
            // option's profile and positive weight are validated.
            CatalogKinds.CharacterDefinition,
            """{"identity":{"source":"ScenarioCharacter"},"presets":{"personality":{"options":[{"presetId":"p1","weight":1}]},"sexualSelf":{"options":[{"presetId":"s1","weight":1}]}},"hardLimits":[],"statedFacts":[],"voice":"soft","speechProfile":{"vocalMin":0,"vocalMax":3,"explicitMin":0,"explicitMax":2,"adoration":"Praise","husbandReference":"None"},"speechOptions":[{"profile":{"vocalMin":1,"vocalMax":4,"explicitMin":1,"explicitMax":2,"adoration":"Praise","husbandReference":"None"},"weight":0.5}]}""",
            """{"identity":{"source":"ScenarioCharacter"},"presets":{"personality":{"options":[{"presetId":"p1","weight":1}]},"sexualSelf":{"options":[{"presetId":"s1","weight":1}]}},"hardLimits":[],"statedFacts":[],"voice":"soft","speechProfile":{"vocalMin":0,"vocalMax":3,"explicitMin":0,"explicitMax":2,"adoration":"Praise","husbandReference":"None"},"speechOptions":[{"profile":{"vocalMin":1,"vocalMax":4,"explicitMin":1,"explicitMax":2,"adoration":"Praise","husbandReference":"None"},"weight":0}]}""",
        };
        yield return new object[]
        {
            CatalogKinds.OriginType,
            """{"ranges":{"access":{"min":0,"max":10},"familiarity":{"min":0,"max":10},"stakes":{"min":0,"max":10}},"discoveryChannels":["party"],"impliedRelations":[],"backstoryFacts":[]}""",
            """{"ranges":{"access":{"min":10,"max":0},"familiarity":{"min":0,"max":10},"stakes":{"min":0,"max":10}},"discoveryChannels":[],"impliedRelations":[],"backstoryFacts":[]}""",
        };
        yield return new object[]
        {
            CatalogKinds.CompatibilityRule,
            """{"applies":"true","effects":[{"dimension":"attraction","amount":"1"}]}""",
            """{"applies":"true","effects":[{"dimension":"attraction"}]}""",
        };
        yield return new object[]
        {
            CatalogKinds.GenesisRule,
            """{"ruleKind":"NeedSeed","target":"need.intimacy","value":"0.7"}""",
            """{"ruleKind":"NeedSeed","target":"need.intimacy"}""",
        };
        yield return new object[]
        {
            CatalogKinds.Vocabulary,
            """{"listId":"sexual-tags","entries":[{"key":"k","label":"L","description":"D"}]}""",
            """{"listId":"sexual-tags","entries":[{"key":"","label":"L","description":"D"}]}""",
        };
        yield return new object[]
        {
            CatalogKinds.ScenarioSetup,
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house, on the night it begins.","maxOtherMen":1,"cast":[],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"}],"defaultEnvironmentId":"party"}""",
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house, on the night it begins.","maxOtherMen":1,"cast":[],"pairs":[],"couples":[],"locations":[{"id":"l1","label":"Room","privacy":150,"adjacent":[]}],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"}],"defaultEnvironmentId":"party"}""",
        };
        yield return new object[]
        {
            CatalogKinds.PacingBudget,
            """{"mode":"Normal","targetBeats":{"min":4,"max":8},"stagesPerBeat":{"min":2,"max":3},"density":"Scene","wordScale":1.0}""",
            """{"mode":"Normal","targetBeats":{"min":9,"max":8},"stagesPerBeat":{"min":2,"max":3},"density":"Scene","wordScale":1.0}""",
        };
    }

    [Fact]
    public void ScenarioSetup_WithoutASettingAnchor_IsANamedSchemaFailure()
    {
        // A5-02: the anchor is what keeps "the party has just begun" in every prompt after the prologue. It is required:
        // there is no default and no derivation from another field, so the validator must name it.
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","cast":[],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[]}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("Field='settingAnchor'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("is required", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GroupStorylet_RequiresAnExplicitParticipantSpec()
    {
        const string json =
            """{"initiator":{"role":"wife"},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":[],"checks":[],"effects":[],"contract":{"mustInclude":[],"mustNot":[],"stopCondition":"stop","covertActions":[]},"tempo":"tempo.1","duration":{"min":0,"max":1},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":0,"scope":"Storylet"},"milestones":[]}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "group.example", json));

        Assert.Contains("Field='participantSpec'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("is required", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ParticipantSpec_RejectsExactCardinalityAboveTwo()
    {
        const string json =
            """{"initiator":{"role":"wife"},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":[],"checks":[],"effects":[],"contract":{"mustInclude":[],"mustNot":[],"stopCondition":"stop","covertActions":[]},"tempo":"tempo.1","duration":{"min":0,"max":1},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":0,"scope":"Storylet"},"milestones":[],"participantSpec":{"otherMen":{"mode":"Exact","min":3,"max":3,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1}}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "group.example", json));

        Assert.Contains("Field='participantSpec.otherMen'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("cardinality of 1 or 2", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenarioSetup_WithoutMaxOtherMen_FailsWithConfigurationDiagnostic()
    {
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house.","cast":[],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"}],"defaultEnvironmentId":"party"}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("EntryId='setup'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Field='maxOtherMen'", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void ScenarioSetup_MaxOtherMenMustBeWithinOneThroughNine(int maxOtherMen)
    {
        var json =
            $$"""{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house.","maxOtherMen":{{maxOtherMen}},"cast":[],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"}],"defaultEnvironmentId":"party"}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("Field='maxOtherMen'", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenarioSetup_RejectsCastAboveMaxOtherMenWithoutTruncating()
    {
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house.","maxOtherMen":1,"cast":[{"agentId":"dean","displayName":"Dean","characterDefinitionId":"char.dean","role":"other","control":"Engine","principal":true,"statedFacts":[]},{"agentId":"sam","displayName":"Sam","characterDefinitionId":"char.sam","role":"other2","control":"Engine","principal":true,"statedFacts":[]}],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"}],"defaultEnvironmentId":"party"}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("2 other men", ex.Message, StringComparison.Ordinal);
        Assert.Contains("dean, sam", ex.Message, StringComparison.Ordinal);
        Assert.Contains("not truncated", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ActBudgetPolicy_AndActSituation_ShareTheSameCeiling_WhileEncounterPolicyDefersUpperBoundToEngineSettings()
    {
        const string policy8 =
            """{"id":"actbudget.private.lingering","situationKind":"Private","durationIntent":"Lingering","variation":"lingering","actBudget":8,"finishAllowed":true,"startRungMode":"Low","mayRouteToPrivate":true,"routeRequired":true,"privacyFloor":67}""";
        const string situation8 =
            """{"kind":"Private","actBudget":8,"finishAllowed":true,"privacyFloor":67}""";
        const string encounterPolicy10 =
            """{"id":"policy.private.long.one","active":true,"priority":100,"match":{"setting":"Private","exposure":"None","husbandRoles":["Absent","KnownWatcher","Participant"],"times":["Long"],"origins":["Spontaneous","Planned"],"otherManBands":["One"]},"disposition":"Active","actBudget":10,"finishAllowed":true,"finishPolicy":"SingleFinishEnds","locationPolicy":"RouteRequired","privacyFloor":67,"allowPartialDepartureContinuation":true}""";
        const string policy9 =
            """{"id":"actbudget.private.lingering","situationKind":"Private","durationIntent":"Lingering","variation":"lingering","actBudget":9,"finishAllowed":true,"startRungMode":"Low","mayRouteToPrivate":true,"routeRequired":true,"privacyFloor":67}""";
        const string situation9 =
            """{"kind":"Private","actBudget":9,"finishAllowed":true,"privacyFloor":67}""";

        PayloadSchemaValidator.Validate(CatalogKinds.ActBudgetPolicy, "actbudget.private.lingering", policy8);
        PayloadSchemaValidator.Validate(CatalogKinds.ActSituation, "actsituation.private", situation8);
        // EncounterPolicy upper bound belongs solely to persisted EngineSettings.encounter.maxActBudget (EncounterPolicyResolver).
        PayloadSchemaValidator.Validate(CatalogKinds.EncounterPolicy, "policy.private.long.one", encounterPolicy10);

        var policyException = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ActBudgetPolicy, "actbudget.private.lingering", policy9));
        var situationException = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ActSituation, "actsituation.private", situation9));

        Assert.Equal("DRAMA-SEED-001", policyException.Code);
        Assert.Equal("DRAMA-SEED-001", situationException.Code);
        Assert.Contains("outside 0..8", policyException.Message, StringComparison.Ordinal);
        Assert.Contains("outside 0..8", situationException.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenarioSetup_WithABlankSettingAnchor_IsANamedSchemaFailure()
    {
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"  ","cast":[],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[]}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("Field='settingAnchor'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("non-empty", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FactType_WithoutObservability_IsANamedSchemaFailure()
    {
        // ARCHITECTURE-V2 section 14 (amended 2026-11-10): every fact type declares whether it names an event prose can
        // show (Observable) or a reading of a scene (Interpretive). There is no default - the enum's zero value is
        // Observable, which would let an unclassified interpretive type reject a step - so the validator names the field.
        const string json =
            """{"category":"LoadBearing","outcomeClass":"Perception","args":[],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"The husband gives the wife focused attention."}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.FactType, "husband-attentive", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("Field='observability'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("is required", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Interpretive", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FactType_WithAnUnknownObservability_IsANamedSchemaFailure()
    {
        const string json =
            """{"category":"LoadBearing","observability":"Sometimes","outcomeClass":"Perception","args":[],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"hint"}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.FactType, "husband-attentive", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("observability", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ScenarioSetup_WithALocationMissingAnAffordance_IsANamedSchemaFailure()
    {
        // S2 (SCENE-FRAMING DESIGN E.1(a)): a missing affordance is a load error, never a default. A place with no
        // surfaces cannot host a body, and a defaulted undress limit is a place the brief silently mis-reads.
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house.","cast":[],"pairs":[],"couples":[],"locations":[{"id":"hallway","label":"Hallway","privacy":10,"adjacent":[],"description":"Narrow.","surfaces":["wall"],"facilities":[],"sound":"carries","walkIn":true,"opportunity":"brief"}],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"}],"defaultEnvironmentId":"party"}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("locations[0].undressLimit", ex.Message, StringComparison.Ordinal);
        Assert.Contains("is required", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenarioSetup_WithAnUnknownAffordanceValue_IsANamedSchemaFailure()
    {
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house.","cast":[],"pairs":[],"couples":[],"locations":[{"id":"hallway","label":"Hallway","privacy":10,"adjacent":[],"description":"Narrow.","surfaces":["wall","ceiling"],"undressLimit":"partial","facilities":[],"sound":"carries","walkIn":true,"opportunity":"brief"}],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"}],"defaultEnvironmentId":"party"}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("locations[0].surfaces[1]", ex.Message, StringComparison.Ordinal);
        Assert.Contains("ceiling", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenarioSetup_WithNoEnvironments_IsANamedSchemaFailure()
    {
        // S2 (SCENE-FRAMING DESIGN E.1(b)): every scene happens in an environment, and the frame does not invent one.
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house.","cast":[],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[]}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("Field='environments'", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenarioSetup_WhoseDefaultEnvironmentIsNotLast_IsANamedSchemaFailure()
    {
        // The engine picks the FIRST matching environment, so the always-matching default must be the LAST declaration;
        // a default in the middle would shadow every environment after it.
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house.","cast":[],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"},{"id":"asleep","label":"Asleep","traffic":"none","discretion":"critical","opportunity":"open","when":"world.clock.hour >= 2"}],"defaultEnvironmentId":"party"}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("defaultEnvironmentId", ex.Message, StringComparison.Ordinal);
        Assert.Contains("LAST", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-151 (2026-12-01): a setup's relationships, marriages and start presence are about its OWN cast, so a row that
    /// names an agent the setup does not cast can never be read. This used to pass here and fail much later inside
    /// genesis (GEN-011) with raw ids and no section - the operator had removed a cast row and could not tell what was
    /// still pointing at him. The message names every offending field so the setup is fixed in one pass.
    /// </summary>
    [Fact]
    public void ScenarioSetup_ThatNamesAnUncastAgent_IsANamedSchemaFailureListingEveryField()
    {
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house.","maxOtherMen":1,"cast":[{"agentId":"becky","characterDefinitionId":"char.becky","role":"wife","control":"Engine","principal":true,"statedFacts":[]},{"agentId":"ken","characterDefinitionId":"char.ken","role":"husband","control":"Engine","principal":true,"statedFacts":[]}],"pairs":[{"a":"becky","b":"ken","originTypeId":null,"statedFacts":[]},{"a":"becky","b":"sam","originTypeId":null,"statedFacts":[]}],"couples":[{"a":"becky","b":"ken","marriage":{"options":[{"presetId":"marriage.warm","weight":1}]},"stated":null}],"locations":[],"startPresence":[{"agentId":"becky","locationId":"hallway"},{"agentId":"sam","locationId":"living-room"}],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"}],"defaultEnvironmentId":"party"}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("Field='pairs[1].b'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("not in the cast", ex.Message, StringComparison.Ordinal);
        // Every stale row is named, not only the first: a setup with two leftovers is fixed in one pass.
        Assert.Contains("startPresence[1].agentId='sam'", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenarioSetup_WhoseRelationshipsAllNameCastMembers_IsValid()
    {
        const string json =
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","settingAnchor":"A party in a house.","maxOtherMen":1,"cast":[{"agentId":"becky","characterDefinitionId":"char.becky","role":"wife","control":"Engine","principal":true,"statedFacts":[]},{"agentId":"ken","characterDefinitionId":"char.ken","role":"husband","control":"Engine","principal":true,"statedFacts":[]}],"pairs":[{"a":"becky","b":"ken","originTypeId":null,"statedFacts":[]}],"couples":[{"a":"becky","b":"ken","marriage":{"options":[{"presetId":"marriage.warm","weight":1}]},"stated":null}],"locations":[],"startPresence":[{"agentId":"becky","locationId":"hallway"},{"agentId":"ken","locationId":"hallway"}],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"some","when":"true"}],"defaultEnvironmentId":"party"}""";

        var payload = Assert.IsType<ScenarioSetup>(
            PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, "setup", json));

        Assert.Equal(2, payload.Cast.Count);
        Assert.Single(payload.Pairs);
    }

    /// <summary>
    /// D-034/D-045 (2026-11-28): the engine settings must SAY whether the close goes through the same extractor as the
    /// scene. A payload that omits it is not a defaults question, it is a configuration error with a named message - the
    /// programme's rule is that a missing config fails loudly, never silently.
    /// </summary>
    [Fact]
    public void EngineSettings_MissingCloseExtraction_FailsWithANamedField()
    {
        const string payload = """{"snapshotEveryK":1,"promptRetentionSteps":5,"suggestionsTopK":10,"tendencyInfluenceCap":0.5,"genesisClickSpread":0.1,"maxRepairsGenesis":2,"sectionBudgets":{"system":100,"self":100,"location":50,"history":50,"beliefs":50,"contract":50,"style":50,"format":50,"anchor":50,"frame":50},"channelFormat":{"publicTag":"public","covertTag":"covert","privateTag":"private"},"modelSeeds":[],"autoPlay":{"maxSteps":100},"sessionDefaults":{"tendencyInfluence":0.3,"crossingPropensityScale":1.0,"intensityFloor":1,"intensityCeiling":5,"genesisMode":"Review"},"routes":{"privateRoomMinAdmittedBand":1,"willingSlipMinAdmittedBand":1,"minPartyBeatsBeforeWillingRoute":7,"coverRouteAlignment":0.78,"talkSlipRouteAlignment":0.72,"willingSlipRouteAlignment":0.84,"privateRoomRouteAlignment":0.88,"nonFinishEndEnabled":true}}""";

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine", payload));

        Assert.Contains("closeExtraction", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("exposureRisk", false)]
    [InlineData("exposureRisk", true)]
    [InlineData("exposureRisk.stateBonus", false)]
    [InlineData("exposureRisk.stateBonus", true)]
    [InlineData("exposureRisk.stateBonus.maxTiers", false)]
    public void EngineSettings_MissingExposureStateBonusField_FailsCfg002(string field, bool asNull)
    {
        var json = EngineSettingsJson();
        var parts = field.Split('.');
        var parent = json;
        foreach (var part in parts[..^1])
            parent = parent[part]!.AsObject();
        if (asNull)
            parent[parts[^1]] = null;
        else
            parent.Remove(parts[^1]);

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Kind='EngineSettings'", error.Message, StringComparison.Ordinal);
        Assert.Contains("EntryId='engine.test'", error.Message, StringComparison.Ordinal);
        Assert.Contains($"Field='{field}'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void EngineSettings_AuthoredExposureMaxTiers_PreservesValue(int maxTiers)
    {
        var json = EngineSettingsJson();
        json["exposureRisk"]!["stateBonus"]!["maxTiers"] = maxTiers;

        var settings = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal(maxTiers, settings.ExposureRisk!.StateBonus.MaxTiers);
    }

    [Fact]
    public void EngineSettings_NegativeExposureMaxTiers_RetainsSchemaDiagnostic()
    {
        var json = EngineSettingsJson();
        json["exposureRisk"]!["stateBonus"]!["maxTiers"] = -1;

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains("exposureRisk.stateBonus.maxTiers", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"exposureRisk":""")]
    [InlineData("""{"exposureRisk":{"stateBonus":{"maxTiers":"wrong"}}}""")]
    [InlineData("""{"exposureRisk":{"stateBonus":{"maxTiers":null}}}""")]
    public void EngineSettings_MalformedJsonOrValue_RetainsSchemaDiagnostic(string json)
    {
        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains("payload is not valid JSON for this schema", error.Message, StringComparison.Ordinal);
        Assert.Contains("EntryId='engine.test'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void EngineSettings_ExposureOtherManMaxTierDelta_AcceptsZeroAndOne(int maxTierDelta)
    {
        var json = EngineSettingsJson();
        json["exposureRisk"]!["otherMan"]!["maxTierDelta"] = maxTierDelta;

        var settings = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal(maxTierDelta, settings.ExposureRisk!.OtherMan.MaxTierDelta);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void EngineSettings_ExposureOtherManMaxTierDelta_OutsideZeroToOne_FailsSeed001(int maxTierDelta)
    {
        var json = EngineSettingsJson();
        json["exposureRisk"]!["otherMan"]!["maxTierDelta"] = maxTierDelta;

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains("exposureRisk.otherMan.maxTierDelta", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EngineSettings_MissingExposureOtherManMaxTierDelta_FailsCfg002InsteadOfDefaultingToZero()
    {
        var json = EngineSettingsJson();
        json["exposureRisk"]!["otherMan"]!.AsObject().Remove("maxTierDelta");

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Kind='EngineSettings'", error.Message, StringComparison.Ordinal);
        Assert.Contains("EntryId='engine.test'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Field='exposureRisk.otherMan.maxTierDelta'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("exposureRisk.wifeWillingness", false, "DRAMA-SEED-001")]
    [InlineData("exposureRisk.wifeWillingness", true, "DRAMA-SEED-001")]
    [InlineData("exposureRisk.wifeWillingness.tierThresholds", false, "DRAMA-SEED-001")]
    [InlineData("exposureRisk.wifeWillingness.tierThresholds", true, "DRAMA-SEED-001")]
    [InlineData("exposureRisk.stateBonus", false, "DRAMA-CFG-002")]
    [InlineData("exposureRisk.stateBonus", true, "DRAMA-CFG-002")]
    [InlineData("exposureRisk.husbandCaution", false, "DRAMA-SEED-001")]
    [InlineData("exposureRisk.husbandCaution", true, "DRAMA-SEED-001")]
    [InlineData("exposureRisk.otherMan", false, "DRAMA-SEED-001")]
    [InlineData("exposureRisk.otherMan", true, "DRAMA-SEED-001")]
    [InlineData("exposureRisk.hardCeilings", false, "DRAMA-SEED-001")]
    [InlineData("exposureRisk.hardCeilings", true, "DRAMA-SEED-001")]
    public void EngineSettings_MissingOrNullExposureRiskSubObject_ThrowsConfigurationExceptionInsteadOfNullReference(
        string field,
        bool asNull,
        string expectedCode)
    {
        var json = EngineSettingsJson();
        var parts = field.Split('.');
        var parent = json;
        foreach (var part in parts[..^1])
            parent = parent[part]!.AsObject();
        if (asNull)
            parent[parts[^1]] = null;
        else
            parent.Remove(parts[^1]);

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal(expectedCode, error.Code);
        Assert.Contains($"Field='{field}'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(99)]
    public void EngineSettings_AdvanceResponseNonActBand_InvalidOrMissing_FailsSeed001(int? nonActBand)
    {
        var json = EngineSettingsJson();
        var advanceResponse = json["advanceResponse"]!.AsObject();
        if (nonActBand is null)
            advanceResponse.Remove("nonActBand");
        else
            advanceResponse["nonActBand"] = nonActBand.Value;

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains("advanceResponse.nonActBand", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AdvanceResponseSettings_RequireNonActBand_FailsCfg002WhenMissingOrUnauthored()
    {
        var valid = DramaFixtures.AdvanceResponsePolicy();
        Assert.Equal(1, valid.RequireNonActBand());

        var missing = valid with { NonActBand = null };
        var missingError = Assert.Throws<DramaConfigurationException>(() => missing.RequireNonActBand());
        Assert.Equal("DRAMA-CFG-002", missingError.Code);
        Assert.Contains("EngineSettings.advanceResponse.nonActBand", missingError.Message, StringComparison.Ordinal);

        var belowOne = valid with { NonActBand = 0 };
        var belowOneError = Assert.Throws<DramaConfigurationException>(() => belowOne.RequireNonActBand());
        Assert.Equal("DRAMA-CFG-002", belowOneError.Code);
        Assert.Contains("EngineSettings.advanceResponse.nonActBand", belowOneError.Message, StringComparison.Ordinal);

        var unauthored = valid with { NonActBand = 99 };
        var unauthoredError = Assert.Throws<DramaConfigurationException>(() => unauthored.RequireNonActBand());
        Assert.Equal("DRAMA-CFG-002", unauthoredError.Code);
        Assert.Contains("band 99", unauthoredError.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("director")]
    [InlineData("claimModes")]
    [InlineData("displayRisk")]
    [InlineData("placement")]
    public void EngineSettings_MissingPhase3PolicyBlock_FailsSeed001(string section)
    {
        var json = EngineSettingsJson();
        json.Remove(section);

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains($"Field='{section}'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EngineSettings_RequirePhase3Policies_FailCfg002WhenNull()
    {
        var valid = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", EngineSettingsJson().ToJsonString()));

        Assert.Equal(0.80m, valid.RequireDirector().HusbandAlignedUtility);
        Assert.Equal(0.30m, valid.RequireDirector().HusbandWatchingScale);
        Assert.Equal(0.25m, valid.RequireDirector().HusbandFacilitateOpenScale);
        Assert.Equal(0.30m, valid.RequireDirector().HusbandFacilitateCovertScale);
        Assert.Equal(0.25m, valid.RequireDirector().HusbandParticipatingScale);
        Assert.Equal(0.20m, valid.RequireDirector().HusbandCoupleScale);
        Assert.Equal(0.20m, valid.RequireDirector().HusbandConfrontScale);
        Assert.Equal(1.0m, valid.RequireDirector().HusbandMaxUtility);
        Assert.Equal(100m, valid.RequireClaimModes().AttachmentCeiling);
        Assert.Equal(40m, valid.RequireDisplayRisk().KnownAttentiveFloor);
        Assert.Equal(0.8m, valid.RequirePlacement().QuietHouseMultiplier);

        var directorError = Assert.Throws<DramaConfigurationException>(() => (valid with { Director = null }).RequireDirector());
        Assert.Equal("DRAMA-CFG-002", directorError.Code);
        Assert.Contains("EngineSettings.director", directorError.Message, StringComparison.Ordinal);

        var claimError = Assert.Throws<DramaConfigurationException>(() => (valid with { ClaimModes = null }).RequireClaimModes());
        Assert.Equal("DRAMA-CFG-002", claimError.Code);
        Assert.Contains("EngineSettings.claimModes", claimError.Message, StringComparison.Ordinal);

        var displayError = Assert.Throws<DramaConfigurationException>(() => (valid with { DisplayRisk = null }).RequireDisplayRisk());
        Assert.Equal("DRAMA-CFG-002", displayError.Code);
        Assert.Contains("EngineSettings.displayRisk", displayError.Message, StringComparison.Ordinal);

        var placementError = Assert.Throws<DramaConfigurationException>(() => (valid with { Placement = null }).RequirePlacement());
        Assert.Equal("DRAMA-CFG-002", placementError.Code);
        Assert.Contains("EngineSettings.placement", placementError.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("director", "husbandAlignedUtility", -0.1)]
    [InlineData("director", "husbandWatchingScale", 2.1)]
    [InlineData("director", "husbandFacilitateOpenScale", -0.1)]
    [InlineData("director", "husbandFacilitateCovertScale", 2.1)]
    [InlineData("director", "husbandParticipatingScale", -0.1)]
    [InlineData("director", "husbandCoupleScale", 2.1)]
    [InlineData("director", "husbandConfrontScale", -0.1)]
    [InlineData("director", "husbandMaxUtility", 2.1)]
    [InlineData("director", "displayMaxUtility", 2.1)]
    [InlineData("director", "displayMinUtility", 1.1)]
    [InlineData("director", "urgencyMin", 1.1)]
    [InlineData("claimModes", "attachmentCeiling", 0)]
    [InlineData("claimModes", "facadeThemeBonus", -1)]
    [InlineData("claimModes", "permittedArrangementWeight", 0)]
    [InlineData("claimModes", "permittedNoArrangementWeight", 0)]
    [InlineData("displayRisk", "knownAttentiveFloor", -1)]
    [InlineData("displayRisk", "knownAttentiveFloor", 101)]
    [InlineData("displayRisk", "attentiveNearRisk", -0.1)]
    [InlineData("displayRisk", "believedNearThrillBonus", -0.1)]
    [InlineData("placement", "quietHouseMultiplier", 0)]
    [InlineData("placement", "normalHouseMultiplier", -0.5)]
    public void EngineSettings_Phase3PolicyFieldOutOfBounds_FailsSeed001(string section, string field, double value)
    {
        var json = EngineSettingsJson();
        json[section]![field] = (decimal)value;

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains($"{section}.{field}", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EngineSettings_Phase3PolicyMissingInnerProperty_FailsSeed001WithoutDefaultingToZero()
    {
        var json = EngineSettingsJson();
        json["director"]!.AsObject().Remove("husbandAlignedUtility");

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains("husbandAlignedUtility", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EngineSettings_DirectorMaxOpenActContinuationBeats_RequiresNonNegativeInteger()
    {
        var omitted = EngineSettingsJson();
        omitted["director"]!.AsObject().Remove("maxOpenActContinuationBeats");
        var omittedError = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", omitted.ToJsonString()));
        Assert.Equal("DRAMA-SEED-001", omittedError.Code);
        Assert.Contains("maxOpenActContinuationBeats", omittedError.Message, StringComparison.Ordinal);

        var negative = EngineSettingsJson();
        negative["director"]!["maxOpenActContinuationBeats"] = -1;
        var negativeError = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", negative.ToJsonString()));
        Assert.Equal("DRAMA-SEED-001", negativeError.Code);
        Assert.Contains("director.maxOpenActContinuationBeats", negativeError.Message, StringComparison.Ordinal);

        var valid = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", EngineSettingsJson().ToJsonString()));
        Assert.Equal(0, valid.RequireDirector().RequireMaxOpenActContinuationBeats());

        var nullError = Assert.Throws<DramaConfigurationException>(
            () => (valid.RequireDirector() with { MaxOpenActContinuationBeats = null }).RequireMaxOpenActContinuationBeats());
        Assert.Equal("DRAMA-CFG-002", nullError.Code);
        Assert.Contains("maxOpenActContinuationBeats", nullError.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("recentActFamilyWindow", -1)]
    [InlineData("recentActFamilyPenalty", 0)]
    [InlineData("recentActFamilyPenalty", 1.1)]
    [InlineData("recentActFamilyPenaltyFloor", 0)]
    [InlineData("recentActFamilyPenaltyFloor", 0.90)]
    [InlineData("actBandFitSpread", -0.01)]
    [InlineData("actBandFitSpread", 0.30)]
    [InlineData("actBandFitFloor", 0)]
    [InlineData("actBandFitFloor", 1.1)]
    [InlineData("recentRouteOpenerDamping", 0)]
    [InlineData("recentRouteOpenerDamping", 1.1)]
    [InlineData("hesitantMaxWifeArousal", -1)]
    [InlineData("hesitantMaxWifeArousal", 101)]
    public void EngineSettings_DirectorVarietyAndBandFitFields_ValidateBounds(string field, double value)
    {
        var json = EngineSettingsJson();
        json["director"]![field] = field == "recentActFamilyWindow" ? (int)value : (decimal)value;
        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));
        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains($"director.{field}", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("finish", "refractoryBase", 0)]
    [InlineData("finish", "refractoryBase", -1)]
    [InlineData("finish", "refractoryRecoverySlope", -0.01)]
    [InlineData("finish", "refractoryMinBeats", -1)]
    [InlineData("finish", "refractoryMaxBeats", 1)]
    [InlineData("postEncounter", "maxBeats", 0)]
    [InlineData("postEncounter", "worldBeatsBeforeRealization", -1)]
    [InlineData("postEncounter", "worldBeatsBeforeRealization", 11)]
    public void EngineSettings_Phase4PolicyFieldOutOfBounds_FailsSeed001(string section, string field, double value)
    {
        var json = EngineSettingsJson();
        json[section]![field] = section == "postEncounter" ? (int)value : (decimal)value;

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains($"{section}.{field}", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("finish", "refractoryBase")]
    [InlineData("finish", "refractoryRecoverySlope")]
    [InlineData("finish", "refractoryMinBeats")]
    [InlineData("finish", "refractoryMaxBeats")]
    [InlineData("postEncounter", "maxBeats")]
    [InlineData("postEncounter", "worldBeatsBeforeRealization")]
    public void EngineSettings_Phase4PolicyMissingInnerProperty_FailsSeed001WithoutDefaultingToZero(string section, string field)
    {
        var json = EngineSettingsJson();
        json[section]!.AsObject().Remove(field);

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains(field, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EngineSettings_MissingPostEncounterBlock_AndRequireHelpers_FailExplicitly()
    {
        var json = EngineSettingsJson();
        json.Remove("postEncounter");

        var schemaError = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));
        Assert.Equal("DRAMA-SEED-001", schemaError.Code);
        Assert.Contains("Field='postEncounter'", schemaError.Message, StringComparison.Ordinal);

        var valid = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", EngineSettingsJson().ToJsonString()));
        Assert.Equal(9m, valid.RequireFinish().RequireRefractoryBase());
        Assert.Equal(10, valid.RequirePostEncounter().MaxBeats);
        Assert.Equal(2, valid.RequirePostEncounter().WorldBeatsBeforeRealization);

        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(
            () => (valid with { Finish = null }).RequireFinish()).Code);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(
            () => (valid with { PostEncounter = null }).RequirePostEncounter()).Code);
    }

    [Theory]
    [InlineData("minWords", 0)]
    [InlineData("maxWords", 19)]
    [InlineData("maxSentences", 0)]
    public void EngineSettings_PrivateTargetFieldOutOfBounds_FailsSeed001(string field, int value)
    {
        var json = EngineSettingsJson();
        json["privateTarget"]![field] = value;

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains($"privateTarget.{field}", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("minWords")]
    [InlineData("maxWords")]
    [InlineData("maxSentences")]
    public void EngineSettings_PrivateTargetMissingInnerProperty_FailsSeed001WithoutDefaultingToZero(string field)
    {
        var json = EngineSettingsJson();
        json["privateTarget"]!.AsObject().Remove(field);

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains(field, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EngineSettings_MissingPrivateTargetBlock_AndRequireHelper_FailExplicitly()
    {
        var json = EngineSettingsJson();
        json.Remove("privateTarget");

        var schemaError = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));
        Assert.Equal("DRAMA-SEED-001", schemaError.Code);
        Assert.Contains("Field='privateTarget'", schemaError.Message, StringComparison.Ordinal);

        var valid = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", EngineSettingsJson().ToJsonString()));
        var privateTarget = valid.RequirePrivateTarget();
        Assert.Equal(20, privateTarget.MinWords);
        Assert.Equal(80, privateTarget.MaxWords);
        Assert.Equal(2, privateTarget.MaxSentences);

        var cfgError = Assert.Throws<DramaConfigurationException>(
            () => (valid with { PrivateTarget = null }).RequirePrivateTarget());
        Assert.Equal("DRAMA-CFG-002", cfgError.Code);
        Assert.Contains("EngineSettings.privateTarget", cfgError.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("attentivenessPerNoticed", -1)]
    [InlineData("attentivenessPerNoticed", 101)]
    [InlineData("perceptivenessPerNoticed", -1)]
    [InlineData("attentivenessPerNearDiscovery", -1)]
    [InlineData("perceptivenessPerNearDiscovery", 101)]
    [InlineData("maxAttentivenessGainPerStep", -1)]
    [InlineData("maxPerceptivenessGainPerStep", 101)]
    public void EngineSettings_AwarenessFieldOutOfBounds_FailsExplicitly(string field, double value)
    {
        var json = EngineSettingsJson();
        json["awareness"]![field] = (decimal)value;

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains($"awareness.{field}", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EngineSettings_MissingAwarenessBlock_AndRequireHelper_FailExplicitly()
    {
        var json = EngineSettingsJson();
        json.Remove("awareness");

        var schemaError = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));
        Assert.Equal("DRAMA-SEED-001", schemaError.Code);
        Assert.Contains("Field='awareness'", schemaError.Message, StringComparison.Ordinal);

        var valid = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", EngineSettingsJson().ToJsonString()));
        var awareness = valid.RequireAwareness();
        Assert.Equal(5m, awareness.AttentivenessPerNoticed);
        Assert.Equal(2m, awareness.PerceptivenessPerNoticed);
        Assert.Equal(3m, awareness.AttentivenessPerNearDiscovery);
        Assert.Equal(1m, awareness.PerceptivenessPerNearDiscovery);
        Assert.Equal(10m, awareness.MaxAttentivenessGainPerStep);
        Assert.Equal(4m, awareness.MaxPerceptivenessGainPerStep);

        var cfgError = Assert.Throws<DramaConfigurationException>(
            () => (valid with { Awareness = null }).RequireAwareness());
        Assert.Equal("DRAMA-CFG-002", cfgError.Code);
        Assert.Contains("EngineSettings.awareness", cfgError.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("confrontJealousy", -1)]
    [InlineData("confrontJealousy", 101)]
    [InlineData("confrontTension", -1)]
    [InlineData("confrontDiscretion", 101)]
    [InlineData("giveSpaceCompersionFloor", -1)]
    [InlineData("giveSpaceVoyeurismCeiling", 101)]
    [InlineData("joinCompersion", -1)]
    [InlineData("joinAssertiveness", 101)]
    [InlineData("watchVoyeurism", -1)]
    [InlineData("watchRiskTolerance", 101)]
    public void EngineSettings_HusbandResponseFieldOutOfBounds_FailsExplicitly(string field, double value)
    {
        var json = EngineSettingsJson();
        json["husbandResponse"]![field] = (decimal)value;

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains($"husbandResponse.{field}", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EngineSettings_MissingHusbandResponseBlock_AndRequireHelper_FailExplicitly()
    {
        var json = EngineSettingsJson();
        json.Remove("husbandResponse");

        var schemaError = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", json.ToJsonString()));
        Assert.Equal("DRAMA-SEED-001", schemaError.Code);
        Assert.Contains("Field='husbandResponse'", schemaError.Message, StringComparison.Ordinal);

        var valid = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "engine.test", EngineSettingsJson().ToJsonString()));
        var response = valid.RequireHusbandResponse();
        Assert.Equal(60m, response.ConfrontJealousy);
        Assert.Equal(55m, response.ConfrontTension);
        Assert.Equal(50m, response.ConfrontDiscretion);
        Assert.Equal(55m, response.GiveSpaceCompersionFloor);
        Assert.Equal(45m, response.GiveSpaceVoyeurismCeiling);
        Assert.Equal(60m, response.JoinCompersion);
        Assert.Equal(60m, response.JoinAssertiveness);
        Assert.Equal(60m, response.WatchVoyeurism);
        Assert.Equal(40m, response.WatchRiskTolerance);

        var cfgError = Assert.Throws<DramaConfigurationException>(
            () => (valid with { HusbandResponse = null }).RequireHusbandResponse());
        Assert.Equal("DRAMA-CFG-002", cfgError.Code);
        Assert.Contains("EngineSettings.husbandResponse", cfgError.Message, StringComparison.Ordinal);
    }

    private static JsonObject EngineSettingsJson()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "EngineSettings", "engine.md");
        var payload = ContentPackFormat.ReadEntry(File.ReadAllText(path)).PayloadJson;
        return JsonNode.Parse(payload)!.AsObject();
    }

    [Fact]
    public void JoinStorylet_MissingAuthoredPath_FailsCfg002()
    {
        const string payload =
            """{"initiator":{"role":"wife"},"intention":{"predicate":"true","strength":"0.5"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":["advance:join"],"participantSpec":{"otherMen":{"mode":"Exact","min":1,"max":1,"scope":"OutsideCurrentEncounter","symmetricSlots":false,"requiresJoinConsent":true},"husband":"Optional","allowInSharedEncounter":true,"budgetCost":1},"checks":[],"effects":[],"contract":{"mustInclude":[],"mustNot":[],"stopCondition":"stop","covertActions":[]},"tempo":"tempo.1","duration":{"min":10,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":5,"scope":"Storylet"},"milestones":[],"closesBasins":[]}""";

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "group.invite-join", payload));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Field='joinPath'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Timeframe_MissingHistoryWindowMemory_FailsCfg002NamingTheEntryAndField()
    {
        // D-501: every timeframe must author historyWindow.memory; a legacy/third-party payload without it is refused by
        // name rather than defaulted in code.
        const string json =
            """{"start":{"dayIndex":0,"minuteOfDay":600},"spanMinutes":240,"endBehavior":"Close","intensityEnvelope":[],"historyWindow":{"steps":5,"hours":2},"chapterUnit":"night","days":1}""";

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.TimeframeProfile, "timeframe.test", json));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Kind='TimeframeProfile'", error.Message, StringComparison.Ordinal);
        Assert.Contains("EntryId='timeframe.test'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Field='historyWindow.memory'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Timeframe_MissingAMemoryField_FailsCfg002NamingThatField_EvenWhenZeroIsLegal()
    {
        // excerptOlderBeats may legally be 0, so a missing field cannot be distinguished from a valid 0 by the typed
        // record: the raw presence check names it as a configuration failure.
        const string json =
            """{"start":{"dayIndex":0,"minuteOfDay":600},"spanMinutes":240,"endBehavior":"Close","intensityEnvelope":[],"historyWindow":{"steps":5,"hours":2,"memory":{"fullRecentBeats":1,"excerptSentences":2,"excerptMaxChars":400}},"chapterUnit":"night","days":1}""";

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.TimeframeProfile, "timeframe.test", json));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Field='historyWindow.memory.excerptOlderBeats'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Timeframe_InvalidMemoryTierValues_FailTheCatalogSchema()
    {
        static DramaConfigurationException Validate(string memory) => Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(
                CatalogKinds.TimeframeProfile,
                "timeframe.test",
                """{"start":{"dayIndex":0,"minuteOfDay":600},"spanMinutes":240,"endBehavior":"Close","intensityEnvelope":[],"historyWindow":{"steps":5,"hours":2,"memory":"""
                + memory
                + """},"chapterUnit":"night","days":1}"""));

        var fullZero = Validate("""{"fullRecentBeats":0,"excerptOlderBeats":4,"excerptSentences":2,"excerptMaxChars":400}""");
        Assert.Equal("DRAMA-SEED-001", fullZero.Code);
        Assert.Contains("historyWindow.memory.fullRecentBeats", fullZero.Message, StringComparison.Ordinal);

        var negativeOlder = Validate("""{"fullRecentBeats":1,"excerptOlderBeats":-1,"excerptSentences":2,"excerptMaxChars":400}""");
        Assert.Equal("DRAMA-SEED-001", negativeOlder.Code);
        Assert.Contains("historyWindow.memory.excerptOlderBeats", negativeOlder.Message, StringComparison.Ordinal);

        var sentencesZero = Validate("""{"fullRecentBeats":1,"excerptOlderBeats":4,"excerptSentences":0,"excerptMaxChars":400}""");
        Assert.Equal("DRAMA-SEED-001", sentencesZero.Code);
        Assert.Contains("historyWindow.memory.excerptSentences", sentencesZero.Message, StringComparison.Ordinal);

        var charsZero = Validate("""{"fullRecentBeats":1,"excerptOlderBeats":4,"excerptSentences":2,"excerptMaxChars":0}""");
        Assert.Equal("DRAMA-SEED-001", charsZero.Code);
        Assert.Contains("historyWindow.memory.excerptMaxChars", charsZero.Message, StringComparison.Ordinal);

        var tooManyFull = Validate("""{"fullRecentBeats":6,"excerptOlderBeats":4,"excerptSentences":2,"excerptMaxChars":400}""");
        Assert.Equal("DRAMA-SEED-001", tooManyFull.Code);
        Assert.Contains("historyWindow.memory.fullRecentBeats", tooManyFull.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(ValidAndInvalidSamples))]
    public void ValidPayload_PassesValidation(string kind, string validJson, string _)
    {
        if (kind == CatalogKinds.EngineSettings)
        {
            var enginePath = Path.Combine(
                TestRepositoryRoot.Find(),
                "content",
                "drama",
                "EngineSettings",
                "engine.md");
            validJson = ContentPackFormat.ReadEntry(File.ReadAllText(enginePath)).PayloadJson;
        }

        var payload = PayloadSchemaValidator.Validate(kind, "test-entry", validJson);
        Assert.NotNull(payload);
    }

    [Theory]
    [MemberData(nameof(ValidAndInvalidSamples))]
    public void InvalidPayload_ThrowsSeedDiagnostic(string kind, string _, string invalidJson)
    {
        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(kind, "test-entry", invalidJson));
        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains(kind, ex.Message);
        Assert.Contains("test-entry", ex.Message);
    }

    [Fact]
    public void CharacterDefinition_WithoutHusbandReference_IsANamedSchemaFailure()
    {
        const string json = """{"identity":{"source":"ScenarioCharacter"},"presets":{"personality":{"options":[{"presetId":"p1","weight":1}]},"sexualSelf":{"options":[{"presetId":"s1","weight":1}]}},"hardLimits":[],"statedFacts":[],"voice":"soft","speechProfile":{"vocalMin":0,"vocalMax":3,"explicitMin":0,"explicitMax":2,"adoration":"Praise"}}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.CharacterDefinition, "test-entry", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("husbandReference", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CharacterDefinition_WithAnUnknownHusbandReference_IsANamedSchemaFailure()
    {
        const string json = """{"identity":{"source":"ScenarioCharacter"},"presets":{"personality":{"options":[{"presetId":"p1","weight":1}]},"sexualSelf":{"options":[{"presetId":"s1","weight":1}]}},"hardLimits":[],"statedFacts":[],"voice":"soft","speechProfile":{"vocalMin":0,"vocalMax":3,"explicitMin":0,"explicitMax":2,"adoration":"Praise","husbandReference":"Dominate"}}""";

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.CharacterDefinition, "test-entry", json));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("speechProfile.husbandReference", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EngineSettings_SpeechBlockMissingARequiredFacadeField_IsANamedSeedFailure()
    {
        // D-568: when the speech block is present the four facade-voice fields are required; omitting one of them
        // fails DRAMA-SEED-001 and names the missing speech.<field>. A payload without a speech block stays untouched.
        var enginePath = Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "EngineSettings", "engine.md");
        var root = JsonNode.Parse(
            ContentPackFormat.ReadEntry(File.ReadAllText(enginePath)).PayloadJson)!.AsObject();
        root["speech"]!.AsObject().Remove("facadeWhisperCeiling");

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, "test-entry", root.ToJsonString()));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("speech.facadeWhisperCeiling", ex.Message, StringComparison.Ordinal);
    }

    // W7 Option A: interest is either a constant number (every non-ladder family) or a CEL expression. Both forms
    // normalise to CEL source text at the payload layer, so the rest of the pipeline sees one shape.
    private const string StoryletTemplate = """
        {"initiator":{"role":"wife"},"intention":{"predicate":"agent(wife).need.intimacy > 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":__INTEREST__,"tags":["ladder"],"exposureTier":"none","publicContact":"open","checks":[],"effects":[],"contract":{"mustInclude":[],"mustNot":[],"stopCondition":"stop","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
        """;

    [Theory]
    [InlineData("8", "8")]
    [InlineData("\"8\"", "8")]
    [InlineData("\"8 + (agent(wife).need.intimacy - 50) / 2\"", "8 + (agent(wife).need.intimacy - 50) / 2")]
    public void StoryletInterest_AcceptsANumberOrACelExpression(string authored, string expected)
    {
        var payload = (Storylet)PayloadSchemaValidator.Validate(
            CatalogKinds.Storylet, "test-entry", StoryletTemplate.Replace("__INTEREST__", authored));

        Assert.Equal(expected, payload.Interest);
    }

    [Fact]
    public void StoryletInterest_RejectsANonNumberNonStringValue()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => PayloadSchemaValidator.Validate(
            CatalogKinds.Storylet, "test-entry", StoryletTemplate.Replace("__INTEREST__", "true")));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("interest", ex.Message);
    }
}
