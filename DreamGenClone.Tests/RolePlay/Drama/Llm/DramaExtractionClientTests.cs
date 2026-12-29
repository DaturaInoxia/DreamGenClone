using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// T-S2-38: recorded-fixture contract tests for the DramaExtraction client — a planned outcome confirmation, a
/// prose-originated fact, operator provenance, one repair of an unusable answer, and the missing-row failure.
/// </summary>
public sealed class DramaExtractionClientTests
{
    [Fact]
    public void LiterarySceneEvidence_DoesNotDiscardIndependentCovertEvidence()
    {
        const string quote = "her hand resting on the green felt";
        var discards = new List<ExtractionDiscard>();
        var facts = LiteraryEvidence.KeepNewFacts(
        [
            DramaVerifyFixtures.Fact("becky", "fact.crossing", channel: "Public", evidence: quote),
            DramaVerifyFixtures.Fact("becky", "fact.crossing", channel: "Covert", evidence: quote),
        ], [quote], discards, "A new beat.");

        Assert.Equal("Covert", Assert.Single(facts).Channel);
        Assert.Single(discards);
    }
    [Theory]
    [InlineData("nobody notices her hand resting on the green felt")]
    [InlineData("nobody notices")]
    public async Task Extract_LiteraryEvidence_CannotMintFactsEvenWhenTheModelReportsIt(string passage)
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts);
        var request = Request(scene: "She leans in. " + passage + ".") with
        {
            ExcludedScenePassages = [passage],
        };
        var result = await new DramaExtractionClient(
            completion, new FixedModelResolver(AppFunction.DramaExtraction)).ExtractAsync(request);

        Assert.Empty(result.Facts);
        Assert.Contains(result.Discarded, discard => discard.Reason.Contains("literary", StringComparison.Ordinal));
        Assert.DoesNotContain(passage, completion.Requests[0].User, StringComparison.Ordinal);
        Assert.Equal(1, completion.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Extract_ReplayedActionCannotConfirmCheck_ButNewActionStillCan(bool repair)
    {
        const string replay = "She rests her hand on the felt.";
        const string next = "her fingertips find his knee beneath the table";
        var publicFacts = ValidFacts.Replace("\"channel\":\"Covert\"", "\"channel\":\"Public\"", StringComparison.Ordinal);
        var completion = new ScriptedCompletionClient(publicFacts);
        var request = Request(scene: replay + " " + next) with { ExcludedScenePassages = [replay] };
        var result = await new DramaExtractionClient(
            completion, new FixedModelResolver(AppFunction.DramaExtraction)).ExtractAsync(request);

        Assert.Equal("kiss", Assert.Single(result.Facts).PlannedCheckId);
        Assert.Contains(next, completion.Requests[0].User, StringComparison.Ordinal);
        Assert.DoesNotContain(replay, completion.Requests[0].User, StringComparison.Ordinal);

        var replayedClient = new DramaExtractionClient(
            repair ? new ScriptedCompletionClient("not JSON", publicFacts) : new ScriptedCompletionClient(publicFacts),
            new FixedModelResolver(AppFunction.DramaExtraction));
        var replayed = await replayedClient.ExtractAsync(request with { ExcludedScenePassages = [next] });
        Assert.Empty(replayed.Facts);
        Assert.Equal(repair ? 2 : 1, replayed.Attempts);
        Assert.Contains(replayed.Discarded, discard => discard.Reason.Contains("planned outcome", StringComparison.Ordinal));

        var inventedEvidence = publicFacts.Replace(next, "their hands meet underneath the table", StringComparison.Ordinal);
        var inventedClient = new DramaExtractionClient(
            repair ? new ScriptedCompletionClient("not JSON", inventedEvidence) : new ScriptedCompletionClient(inventedEvidence),
            new FixedModelResolver(AppFunction.DramaExtraction));
        var invented = await inventedClient.ExtractAsync(request);
        Assert.Empty(invented.Facts);
        Assert.Contains(invented.Discarded, discard => discard.Reason.Contains("absent from the new scene", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Extract_AmbiguousLiterarySpan_FailsBeforeCallingTheModel()
    {
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));
        var error = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.ExtractAsync(
            Request(scene: "She waits. She waits.") with { ExcludedScenePassages = ["She waits."] }));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Equal(0, completion.Calls);
    }
    private const string ValidFacts = """
        {"facts":[
          {"agentId":"becky","factTypeId":"fact.crossing","plannedCheckId":"kiss",
           "args":{"a":"becky","b":"dean"},"channel":"Covert","confidence":0.7,
           "evidenceSpan":"her fingertips find his knee beneath the table"}
        ]}
        """;

    private const string ProseOnlyFacts = """
        {"facts":[
          {"agentId":"becky","factTypeId":"fact.perception","plannedCheckId":null,
           "args":{"a":"becky","b":"dean"},"channel":"Public","confidence":0.6,
           "evidenceSpan":"nobody notices her hand resting on the green felt"}
        ]}
        """;

    private const string OutOfCatalogFacts = """
        {"facts":[
          {"agentId":"becky","factTypeId":"fact.not-in-the-catalog","plannedCheckId":null,
           "args":{"a":"becky"},"channel":"Public","confidence":0.6,"evidenceSpan":"something"}
        ]}
        """;

    /// <summary>A verdict accepting a prose-originated claim, and one refusing it as a misreading.</summary>
    private const string ProseClaimConfirmed = """{"establishes": true, "reason": "the passage shows it happening"}""";

    private const string ProseClaimRefuted = """{"establishes": false, "reason": "the passage is atmosphere"}""";

    [Fact]
    public async Task Extract_ValidFacts_ReturnsConfirmedPlannedOutcome()
    {
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        Assert.Equal(1, result.Attempts);
        var fact = Assert.Single(result.Facts);
        Assert.Equal("becky", fact.AgentId);
        Assert.Equal("fact.crossing", fact.FactTypeId);
        Assert.Equal("kiss", fact.PlannedCheckId);
        Assert.Equal(FactChannels.Covert, fact.Channel);
        Assert.Equal(FactProvenance.Prose, fact.Provenance);
        Assert.Equal(0.7m, fact.Confidence);
        Assert.Equal("becky", fact.Args["a"]);

        var call = Assert.Single(result.Calls);
        Assert.Equal("DramaExtraction", call.Role);
        Assert.Equal("extraction", call.Purpose);
    }

    [Fact]
    public async Task Extract_ProseOriginatedFact_CarriesProseProvenance()
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts, ProseClaimConfirmed);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        var fact = Assert.Single(result.Facts);
        Assert.Null(fact.PlannedCheckId);
        Assert.Equal(FactProvenance.Prose, fact.Provenance);
    }

    /// <summary>
    /// B8 (2026-11-28, session 4b579265): the adjudicator refused `courted` three times on plain courtship, and each refusal
    /// lost the event for the dyad and the theme layer. A QUALITATIVE claim survives a refusal at reduced confidence; a
    /// load-bearing one still dies, because that is the guard SESSION SURVIVAL installed against a poker rule reading as a
    /// disclosure.
    /// </summary>
    [Fact]
    public async Task Extract_RefusedQualitativeClaim_IsKeptAtLowerConfidence()
    {
        const string courted = """
            {"facts":[
              {"agentId":"becky","factTypeId":"courted","plannedCheckId":null,
               "args":{"a":"dean","b":"becky"},"channel":"Public","confidence":0.8,
               "evidenceSpan":"nobody notices her hand resting on the green felt"}
            ]}
            """;
        var completion = new ScriptedCompletionClient(courted, ProseClaimRefuted);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(extraFactTypeId: "courted"));

        var fact = Assert.Single(result.Facts);
        Assert.Equal("courted", fact.FactTypeId);
        Assert.True(fact.Confidence < 0.8m, $"the kept claim must lose confidence, got {fact.Confidence}");
        Assert.Empty(result.Discarded);
    }

    /// <summary>
    /// B4 (2026-11-28, session 4b579265): a Covert `watched` claim whose evidence is in the SCENE was discarded as ungrounded,
    /// and the gaze left the state. The looking is on the page; only whether the target noticed is covert. The claim is now
    /// grounded in the scene as well as the position text.
    /// </summary>
    [Fact]
    public async Task Extract_CovertObservationQuotingTheScene_IsGrounded()
    {
        const string watched = """
            {"facts":[
              {"agentId":"becky","factTypeId":"watched","plannedCheckId":null,
               "args":{"a":"ken","b":"becky"},"channel":"Covert","confidence":0.7,
               "evidenceSpan":"Nobody notices her hand resting on the green felt"}
            ]}
            """;
        var completion = new ScriptedCompletionClient(watched, ProseClaimConfirmed);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(extraFactTypeId: "watched"));

        var fact = Assert.Single(result.Facts);
        Assert.Equal("watched", fact.FactTypeId);
        Assert.Empty(result.Discarded);
    }

    [Fact]
    public async Task Extract_RefusedCrossingClaim_IsStillDiscarded()
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts, ProseClaimRefuted);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        Assert.Empty(result.Facts);
        Assert.Single(result.Discarded);
    }

    /// <summary>
    /// D-160 T0.1 (2026-12-02): the adjudicator used to be told only the fact-type id, so it asked whether the future
    /// event HAPPENED and refused every commitment the extractor correctly reported (session <c>9373e52d</c> step 5).
    /// The judge now receives the type's own definition and outcome class, so it can tell a promise from an event.
    /// </summary>
    [Fact]
    public async Task Extract_ProseCommitmentClaim_AdjudicationPromptCarriesTheTypesDefinition()
    {
        const string appointment = """
            {"facts":[
              {"agentId":"becky","factTypeId":"planned","plannedCheckId":null,
               "args":{"a":"dean","b":"becky"},
               "channel":"Public","confidence":0.8,
               "evidenceSpan":"Ask me at two in the morning when the punch has done its work."}
            ]}
            """;
        var completion = new ScriptedCompletionClient(appointment, ProseClaimConfirmed);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(
            extraFactTypeId: "planned",
            scene: "Ask me at two in the morning when the punch has done its work."));

        var fact = Assert.Single(result.Facts);
        Assert.Equal("planned", fact.FactTypeId);

        // The extraction call is first; the adjudication call second.
        Assert.Equal(2, completion.Requests.Count);
        var adjudication = completion.Requests[1];
        Assert.Contains(AdjudicationPromptTemplate.SystemPrompt[..40], adjudication.System, StringComparison.Ordinal);
        Assert.Contains("\"definition\":", adjudication.User, StringComparison.Ordinal);
        Assert.Contains("test extraction hint", adjudication.User, StringComparison.Ordinal);
        Assert.Contains("\"outcomeClass\":\"Perception\"", adjudication.User, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Extract_OperatorPosition_CarriesOperatorProvenance()
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts, ProseClaimConfirmed);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(operatorControl: true));

        var fact = Assert.Single(result.Facts);
        Assert.Equal(FactProvenance.Operator, fact.Provenance);
    }

    [Fact]
    public async Task Extract_OutOfCatalogFact_IsDiscardedWithoutARepairCall()
    {
        var completion = new ScriptedCompletionClient(OutOfCatalogFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        // A malformed fact is a claim, not an unusable response: the client keeps the readable response, discards the
        // claim with its reason, and does not spend a repair call or fail the step over it.
        Assert.Equal(1, result.Attempts);
        Assert.Single(result.Calls);
        Assert.Empty(result.Facts);
        var discard = Assert.Single(result.Discarded);
        Assert.Equal("fact.not-in-the-catalog", discard.FactTypeId);
        Assert.Contains("fact.not-in-the-catalog", discard.Reason, StringComparison.Ordinal);
        Assert.Contains("prose extraction", discard.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): an answer that stays unreadable after its one repair is treated as
    /// SILENCE. The client keeps the two calls, returns no facts, and returns a journalable record (code + reason)
    /// instead of throwing <c>DRAMA-EXT-001</c>: the step must commit and withhold any planned lands outcome, not die.
    /// </summary>
    [Fact]
    public async Task Extract_UnusableAfterOneRepair_ReturnsSilenceWithAJournalableRecord()
    {
        var completion = new ScriptedCompletionClient("no json", "still no json");
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        Assert.Empty(result.Facts);
        Assert.Empty(result.Discarded);
        Assert.Equal(2, result.Attempts);
        Assert.Equal(2, completion.Calls);
        Assert.Equal(2, result.Calls.Count);

        Assert.NotNull(result.Unusable);
        var unusable = result.Unusable!;
        Assert.Equal("DRAMA-EXT-003", unusable.Code);
        Assert.NotEqual("DRAMA-EXT-001", unusable.Code);
        Assert.Contains("unusable after one repair", unusable.Reason, StringComparison.Ordinal);
        Assert.Contains("treats it as silence", unusable.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Extract_MalformedJson_UsesExistingRepairPath()
    {
        var completion = new ScriptedCompletionClient("{\"facts\":[{\"evidenceSpan\":\"line\nbreak\"}]}", ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        Assert.Equal(2, result.Attempts);
        Assert.Equal(2, result.Calls.Count);
        Assert.Single(result.Facts);
        Assert.Null(result.Unusable);
    }

    [Fact]
    public async Task Extract_MalformedJsonAfterRepair_ReturnsJournalableUnusableAnswer()
    {
        var completion = new ScriptedCompletionClient("no json", "{\"facts\":[{\"evidenceSpan\":\"line\nbreak\"}]}");
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        Assert.Equal(2, result.Attempts);
        Assert.Equal(2, result.Calls.Count);
        Assert.Empty(result.Facts);
        Assert.Equal("DRAMA-EXT-003", Assert.IsType<ExtractionUnusable>(result.Unusable).Code);
    }

    /// <summary>
    /// The amendment covers the model's unreadable ANSWER only. A malformed REQUEST is still a configuration error and
    /// still fails loudly: no model call is made and nothing is folded into the silence record.
    /// </summary>
    [Fact]
    public async Task Extract_MalformedRequest_StillFailsLoudly()
    {
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var noPositions = new ExtractionRequest(
            "session-1",
            "step-1",
            1,
            300,
            [],
            [DramaVerifyFixtures.Check()],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            Locations: Locations());

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.ExtractAsync(noPositions));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    [Theory]
    [InlineData(ValidFacts)]
    [InlineData("""{"facts":[]}""")]
    public async Task Extract_NullCovertPrivateText_FailsBeforeCallingModel(string response)
    {
        var completion = new ScriptedCompletionClient(response);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));
        var request = Request();
        request = request with
        {
            Positions = [request.Positions[0] with { CovertPrivateText = null! }],
        };

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.ExtractAsync(request));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("step-1", ex.Message, StringComparison.Ordinal);
        Assert.Contains("becky", ex.Message, StringComparison.Ordinal);
        Assert.Contains("CovertPrivateText", ex.Message, StringComparison.Ordinal);
        Assert.Equal(0, completion.Calls);
    }

    [Fact]
    public async Task Extract_PlannedNongarmentWithEmptyCovertText_PassesWithoutProseGrounding()
    {
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(covertPrivateText: string.Empty));

        Assert.Equal("kiss", Assert.Single(result.Facts).PlannedCheckId);
        Assert.Empty(result.Discarded);
        Assert.Equal(1, completion.Calls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("kiss")]
    public async Task Extract_GarmentClaim_GroundsAgainstCovertParagraph(string? plannedCheckId)
    {
        var plannedJson = System.Text.Json.JsonSerializer.Serialize(plannedCheckId);
        var facts = $$"""
            {"facts":[
              {"agentId":"becky","factTypeId":"garment-removed","plannedCheckId":{{plannedJson}},
               "args":{"agent":"becky","article":"dress"},"channel":"Covert","confidence":0.9,
               "evidenceSpan":"drew it away"}
            ]}
            """;
        var completion = new ScriptedCompletionClient(facts, ProseClaimConfirmed);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));
        var request = Request(covertPrivateText: "She lifted the dress and drew it away.") with
        {
            FactTypes = [GarmentRemovedFactType()],
        };

        var result = await client.ExtractAsync(request);

        Assert.Equal(plannedCheckId, Assert.Single(result.Facts).PlannedCheckId);
        Assert.Empty(result.Discarded);
        Assert.Equal(plannedCheckId is null ? 2 : 1, completion.Calls);
    }

    [Fact]
    public async Task Extract_PlannedGarmentClaim_StillRequiresGarmentGrounding()
    {
        const string facts = """
            {"facts":[
              {"agentId":"becky","factTypeId":"garment-removed","plannedCheckId":"kiss",
               "args":{"agent":"becky","article":"dress"},"channel":"Covert","confidence":0.9,
               "evidenceSpan":"she removed her earrings"}
            ]}
            """;
        var completion = new ScriptedCompletionClient(facts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));
        var request = Request(covertPrivateText: "she removed her earrings") with
        {
            FactTypes = [GarmentRemovedFactType()],
        };

        var result = await client.ExtractAsync(request);

        Assert.Empty(result.Facts);
        Assert.Contains("garment-slot grounding", Assert.Single(result.Discarded).Reason, StringComparison.Ordinal);
        Assert.Equal(1, completion.Calls);
    }

    /// <summary>
    /// An infrastructure fault from the completion client is not an unreadable answer: it must propagate so the step
    /// fails loudly, instead of being swallowed as extraction silence.
    /// </summary>
    /// <summary>
    /// D-135 section 3.3 (session 31de2d03 step 1): the extractor claimed
    /// <c>garment-removed {article: dress}</c> from "she began to take off her earrings". The quote exists, so the old
    /// grounding gate passed it, and the adjudicator did not see the article. The slot gate must reject it before the
    /// model call; a dress actually removed stays valid.
    /// </summary>
    [Fact]
    public async Task Extract_GarmentRemovalClaim_MustNameTheRemovedArticle()
    {
        const string EarringRemovalAsDress = """
            {"facts":[
              {"agentId":"becky","factTypeId":"garment-removed","plannedCheckId":null,
               "args":{"agent":"becky","article":"dress"},"channel":"Public","confidence":0.6,
               "evidenceSpan":"she began to take off her earrings"}
            ]}
            """;
        const string ActualDressRemoval = """
            {"facts":[
              {"agentId":"becky","factTypeId":"garment-removed","plannedCheckId":null,
               "args":{"agent":"becky","article":"dress"},"channel":"Public","confidence":0.9,
               "evidenceSpan":"she drew the dress over her head and let it fall"}
            ]}
            """;
        var garment = new FactTypeEntry(
            "garment-removed",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Wardrobe,
                [
                    new FactArg("agent", FactArgType.Agent, true),
                    new FactArg("article", FactArgType.Tag, true),
                    new FactArg("garment", FactArgType.Text, false),
                ],
                [],
                [],
                MilestoneCandidate: false,
                ExtractionHint: "A character takes off an article of clothing; the prose shows it coming off the body."));
        var completion = new ScriptedCompletionClient(EarringRemovalAsDress);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));
        var request = Request(scene: "she began to take off her earrings") with
        {
            FactTypes = [garment],
        };

        var result = await client.ExtractAsync(request);

        Assert.Empty(result.Facts);
        var discard = Assert.Single(result.Discarded);
        Assert.Equal("garment-removed", discard.FactTypeId);
        Assert.Contains("garment-slot grounding", discard.Reason, StringComparison.Ordinal);
        Assert.Equal(1, completion.Calls);

        var real = new DramaExtractionClient(
            new ScriptedCompletionClient(ActualDressRemoval, ProseClaimConfirmed),
            new FixedModelResolver(AppFunction.DramaExtraction));
        var kept = await real.ExtractAsync(request with
        {
            SceneText = "she drew the dress over her head and let it fall",
        });

        var fact = Assert.Single(kept.Facts);
        Assert.Equal("dress", fact.Args["article"]);
    }

    private static FactTypeEntry GarmentWornFactType()
        => new(
            "garment-worn",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Wardrobe,
                [
                    new FactArg("agent", FactArgType.Agent, true),
                    new FactArg("article", FactArgType.Tag, true),
                    new FactArg("garment", FactArgType.Text, true),
                    new FactArg("assetId", FactArgType.Text, false),
                    new FactArg("detail", FactArgType.Text, false),
                ],
                [],
                [],
                MilestoneCandidate: false,
                ExtractionHint: "A character puts on or is shown wearing an article of clothing, with the dressing shown on the page."));

    /// <summary>
    /// D-135 follow-up (session 2355abfb steps 11-12): the dress removal is quoted with a pronoun ("stepped out of the
    /// last of it and let it fall"), but the same reader paragraph names the black dress. The pronoun-only span is
    /// grounded by the paragraph, so the removal is not dropped and the following beat's wardrobe can carry it.
    /// </summary>
    [Fact]
    public async Task Extract_PronounGarmentRemoval_IsGroundedByTheSceneParagraph()
    {
        const string PronounDressRemoval = """
            {"facts":[
              {"agentId":"becky","factTypeId":"garment-removed","plannedCheckId":null,
               "args":{"agent":"becky","article":"dress"},"channel":"Public","confidence":0.9,
               "evidenceSpan":"she stepped out of the last of it and let it fall to the boards"}
            ]}
            """;
        const string Scene =
            "She gathered the black dress in both hands and drew it up her thighs, over her hips, and she stepped "
            + "out of the last of it and let it fall to the boards, and the red lace of the bra and the red lace of "
            + "the panties were all that was left on her.";
        var client = new DramaExtractionClient(
            new ScriptedCompletionClient(PronounDressRemoval, ProseClaimConfirmed),
            new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(scene: Scene) with
        {
            FactTypes = [GarmentRemovedFactType()],
        });

        var fact = Assert.Single(result.Facts);
        Assert.Equal("garment-removed", fact.FactTypeId);
        Assert.Equal("dress", fact.Args["article"]);
    }

    /// <summary>
    /// The underwear removal is quoted with a pronoun ("drew them down and off"), the article is the recorded slot
    /// ("underwear") and the prose's word is "panties" (the descriptive garment). The paragraph names the panties, so
    /// the removal grounds and commits; the following beat sees the underwear removed, not still adjusted.
    /// </summary>
    [Fact]
    public async Task Extract_DescriptiveGarmentNameRemoval_IsGroundedByTheSceneParagraph()
    {
        const string PronounUnderwearRemoval = """
            {"facts":[
              {"agentId":"becky","factTypeId":"garment-removed","plannedCheckId":null,
               "args":{"agent":"becky","article":"underwear","garment":"panties"},"channel":"Public","confidence":0.9,
               "evidenceSpan":"She hooked her thumbs in the waistband and drew them down her thighs and off, one leg and then the other, and dropped them on the boards beside the dress."}
            ]}
            """;
        const string Scene =
            "Dean sat. Her red lace panties were the only thing between her and the open cloth. She hooked her "
            + "thumbs in the waistband and drew them down her thighs and off, one leg and then the other, and dropped "
            + "them on the boards beside the dress. The bra she left on.";
        var client = new DramaExtractionClient(
            new ScriptedCompletionClient(PronounUnderwearRemoval, ProseClaimConfirmed),
            new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(scene: Scene) with
        {
            FactTypes = [GarmentRemovedFactType()],
        });

        Assert.True(
            result.Facts.Count == 1,
            string.Join("\n", result.Discarded.Select(discard => $"{discard.FactTypeId}: {discard.Reason}")));
        var fact = result.Facts[0];
        Assert.Equal("underwear", fact.Args["article"]);
        Assert.Equal("panties", fact.Args["garment"]);
    }

    private static FactTypeEntry GarmentRemovedFactType()
        => new(
            "garment-removed",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Wardrobe,
                [
                    new FactArg("agent", FactArgType.Agent, true),
                    new FactArg("article", FactArgType.Tag, true),
                    new FactArg("garment", FactArgType.Text, false),
                ],
                [],
                [],
                MilestoneCandidate: false,
                ExtractionHint: "A character takes off an article of clothing; the prose shows it coming off the body."));

    [Fact]
    public async Task Extract_InfrastructureFault_Propagates()
    {
        var client = new DramaExtractionClient(
            new FaultingCompletionClient(new IOException("the provider connection was reset")),
            new FixedModelResolver(AppFunction.DramaExtraction));

        var ex = await Assert.ThrowsAsync<IOException>(() => client.ExtractAsync(Request()));

        Assert.Contains("connection was reset", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Extract_TextureFactTypeInRequest_ThrowsDramaCfg002()
    {
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => client.ExtractAsync(Request(textureFactType: true)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    [Fact]
    public async Task Extract_MissingModelRow_ThrowsDramaCfg003WithoutCallingTheModel()
    {
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(
            completion,
            new FixedModelResolver(AppFunction.DramaExtraction, throwMissingRow: true));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.ExtractAsync(Request()));

        Assert.Equal("DRAMA-CFG-003", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    /// <summary>
    /// The observation guard (2026-11-20), end to end through the real client: the extraction reports a <c>noticed</c>
    /// fact whose evidence is the invented injury from session <c>4c4cf8b1</c> ("the red scrape … a dark bloom of
    /// bruise"). The claim is discarded before the adjudicator, no model call is spent, and the reason names the new
    /// physical condition. Incidental description stays prose; it does not become state.
    /// </summary>
    [Fact]
    public async Task Extract_NoticeGroundedOnlyInAnInventedInjury_IsDiscarded()
    {
        const string InjuryFacts = """
            {"facts":[
              {"agentId":"becky","factTypeId":"noticed","plannedCheckId":null,
               "args":{"a":"becky","b":"dean"},"channel":"Public","confidence":0.8,
               "evidenceSpan":"the red scrape across his knuckles and a dark bloom of bruise"}
            ]}
            """;
        var noticed = DramaVerifyFixtures.FactType("noticed", OutcomeClass.Perception);
        var completion = new ScriptedCompletionClient(InjuryFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));
        var request = Request() with
        {
            FactTypes = [noticed],
            SceneText = "the red scrape across his knuckles and a dark bloom of bruise",
        };

        var result = await client.ExtractAsync(request);

        Assert.Empty(result.Facts);
        var discard = Assert.Single(result.Discarded);
        Assert.Equal("noticed", discard.FactTypeId);
        Assert.Contains("new physical condition", discard.Reason, StringComparison.Ordinal);
        Assert.True(
            discard.Reason.Contains("scrape", StringComparison.Ordinal)
                || discard.Reason.Contains("bruise", StringComparison.Ordinal),
            discard.Reason);
        // The guard is deterministic and runs before the adjudicator: one extraction call, no verdict call.
        Assert.Equal(1, completion.Calls);
        Assert.Single(result.Calls);
    }

    private static ExtractionRequest Request(
        bool operatorControl = false,
        bool textureFactType = false,
        string? extraFactTypeId = null,
        string? renderText = null,
        string? scene = null,
        string? publicText = null,
        string? covertPrivateText = null)
    {
        var crossing = DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing);
        var perception = DramaVerifyFixtures.FactType("fact.perception", OutcomeClass.Perception);
        var texture = DramaVerifyFixtures.FactType("fact.texture", null, FactCategory.Texture);

        var factTypes = new List<FactTypeEntry> { crossing, perception };
        if (extraFactTypeId is not null)
        {
            factTypes.Add(DramaVerifyFixtures.FactType(extraFactTypeId, OutcomeClass.Perception));
        }
        if (textureFactType)
        {
            factTypes.Add(texture);
        }

        var control = operatorControl ? AgentControl.Operator : AgentControl.Engine;

        renderText ??= "Her private thought, not the scene.";
        scene ??= "She leans in. Nobody notices her hand resting on the green felt.";

        return new ExtractionRequest(
            "session-1",
            "step-1",
            1,
            300,
            [
                new ExtractionPosition(
                    "becky",
                    "Becky",
                    control,
                    renderText,
                    publicText ?? string.Empty,
                    covertPrivateText ?? "Her private thought, not the scene."),
            ],
            [DramaVerifyFixtures.Check()],
            factTypes,
            Aspects: null,
            SceneText: scene,
            Locations: DramaFixtures.Locations());
    }

    private static IReadOnlyList<LocationDefinition> Locations() => DramaFixtures.Locations();

    /// <summary>
    /// A prose-originated claim is an accusation, not an observation. When the verdict refuses it the fact is dropped,
    /// so a misreading no longer fails a step - and the refusal is journaled, so the operator can see it happened.
    /// </summary>
    [Fact]
    public async Task Extract_MisreadProseClaim_IsDiscardedWhenTheVerdictRefusesIt()
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts, ProseClaimRefuted);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        Assert.Empty(result.Facts);
        Assert.Contains(result.Calls, call => call.Purpose == "extraction-adjudication");
        var discard = Assert.Single(result.Discarded);
        Assert.Equal("fact.perception", discard.FactTypeId);
        Assert.Contains("adjudicator refused", discard.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    /// S1-2: the scene is the reader's public prose and the extraction request must carry it. A planned outcome the scene
    /// delivered cannot be confirmed from the positions' interiority alone.
    /// </summary>
    [Fact]
    public async Task Extract_RequestCarriesTheSharedScene()
    {
        const string scene = "The wick drowns in its own wax. His arm brushes hers and she lets her hand rest there.";
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        await client.ExtractAsync(Request(scene: scene));

        var request = Assert.Single(completion.Requests);
        Assert.Contains(scene, request.User, StringComparison.Ordinal);
        Assert.Contains("\"scene\"", request.User, StringComparison.Ordinal);
    }

    /// <summary>
    /// S1-2: an engine position's raw <c>&lt;public&gt;</c> is discarded at commit. A claim that quotes it quotes prose
    /// the reader never saw, so public grounding is against the shared scene, never the position's own public segment.
    /// </summary>
    [Fact]
    public async Task Extract_PublicClaimQuotingDiscardedPositionPublic_IsDiscarded()
    {
        const string discarded = "Ken follows her out, the fresh match flame shrinking behind them.";
        const string scene = "The two of them went out onto the landing and down toward the noise.";
        const string claim = """
            {"facts":[
              {"agentId":"becky","factTypeId":"fact.perception","plannedCheckId":null,
               "args":{"a":"becky","b":"dean"},"channel":"Public","confidence":0.6,
               "evidenceSpan":"Ken follows her out, the fresh match flame shrinking behind them."}
            ]}
            """;
        var completion = new ScriptedCompletionClient(claim);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        // The discarded sentence is still in the raw render text the old client grounded against. It must not count.
        var result = await client.ExtractAsync(Request(
            scene: scene,
            renderText: "<public>" + discarded + "</public>",
            publicText: string.Empty,
            covertPrivateText: "Her private thought."));

        Assert.Empty(result.Facts);
        Assert.DoesNotContain(result.Calls, call => call.Purpose == "extraction-adjudication");
        var discard = Assert.Single(result.Discarded);
        Assert.Contains("reader-visible Public text", discard.Reason, StringComparison.Ordinal);
        Assert.Contains("discarded <public>", discard.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    /// A claim whose quoted evidence is not in the scene is about text that is not there. It dies on the deterministic
    /// gate, before spending a verdict call.
    /// </summary>
    [Fact]
    public async Task Extract_UngroundedProseClaim_IsDiscardedWithoutAVerdictCall()
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(scene: "She leans in."));

        Assert.Empty(result.Facts);
        Assert.DoesNotContain(result.Calls, call => call.Purpose == "extraction-adjudication");
        var discard = Assert.Single(result.Discarded);
        Assert.Equal("fact.perception", discard.FactTypeId);
        Assert.Contains("does not appear in the reader-visible", discard.Reason, StringComparison.Ordinal);
    }
}
