using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;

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
            """{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true}],"effects":["set('need.intimacy', 50)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Who kissed whom."}""",
            """{"category":"LoadBearing","args":[],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"hint"}""",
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
            """{"subjectRole":"wife","entry":"agent('self').need.intimacy > 50","exit":"agent('self').need.intimacy < 30","progress":[],"crossingSupport":"0.5"}""",
            """{"subjectRole":"wife","entry":"true","exit":"true","progress":[]}""",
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
            """{"rung":1,"label":"Warm","directives":{"scene":"s","prose":"p","voice":"v","tone":"t","focus":"f","heat":"h"},"rulesOfThumb":["r"],"avoid":[],"imageNarrativePhase":"Explicit"}""",
            """{"rung":0,"label":"Warm","directives":{"scene":"s","prose":"p","voice":"v","tone":"t","focus":"f","heat":"h"},"rulesOfThumb":[],"avoid":[],"imageNarrativePhase":"Explicit"}""",
        };
        yield return new object[]
        {
            CatalogKinds.TimeframeProfile,
            """{"start":{"dayIndex":0,"minuteOfDay":600},"spanMinutes":240,"endBehavior":"Close","intensityEnvelope":[],"historyWindow":{"steps":5,"hours":2}}""",
            """{"start":{"dayIndex":0,"minuteOfDay":600},"spanMinutes":0,"endBehavior":"Close","intensityEnvelope":[],"historyWindow":{"steps":5,"hours":2}}""",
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
            """{"maxRepairs":2,"perClass":{"Crossing":"RejectStep","Disclosure":"RejectStep","Perception":"RejectStep","Commitment":"RejectStep","Presence":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","Format":"AcceptWithDeviation","Leak":"RejectStep","Boundary":"RejectStep"},"deterministic":{"wordBandTolerancePercent":10,"absentNameCheck":true,"covertLeakCheck":true}}""",
            """{"maxRepairs":2,"perClass":{"Crossing":"RejectStep","Disclosure":"RejectStep","Perception":"RejectStep","Commitment":"RejectStep","Presence":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","Format":"AcceptWithDeviation","Leak":"RejectStep"},"deterministic":{"wordBandTolerancePercent":10,"absentNameCheck":true,"covertLeakCheck":true}}""",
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
            """{"snapshotEveryK":1,"promptRetentionSteps":5,"suggestionsTopK":10,"tendencyInfluenceCap":0.5,"genesisClickSpread":0.1,"maxRepairsGenesis":2,"sectionBudgets":{"system":100,"self":100,"location":50,"history":50,"beliefs":50,"contract":50,"style":50,"format":50},"channelFormat":{"publicTag":"public","covertTag":"covert","privateTag":"private"},"modelSeeds":[{"role":"DramaRender","temperature":0.7,"topP":0.9,"maxTokens":2048,"thinking":"on"}],"autoPlay":{"maxSteps":100},"sessionDefaults":{"tendencyInfluence":0.3,"crossingPropensityScale":1.0,"intensityFloor":1,"intensityCeiling":5,"genesisMode":"Review"}}""",
            """{"snapshotEveryK":1,"promptRetentionSteps":5,"suggestionsTopK":10,"tendencyInfluenceCap":1.5,"genesisClickSpread":0.1,"maxRepairsGenesis":2,"sectionBudgets":{"system":100,"self":100,"location":50,"history":50,"beliefs":50,"contract":50,"style":50,"format":50},"channelFormat":{"publicTag":"public","covertTag":"covert","privateTag":"private"},"modelSeeds":[],"autoPlay":{"maxSteps":100},"sessionDefaults":{"tendencyInfluence":0.3,"crossingPropensityScale":1.0,"intensityFloor":1,"intensityCeiling":5,"genesisMode":"Review"}}""",
        };
        yield return new object[]
        {
            CatalogKinds.WritingStyle,
            """{"directives":["Use vivid prose"],"perspective":"third","tense":"past","avoid":["clichés"]}""",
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
            """{"identity":{"source":"ScenarioCharacter"},"presets":{"personality":{"options":[{"presetId":"p1","weight":1}]},"sexualSelf":{"options":[{"presetId":"s1","weight":1}]}},"hardLimits":[],"statedFacts":[],"voice":"soft"}""",
            """{"identity":{"source":"ScenarioCharacter"},"presets":{"personality":{"options":[]},"sexualSelf":{"options":[{"presetId":"s1","weight":1}]}},"hardLimits":[],"statedFacts":[],"voice":"soft"}""",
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
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","cast":[],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[]}""",
            """{"timeframeId":"tf.1","writingStyleId":"ws.1","cast":[],"pairs":[],"couples":[],"locations":[{"id":"l1","label":"Room","privacy":150,"adjacent":[]}],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[]}""",
        };
    }

    [Theory]
    [MemberData(nameof(ValidAndInvalidSamples))]
    public void ValidPayload_PassesValidation(string kind, string validJson, string _)
    {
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
}
