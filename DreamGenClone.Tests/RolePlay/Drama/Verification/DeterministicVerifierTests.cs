using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// T-S2-37: table-style coverage of the deterministic verifier — one test per violation class, plus the passing render
/// and the operator-position rules (ARCHITECTURE-V2 section 13).
/// </summary>
public sealed class DeterministicVerifierTests
{
    private const string Step11WatcherCovert =
        "The leaves thin for a moment and I get her face again, tipped up and turned to him, and her hand comes up to her cheek — slow, unhurried, the way she does everything when she's decided on it — and it goes to her mouth and stays there, and I watch her lips close on her fingers and work, and then her tongue goes across her upper lip, and she sits up against the stone. I hear the little sounds of it, wet and small, carried thin across the fountain, and under them his breathing, still heavy, slowing. Then the wisteria sways back and I lose her mouth; I have the shine of her jaw in the light and the shape of her hand falling to her lap, and the two of them quiet on the bench, and I cannot see whether she is smiling or whether her eyes are wet. Her voice comes across the water, low, and I catch the shape of it but not the words — something easy, something said to him alone. The gravel is still under my shoe. I don't shift my weight. My breath is held so still it hurts in my chest, and the fountain takes everything else.";

    private const string ValidRender =
        "<public>She leans in and holds his gaze across the table while the game goes on around them and nobody "
        + "notices her hand resting on the green felt.</public>\n"
        + "<covert id=\"touch\">her fingertips find his knee beneath the table</covert>\n"
        + "<private>her pulse is loud in her ears</private>";

    [Fact]
    public void ValidRender_HasNoViolations()
    {
        var violations = Verify(Contract(covertActionIds: ["touch"]), ValidRender);

        Assert.Empty(violations);
    }

    [Fact]
    public void UnparseableRender_IsFormatViolation()
    {
        var violations = Verify(Contract(), "no channel tags at all");

        Assert.NotEmpty(violations);
        Assert.All(violations, violation => Assert.Equal(VerificationClass.Format, violation.Class));
        Assert.Contains(violations, violation => violation.Evidence.Contains("CH-001", StringComparison.Ordinal));
        Assert.Single(violations, violation => violation.Evidence.Contains("CH-004", StringComparison.Ordinal));
        Assert.All(violations, violation =>
            Assert.StartsWith("format: ", violation.Evidence, StringComparison.Ordinal));
    }

    [Fact]
    public void ShortRender_IsStyleViolation()
    {
        var violations = Verify(Contract(), "<public>Too short.</public>");

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Style, violation.Class);
        Assert.StartsWith("wordBandMissed: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Equal("becky", violation.AgentId);
    }

    [Fact]
    public void LongRender_IsStopOverrunTempoViolation()
    {
        var violations = Verify(Contract(), "<public>" + DramaVerifyFixtures.Words(200) + "</public>");

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Tempo, violation.Class);
        Assert.StartsWith("stopOverrun: ", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void WordBandTolerance_WidensTheBand()
    {
        const string sixWords = "<public>One two three four five six.</public>";

        Assert.Equal(VerificationClass.Style, Assert.Single(Verify(Contract(), sixWords)).Class);

        var tolerated = Verify(
            Contract(),
            sixWords,
            policy: DramaVerifyFixtures.Policy(wordBandTolerancePercent: 50));

        Assert.Empty(tolerated);
    }

    [Fact]
    public void CovertTextInPublicChannel_IsLeakViolation()
    {
        const string leaked =
            "<public>She leans in and her fingertips find his knee beneath the table while the game goes on.</public>\n"
            + "<covert id=\"touch\">her fingertips find his knee beneath the table</covert>";

        var violations = Verify(Contract(covertActionIds: ["touch"]), leaked);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Leak, violation.Class);
        Assert.StartsWith("covertInPublic: ", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void PrivateTextInPublicChannel_IsLeakViolation()
    {
        const string leaked =
            "<public>She leans in, her pulse is loud in her ears, and nobody notices her hand.</public>\n"
            + "<private>her pulse is loud in her ears</private>";

        var violations = Verify(Contract(), leaked);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Leak, violation.Class);
        Assert.StartsWith("privateInPublic: ", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void PlannedCovertActionWithoutCovertSegment_IsLeakViolation()
    {
        const string publicOnly =
            "<public>She leans in and holds his gaze across the table while the game goes on around them.</public>";

        var violations = Verify(Contract(covertActionIds: ["touch"]), publicOnly);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Leak, violation.Class);
        Assert.StartsWith("covertActionMissing: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("touch", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void CovertActionOutsideTheContract_IsLeakViolation()
    {
        const string unplanned =
            "<public>She leans in and holds his gaze across the table while the game goes on around them.</public>\n"
            + "<covert id=\"kiss\">his mouth finds hers</covert>";

        var violations = Verify(Contract(), unplanned);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Leak, violation.Class);
        Assert.StartsWith("unknownCovertAction: ", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void AnotherPositionsCovertTextInPublic_IsLeakViolation()
    {
        var becky = new PositionRender(
            "becky",
            "<public>She leans in and her fingertips find his knee beneath the table while the game goes on.</public>");
        var dean = new PositionRender(
            "dean",
            "<public>He watches the cards.</public>\n"
            + "<covert id=\"touch\">her fingertips find his knee beneath the table</covert>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [
                DramaVerifyFixtures.Position("becky", Contract("becky")),
                DramaVerifyFixtures.Position("dean", Contract("dean", covertActionIds: ["touch"])),
            ],
            [becky, dean],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format));

        Assert.Contains(
            violations,
            violation => violation.AgentId == "becky"
                && violation.Class == VerificationClass.Leak
                && violation.Evidence.StartsWith("covertInPublic: ", StringComparison.Ordinal));
        Assert.DoesNotContain(violations, violation => violation.AgentId == "dean");
    }

    [Fact]
    public void AbsentAgentNamedInPublic_IsPerceptionViolation()
    {
        const string namesKen =
            "<public>She leans in, Ken is across the room, and nobody notices her hand on the green felt.</public>";

        var violations = Verify(Contract(), namesKen);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Perception, violation.Class);
        Assert.StartsWith("absentAgentNamed: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("Ken", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void BoundaryLexiconTerm_IsBoundaryViolation()
    {
        const string violationText =
            "<public>She leans in with a cuckold's smile and nobody notices her hand on the green felt.</public>";

        var violations = Verify(
            Contract(),
            violationText,
            boundaries: [DramaVerifyFixtures.LexiconBoundary("boundary.deal-breaker.x", "cuckold")]);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Boundary, violation.Class);
        Assert.StartsWith("boundaryHit: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("boundary.deal-breaker.x", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingMustIncludeClause_IsCommitmentViolation()
    {
        var contract = Contract(mustInclude: ["an open confrontation"], covertActionIds: ["touch"]);

        var violations = Verify(contract, ValidRender);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Commitment, violation.Class);
        Assert.StartsWith("mustIncludeMissing: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("confrontation", violation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// Live message defect: <c>mustIncludeMissing: Becky's eyes came up and met hisâ€¦</c> quoted the prose and named
    /// neither the clause that was missed nor what the prose did instead, so the operator could not tell what to fix.
    /// The message must state the missed clause, and say what the prose did instead.
    /// </summary>
    [Fact]
    public void MissingMustIncludeClause_NamesTheClauseAndWhatTheProseDidInstead()
    {
        const string clause = "a violet lantern hums above the doorway";
        var contract = Contract(mustInclude: [clause]);
        const string scene =
            "<public>She leans in and holds his gaze across the table while the game goes on around them and nobody "
            + "notices her hand resting on the green felt.</public>";

        var violations = Verify(contract, scene);

        var violation = Assert.Single(violations);
        Assert.StartsWith("mustIncludeMissing: ", violation.Evidence, StringComparison.Ordinal);

        // WHICH clause was missed, named in full.
        Assert.Contains($"the must-include clause '{clause}' was missed", violation.Evidence, StringComparison.Ordinal);

        // WHAT the prose did instead, as a short excerpt.
        Assert.Contains("The prose instead: \"She leans in and holds his gaze", violation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// Session ad34b608 step 11 (2026-12-08): the plan's place was the garden, the page opened "In the guest room at the
    /// top of the stairs", the state stayed in the garden, and the next page was back in the garden - a reader-visible
    /// jump. The page must stay in the beat's recorded place.
    /// </summary>
    [Fact]
    public void TheDenLowerFloor_DoesNotProbeTheCommonWordFloor_InTheLivingRoom()
    {
        // Session 24a5a4a7 step 6 (iteration 6): the real label is "The Den — Lower Floor". The bracket dash was
        // mojibake in ShortPlaceLabel, so the label was never shortened to "The Den"; "Floor" from the second segment
        // became a location probe and the ordinary "set on the floor beside her knee" was read as opening in the den.
        // The first sentence is correctly in the living room and never names the den.
        const string scene =
            "<public>The hand rested on the boards between them, and Becky's glass came down from her lips and was set "
            + "on the floor beside her knee, and still she did not put her hand in his.</public>";
        var contract = Contract(mustInclude: [], mustNot: []);
        var plan = DramaVerifyFixtures.Position("becky", contract);
        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["living-room"] = "Living and Dining Room",
            ["den"] = "The Den — Lower Floor",
        };

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("becky", scene)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan],
            SceneLocationId: "living-room",
            LocationLabels: labels));

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.StartsWith("locationDrift: ", StringComparison.Ordinal));
    }

    [Fact]
    public void ASceneOpenedInADifferentRoom_IsAContinuityViolation()
    {
        const string scene =
            "<public>In the guest room at the top of the stairs, with the door shut, she pulled him down onto the bed.</public>";
        var contract = Contract(mustInclude: ["she pulled him down onto the bed"]);
        var plan = DramaVerifyFixtures.Position("becky", contract);
        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["garden"] = "Secluded Garden — Hot Tub Overlook",
            ["guest-room"] = "Guest Room",
        };

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("becky", scene)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan],
            SceneLocationId: "garden",
            LocationLabels: labels));

        var drift = Assert.Single(violations, v => v.Evidence.StartsWith("locationDrift: ", StringComparison.Ordinal));
        // D-313: the drift is `Continuity` (RejectStep) so the rewind is repaired, not accepted with a deviation.
        Assert.Equal(VerificationClass.Continuity, drift.Class);
        Assert.Contains("guest room", drift.Evidence, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheBeatsOwnPlace_IsNotALocationDrift()
    {
        const string scene =
            "<public>In the walled garden under the wisteria, she pulled him down onto the bench and the party went on "
            + "behind the glass.</public>";
        var contract = Contract(mustInclude: ["she pulled him down onto the bench"]);
        var plan = DramaVerifyFixtures.Position("becky", contract);
        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["garden"] = "Secluded Garden — Hot Tub Overlook",
            ["guest-room"] = "Guest Room",
        };

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("becky", scene)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan],
            SceneLocationId: "garden",
            LocationLabels: labels));

        Assert.DoesNotContain(violations, v => v.Evidence.StartsWith("locationDrift: ", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-315 (2026-12-11, session 52b3225c step 17): a movement beat's page may open at the place the arriving agent came
    /// from. The follow's page opened in the den before the walk out to the garden; without the departure it is a
    /// location drift, with it the page is allowed to leave the den and arrive at the beat's place.
    /// </summary>
    [Fact]
    public void AMovementBeat_MayOpenAtItsDeparture_WithoutALocationDrift()
    {
        const string scene =
            "<public>The Den was quiet behind him as Ken came out through the garden door and stopped at the edge of "
            + "the lawn. The garden was dark beyond the pergola.</public>";
        var contract = Contract(mustInclude: [], mustNot: []);
        var plan = DramaVerifyFixtures.Position("becky", contract);
        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["garden"] = "Secluded Garden — Hot Tub Overlook",
            ["den"] = "The Den",
        };

        DeterministicVerifyRequest Request(IReadOnlyList<string>? departures) => new(
            [plan],
            [new PositionRender("becky", scene)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan],
            SceneLocationId: "garden",
            LocationLabels: labels,
            DepartureLocationIds: departures);

        var withDeparture = DeterministicVerifier.Verify(Request(["den"]));
        Assert.DoesNotContain(
            withDeparture,
            violation => violation.Evidence.StartsWith("locationDrift: ", StringComparison.Ordinal));

        var without = DeterministicVerifier.Verify(Request(null));
        Assert.Contains(
            without,
            violation => violation.Evidence.StartsWith("locationDrift: ", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-318 (2026-12-13, session 0b4c33f8 step 3): the page is in the plan's living/dining room and "Dean came back
    /// through from the kitchen doorway" is a background/approach mention; the 320-char window used to call the page's
    /// opening the kitchen. The opening place is the FIRST named place.
    /// </summary>
    [Fact]
    public void ABackgroundPlaceMentionedInTheOpening_IsNotALocationDrift()
    {
        const string scene =
            "<public>Ken and Becky stood at the end of the long dining table in the firelit living and dining room, Priya "
            + "on the far couch and Dana at the sideboard and Graham by the entry, when Dean came back through from the "
            + "kitchen doorway with his glass refilled and stopped a step short of them.</public>";

        var violations = VerifySceneAt("living-room", scene);

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.StartsWith("locationDrift: ", StringComparison.Ordinal));
    }

    [Fact]
    public void ASceneThatOpensInAnotherPlace_IsALocationDrift()
    {
        const string scene =
            "<public>The kitchen was bright and empty when he came in, the party going on through the wall.</public>";

        var violations = VerifySceneAt("living-room", scene);

        Assert.Contains(
            violations,
            violation => violation.Evidence.StartsWith("locationDrift: ", StringComparison.Ordinal));
    }

    /// <summary>
    /// The plan's label is "Living and Dining Room"; the writer naturally says "living room". The alias is the plan's
    /// place, so the later kitchen mention is background, not a drift.
    /// </summary>
    [Fact]
    public void TheLivingRoomAliasOfThePlan_IsThePlanPlace()
    {
        const string scene =
            "<public>Ken and Becky stood at the end of the long table in the firelit living room when Dean came back "
            + "through from the kitchen.</public>";

        var violations = VerifySceneAt("living-room", scene);

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.StartsWith("locationDrift: ", StringComparison.Ordinal));
    }

    [Fact]
    public void ADenPage_ThatMentionsThePartyInTheLivingRoom_HasNotDrifted()
    {
        // D-330 (2026-12-13, session 1af48d4a beat 8): the plan's label "The Den — Other Man's Overnight Room" produced no
        // probe that matched "the lamplit den" (the head noun is three letters and was dropped by the four-character
        // filter), so the party mentioned through the door ("the party out in the living room") read as the page's
        // opening place and the step failed locationDrift on three passes with the page correctly in the den.
        var violations = VerifySceneWithLabels(
            "den",
            "Becky stood backed against the low dresser in the lamplit den, Dean a step inside the door, and the party "
            + "out in the living room was only a muffled pulse through it.");

        Assert.DoesNotContain(violations, violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    [Fact]
    public void ATwoDoorsDownOpening_DoesNotDriftToABunkieTwoLabel()
    {
        // D-332 (2026-12-13, session 45e7a979 beat 7): the three-letter probe rule made "Two" (from "Bunkie Two") a probe,
        // so an ordinary "Two doors down the hall..." read as the opening place. Numerals and ordinals are not places.
        var violations = VerifySceneWithLabels(
            "den",
            "Two doors down the back hall Dean had her against the low dresser in the den and neither of them spoke.");

        Assert.DoesNotContain(violations, violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    [Fact]
    public void AMovementBeat_IsNotJudgedByItsOpeningPlace()
    {
        // D-346 (2026-12-13, session fd688454 step 10): the follow opened along the hall and named the hot tub in passing;
        // the beat is the walk, so the opening place is not evidence against it.
        var violations = VerifySceneWithLabels(
            "den",
            "He came back along the hall on the balls of his feet and settled in the alcove where the linen cupboard's shadow pooled.",
            departureLocationIds: ["hallway"]);

        Assert.DoesNotContain(violations, violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    [Fact]
    public void APlaceNamedOnlyInDialogue_IsNotADrift()
    {
        // D-345 (2026-12-13, session fd688454 step 6): the page said `"I'm going to find the game room"` inside a quote on
        // a den beat; the old 320-character scan read the quote as the opening place and killed the step three passes.
        var violations = VerifySceneWithLabels(
            "den",
            "Becky said, \"I'm going to find the game room,\" and walked out. The game room was two doors down the back hall.");

        Assert.DoesNotContain(violations, violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    [Fact]
    public void APageWhoseFirstSentenceIsAnotherRoom_IsADrift()
    {
        var violations = VerifySceneWithLabels(
            "den",
            "The game room was dark and cool when she stepped into it and closed the door behind her.");

        Assert.Contains(violations, violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    [Fact]
    public void APageThatOpensInAnotherRoom_IsStillADrift()
    {
        var violations = VerifySceneWithLabels(
            "den",
            "Becky stood in the living room with her glass and would not look at the den door.");

        Assert.Contains(violations, violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    [Fact]
    public void AShortPlaceProbe_DoesNotMatchInsideALongerWord()
    {
        // "den" must not be found inside "garden": a plain-substring probe would make the plan's den match the garden
        // sentence and hide the real drift to the kitchen.
        var violations = VerifySceneWithLabels(
            "den",
            "She came in from the garden with the empty hose and set it down in the kitchen and looked at nothing.");

        Assert.Contains(violations, violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-380 (2026-12-14, session b1ed44a5 step 13): the plan's garden page opens "The wisteria ... under the vines
    /// where the deck light did not reach." The deck is the hot tub deck beyond the bamboo and only its LIGHT is named;
    /// the page is in the garden. A background/modifier place is not the opening place.
    /// </summary>
    [Fact]
    public void ADeckLightMentionedInTheGardenOpening_IsNotALocationDrift()
    {
        const string scene =
            "The wisteria swung against her shoulder and Becky turned, her back to the fountain, and put her hand flat "
            + "on his chest and pushed — not away, a step, the length of the bench, into the deeper dark under the vines "
            + "where the deck light did not reach. \"Here,\" Becky said, and her voice was low and steady, and the "
            + "party's hum came through the garden door without coming near them.";

        var violations = VerifySceneWithLabels("garden", scene);

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    [Fact]
    public void APageThatOpensOnTheDeck_IsStillALocationDrift()
    {
        var violations = VerifySceneWithLabels(
            "garden",
            "On the deck, the hot tub steamed under the bamboo and the party was a murmur behind the screen.");

        Assert.Contains(
            violations,
            violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    [Fact]
    public void ABackgroundPartysRoomMention_IsNotThePagesOpeningPlace()
    {
        // D-229's own example: the party in the living room heard from the garden. The party's room is the party's
        // place; the page is in the garden.
        var violations = VerifySceneWithLabels(
            "garden",
            "The party in the living room heard from the garden and the music was loud beyond the hedge.");

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-452 (2026-12-18, session c97dc0ac step 3): the living-room page opens with Priya "turned back toward the
    /// kitchen with her tray" — the kitchen is the direction one person is walking, not the page's place. The D-380
    /// background rule knew from/behind/across/through but not toward, so the kitchen probe beat the living room.
    /// </summary>
    [Fact]
    public void ATurnedBackTowardTheKitchen_IsNotThePagesOpeningPlace()
    {
        const string scene =
            "Priya's laugh was still hanging in the air when she gave Becky's hand a last squeeze and let it go, and "
            + "turned back toward the kitchen with her tray held high, calling something over her shoulder about drinks "
            + "that nobody could hear over the fire. Dana lifted her glass again from the second couch.";

        var violations = VerifySceneWithLabels("living-room", scene);

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-595 (2026-12-28, session 3378374a step 15): the living-room page opens on the previous page's closing sentence,
    /// which carries "another remark about the garden". The garden is the CONTENT of Graham's remark, not the page's
    /// setting, so the deterministic place probe must not read it as the opening place.
    /// </summary>
    [Fact]
    public void ARemarkAboutTheGarden_IsNotThePagesOpeningPlace()
    {
        const string scene =
            "They remained there together, careful and quiet, the alcove's stone cool against her shoulder while the "
            + "party's flow carried on unaware beyond the barrier, Graham's attentive voice drifting clearly with another "
            + "remark about the garden as the fire popped once more and the amber evening light deepened through the "
            + "front window.";

        var violations = VerifySceneWithLabels("living-room", scene);

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-595 guard: the content-of-speech rule must not excuse a page that genuinely opens in the other place.
    /// </summary>
    [Fact]
    public void AGardenOpening_WithNoRemark_IsStillADrift()
    {
        var violations = VerifySceneWithLabels(
            "living-room",
            "The garden was cold and dark and the hedge threw long shadows across the wet grass.");

        Assert.Contains(
            violations,
            violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-595 guard: a bare "about" is not enough; "walked about the garden" is still a page in the garden.
    /// </summary>
    [Fact]
    public void AWalkAboutTheGarden_IsStillADrift()
    {
        var violations = VerifySceneWithLabels(
            "living-room",
            "She walked about the garden in the dark, the hedge a wall of black at her shoulder.");

        Assert.Contains(
            violations,
            violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-381 (2026-12-15, session 3ff90c7b step 8): "Becky and Dean sat across from each other in the steaming water of
    /// the hot tub on the cedar deck" is the ordinary preposition "across", not the other location's "Across the Hall".
    /// A direction word in a multiword label must not be a probe.
    /// </summary>
    [Fact]
    public void ADirectionWordInALocationLabel_IsNotAProbe()
    {
        const string scene =
            "Becky and Dean sat across from each other in the steaming water of the hot tub on the cedar deck, the "
            + "bamboo wall a solid green dark behind them and the party a muffled brightness beyond it.";

        var violations = VerifySceneWithLabels("hot-tub", scene);

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    [Fact]
    public void APageThatOpensAcrossTheHall_IsStillADrift()
    {
        var violations = VerifySceneWithLabels(
            "hot-tub",
            "Across the hall, the guest room was dark and the party's noise came up the stairs.");

        Assert.Contains(
            violations,
            violation => violation.Evidence.Contains("locationDrift", StringComparison.Ordinal));
    }

    private static IReadOnlyList<VerificationViolation> VerifySceneWithLabels(
        string sceneLocationId,
        string scene,
        IReadOnlyList<string>? departureLocationIds = null)
    {
        var plan = DramaVerifyFixtures.Position("becky", Contract(mustInclude: [], mustNot: []));
        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["den"] = "The Den — Other Man's Overnight Room",
            ["living-room"] = "Living and Dining Room",
            ["kitchen"] = "Kitchen",
            ["garden"] = "Secluded Garden",
            ["deck"] = "Deck",
            ["hot-tub"] = "Hot Tub Deck",
            ["across-hall"] = "Across the Hall",
            // The party's room graph includes the cabins ("Bunkie One/Two/Three"); the ordinal must not become a probe.
            ["bunkie-two"] = "Bunkie Two",
            ["game-room"] = "Game Room",
        };

        return DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("becky", "She holds her ground and says nothing at all while the room waits.")],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan],
            SceneLocationId: sceneLocationId,
            LocationLabels: labels,
            DepartureLocationIds: departureLocationIds));
    }

    private static IReadOnlyList<VerificationViolation> VerifySceneAt(
        string sceneLocationId,
        string scene,
        IReadOnlyList<string>? departureLocationIds = null)
    {
        var plan = DramaVerifyFixtures.Position("becky", Contract(mustInclude: [], mustNot: []));
        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["living-room"] = "Living and Dining Room",
            ["kitchen"] = "Kitchen",
            ["garden"] = "Secluded Garden — Hot Tub Overlook",
        };

        return DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("becky", scene)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan],
            SceneLocationId: sceneLocationId,
            LocationLabels: labels,
            DepartureLocationIds: departureLocationIds));
    }

    [Fact]
    public void PresentMustNotClause_IsCommitmentViolation()
    {
        var contract = Contract(mustNot: ["her hand"], covertActionIds: ["touch"]);

        var violations = Verify(contract, ValidRender);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Commitment, violation.Class);
        Assert.StartsWith("mustNotPresent: ", violation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-315 (2026-12-11, session 6b17084d step 14): the concealed watcher's scene said "stopped cold at the open side of
    /// the pergola" - a discovery the contract forbids, but neither "discovery" nor "affair" was in the prose, so the
    /// lexical rule missed it. The hidden-watch beats use their own sighting vocabulary; the unqualified discovery clause
    /// now fires on it.
    /// </summary>
    [Fact]
    public void AConcealedWatcherSceneThatStoppedColdAtTheSight_IsAMustNotDiscoveryViolation()
    {
        const string scene =
            "<public>Ken came down the flagstone path and stopped cold at the open side of the pergola. Becky was on "
            + "the stone bench with her shorts open, and Dean was tucking himself away.</public>";
        var contract = Contract(mustInclude: [], mustNot: ["a discovery of the affair"]);

        var violations = Verify(contract, scene);

        var violation = Assert.Single(
            violations,
            violation => violation.Evidence.StartsWith("mustNotPresent: ", StringComparison.Ordinal));
        Assert.Contains("a discovery of the affair", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("stopped cold", violation.Evidence, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The <c>watch.*</c> family carries the qualified clause ("a discovery of the affair the beat did not decide (the
    /// watch.confront beat's own discovery is the exception)"); <c>watch.confront</c> is the beat that decides it, so its
    /// own "the finish and the discovery are the same moment" is not a violation.
    /// </summary>
    [Fact]
    public void TheConfrontBeatsOwnDiscovery_DoesNotFireTheDeterministicDiscoveryFamily()
    {
        const string scene =
            "<public>The finish and the discovery are the same moment: she comes apart and he is there, out of the dark, "
            + "watching her finish.</public>";
        var contract = Contract(
            mustInclude: [],
            mustNot: ["a discovery of the affair the beat did not decide (the watch.confront beat's own discovery is the exception)"]);

        var violations = Verify(contract, scene);

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.StartsWith("mustNotPresent: ", StringComparison.Ordinal));
    }

    /// <summary>
    /// FIX 3, live DRAMA-EXT-001 (session <c>456bbd83</c>): the beat's must-not list is checked on the SHARED SCENE
    /// deterministically, with no model call. The ordinary storylets forbid "a kiss" and "sexual contact", and a clause is
    /// reported present only when EVERY content word of it appears - which is why the mirror check is safe to enable
    /// while the any-word must-include check stays off.
    /// </summary>
    [Fact]
    public void LiveMustNotClauses_KissAndSexualContact_AreCaughtOnTheSceneWithoutAModelCall()
    {
        const string scene =
            "<public>He crosses the room and there is a kiss, and then sexual contact, before she steps away.</public>";
        var contract = Contract(mustNot: ["a kiss", "sexual contact"]);
        var plan = DramaVerifyFixtures.Position("becky", contract);

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("becky", scene)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan]));

        var mustNot = violations
            .Where(violation => violation.AgentId == DeterministicVerifier.SceneAgentId
                && violation.Evidence.StartsWith(VerificationKinds.MustNotPresent + ": ", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(2, mustNot.Count);
        Assert.All(mustNot, violation => Assert.Equal(VerificationClass.Commitment, violation.Class));
        Assert.Contains(mustNot, violation => violation.Evidence.Contains("'a kiss'", StringComparison.Ordinal));
        Assert.Contains(mustNot, violation => violation.Evidence.Contains("'sexual contact'", StringComparison.Ordinal));
    }

    [Fact]
    public void MustIncludeClauseWithOnlyFunctionWords_IsLeftToTheModel()
    {
        var contract = Contract(mustInclude: ["and the of"], covertActionIds: ["touch"]);

        var violations = Verify(contract, ValidRender);

        Assert.Empty(violations);
    }

    [Fact]
    public void OperatorPositionText_IsPublicAndSkipsChannelChecks()
    {
        const string operatorText = "She sits still and lets the game move around her, saying nothing at all.";

        var violations = Verify(Contract("becky"), operatorText, control: AgentControl.Operator);

        Assert.Empty(violations);
    }

    [Fact]
    public void OperatorPositionText_StillFailsTheBoundaryCheck()
    {
        const string operatorText = "She smiles a cuckold's smile and lets the game move around her.";

        var violations = Verify(
            Contract("becky"),
            operatorText,
            control: AgentControl.Operator,
            boundaries: [DramaVerifyFixtures.LexiconBoundary("boundary.deal-breaker.x", "cuckold")]);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Boundary, violation.Class);
    }

    [Fact]
    public void RenderWithoutAPlan_ThrowsDramaCfg002()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => DeterministicVerifier.Verify(
            new DeterministicVerifyRequest(
                [DramaVerifyFixtures.Position("becky", Contract("becky"))],
                [new PositionRender("dean", ValidRender)],
                DramaVerifyFixtures.Presence(),
                [],
                DramaVerifyFixtures.Policy(),
                DramaVerifyFixtures.Format)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    /// <summary>
    /// D-506 (operator, 2026-12-20, session cfaf5d9f step 10): the hand finish is the handjob's release, not a landing
    /// to ask for. "Where do you want it? / In my hand." is a mustNotPresent violation even though the lexical
    /// must-not matcher cannot corroborate an ask; the cum on her hand as a consequence is not the same thing.
    /// </summary>
    [Fact]
    public void AHandFinish_AskingForItInHerHand_IsAMustNotViolation()
    {
        var contract = Contract(
            mustInclude: [ContractBuilder.HandFinishClauseLead],
            mustNot: [ContractBuilder.HandFinishTargetMustNot]);
        var render = "<public>She keeps her hand moving on him. \"Where do you want it?\" he asks. \"In my hand,\" she "
            + "says, and she gives it to him.</public>";

        var violations = Verify(contract, render);

        var violation = Assert.Single(
            violations,
            v => v.Evidence.StartsWith("mustNotPresent: ", StringComparison.Ordinal));
        Assert.Equal(VerificationClass.Commitment, violation.Class);
        Assert.Contains("forbidden clause '", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("Where do you want it", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void AHandFinishWithoutItsRequiredMustNot_FailsWithNamedConfigurationError()
    {
        var contract = Contract(
            mustInclude: [ContractBuilder.HandFinishClauseLead],
            mustNot: []);
        var render = "<public>She keeps her hand moving on him. \"Where do you want it?\" he asks.</public>";

        var exception = Assert.Throws<DramaConfigurationException>(() => Verify(contract, render));

        Assert.Equal("DRAMA-CFG-003", exception.Code);
        Assert.Contains(ContractBuilder.HandFinishTargetMustNot, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AHandFinishWithoutItsRequiredMustNot_FailsForSceneVerification()
    {
        var contract = Contract(
            mustInclude: [ContractBuilder.HandFinishClauseLead],
            mustNot: []);
        var plan = DramaVerifyFixtures.Position(contract.AgentId, contract);
        const string sceneText = "<public>She keeps using her hand and brings him off. \"Where do you want it?\" "
            + "he asks.</public>";

        var exception = Assert.Throws<DramaConfigurationException>(() => DeterministicVerifier.Verify(
            new DeterministicVerifyRequest(
                [plan],
                [new PositionRender(contract.AgentId, sceneText)],
                DramaVerifyFixtures.Presence(),
                [],
                DramaVerifyFixtures.Policy(),
                DramaVerifyFixtures.Format,
                Scene: new PositionRender(DeterministicVerifier.SceneAgentId, sceneText),
                ScenePositions: [plan])));

        Assert.Equal("DRAMA-CFG-003", exception.Code);
        Assert.Contains(ContractBuilder.HandFinishTargetMustNot, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AHandFinishWithoutItsRequiredMustNot_FailsWhenPositionTextIsEmpty()
    {
        var contract = Contract(
            mustInclude: [ContractBuilder.HandFinishClauseLead],
            mustNot: []);

        var exception = Assert.Throws<DramaConfigurationException>(() => Verify(contract, "<public></public>"));

        Assert.Equal("DRAMA-CFG-003", exception.Code);
        Assert.Contains(ContractBuilder.HandFinishTargetMustNot, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AHandFinish_CumOnHerHandAsAConsequence_IsAllowed()
    {
        var contract = Contract(
            mustInclude: [ContractBuilder.HandFinishClauseLead],
            mustNot: [ContractBuilder.HandFinishTargetMustNot]);
        var render = "<public>She keeps her hand moving on him and he lets go in her grip. \"I'm going to sit here "
            + "with your cum on my hand,\" she says.</public>";

        var violations = Verify(contract, render);

        Assert.DoesNotContain(
            violations,
            v => v.Evidence.StartsWith("mustNotPresent: ", StringComparison.Ordinal));
    }

    private static BeatContract Contract(
        string agentId = "becky",
        IReadOnlyList<string>? mustInclude = null,
        IReadOnlyList<string>? mustNot = null,
        IReadOnlyList<string>? covertActionIds = null)
        => DramaVerifyFixtures.Contract(
            agentId,
            mustInclude: mustInclude,
            mustNot: mustNot,
            covertActionIds: covertActionIds);

    /// <summary>
    /// D-319 (2026-12-13, operator: "the watcher prose needs to be longer, more explicit, have much more details on what he
    /// is seeing and hearing"). Session 0b4c33f8's covers came back at 20-90 words. A position whose covert is the
    /// reader's material carries its own target; a short cover is a journaled Style deviation, never a step failure.
    /// </summary>
    [Fact]
    public void AWatcherCovert_UnderItsFloor_IsAStyleDeviation()
    {
        var violations = Verify(WatcherContract(), "<public>the garden</public>\n<covert id=\"watch\">He watched.</covert>\n<private>He could not look away.</private>");

        Assert.Contains(
            violations,
            violation => violation.Class == VerificationClass.Style
                && violation.Evidence.Contains("under its 180-340 target", StringComparison.Ordinal)
                && violation.Evidence.Contains("within his own vantage only", StringComparison.Ordinal)
                && violation.Evidence.Contains("never with close-up detail from the shared scene", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-464 (2026-12-18, session 707bef99 step 11): the step-11 watcher covert names her hand at her cheek, her lips on
    /// her fingers and her tongue on her lip — but never names his cum or the swallow. The selected residue is the
    /// facial eat; the watcher's cover is checked against the residue contract, not just the generic one-word must-include
    /// pass. This is the exact committed step-11 covert.
    /// </summary>
    [Fact]
    public void AFinishResidueWatcher_WhoTalksAroundTheCum_IsAMustIncludeViolation()
    {
        var eat = LoadStorylet("finishresolve.facial.eat");
        var clause = ContractBuilder.WatcherResidueCoverClauseFor(eat);
        var contract = WatcherContract(mustInclude: [clause]);
        var plan = new PositionPlan("ken", AgentControl.Engine, contract, PositionKind.WatcherPov);
        var raw = "<public>the garden</public>\n<covert id=\"watch\">" + Step11WatcherCovert
            + "</covert>\n<private>He could not look away.</private>";

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("ken", raw)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format));

        var violation = Assert.Single(
            violations,
            candidate => candidate.Evidence.StartsWith(
                "mustIncludeMissing: the watcher's finish-residue covert",
                StringComparison.Ordinal));
        Assert.Equal(VerificationClass.Commitment, violation.Class);
        Assert.Contains("does not name the cum", violation.Evidence, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFinishResidueWatcher_WithoutAnAuthoredAction_FailsByStoryletAndField(bool blankEntries)
    {
        var entry = LoadStorylet("finishresolve.facial.eat");
        var storylet = entry with
        {
            Payload = entry.Payload with
            {
                Contract = entry.Payload.Contract with
                {
                    MustInclude = blankEntries ? ["", " \t "] : [],
                },
            },
        };
        var request = new ContractRequest(
            storylet, new Dictionary<string, string>(), [], [], DramaFixtures.Tempo(),
            "tempo.steady", 2, [], new Dictionary<string, AgentControl>(),
            WatcherPovControl: AgentControl.Engine,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy());

        var direct = Assert.Throws<DramaConfigurationException>(
            () => ContractBuilder.WatcherResidueCoverClauseFor(storylet));
        var consumer = Assert.Throws<DramaConfigurationException>(
            () => ContractBuilder.WatcherPovPosition(request, "ken"));

        foreach (var exception in new[] { direct, consumer })
        {
            Assert.Equal("DRAMA-CFG-002", exception.Code);
            Assert.Contains(storylet.Id, exception.Message, StringComparison.Ordinal);
            Assert.Contains("contract.mustInclude", exception.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AFinishResidueWatcher_UsesTheFirstNonblankAction_AndKeepsFacialFeedSeparate()
    {
        var entry = LoadStorylet("finishresolve.facial.eat");
        const string action = "The selected authored action.";
        var storylet = entry with
        {
            Payload = entry.Payload with
            {
                Contract = entry.Payload.Contract with { MustInclude = [" ", action, "Another action."] },
            },
        };
        var clause = ContractBuilder.WatcherResidueCoverClauseFor(storylet);
        Assert.Contains(action, clause, StringComparison.Ordinal);
        Assert.DoesNotContain("Another action.", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("cum-wet cock", clause, StringComparison.Ordinal);

        var feed = storylet with
        {
            Id = "finishresolve.facial.feed",
            Payload = storylet.Payload with
            {
                Contract = storylet.Payload.Contract with { MustInclude = [] },
            },
        };
        Assert.Equal(ContractBuilder.WatcherResidueCoverClause, ContractBuilder.WatcherResidueCoverClauseFor(feed));
    }

    [Fact]
    public void AWatcherCovert_AtLength_Passes()
    {
        var covert = string.Join(' ', Enumerable.Repeat("detail", 200));
        var violations = Verify(
            WatcherContract(),
            "<public>the garden</public>\n<covert id=\"watch\">" + covert + "</covert>\n<private>He could not look away.</private>");

        Assert.DoesNotContain(violations, violation => violation.Class == VerificationClass.Style
            && violation.Evidence.Contains("covert", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-320 (2026-12-13, session 0b4c33f8 step 9): with a shared scene the position's public is the engine's structural
    /// line and is discarded, so it is not evidence for the knowledge check. The wife's public "the garden" met her
    /// private "Ken is somewhere in that house" and read as a placed sighting, failing three passes for text the reader
    /// never got.
    /// </summary>
    [Fact]
    public void ADiscardedPublicLine_IsNotEvidenceForKnowledgeOutsideView()
    {
        var render = "<public>The garden at night, the fountain running.</public>\n"
            + "<private>I should be thinking about Ken, who is somewhere in that house.</private>";

        var withScene = VerifyKnowledge("garden", render, scene: "The garden at night, the fountain running.");

        Assert.DoesNotContain(withScene, violation => violation.Evidence.Contains("knowledgeOutsideView", StringComparison.Ordinal));

        // Without a scene the position's public IS its text, so the same words are evidence and the claim is refused.
        var noScene = VerifyKnowledge("garden", render, scene: null);

        Assert.Contains(noScene, violation => violation.Evidence.Contains("knowledgeOutsideView", StringComparison.Ordinal));
    }

    private static IReadOnlyList<VerificationViolation> VerifyKnowledge(string sceneLocationId, string render, string? scene)
    {
        var plan = DramaVerifyFixtures.Position("becky", Contract());
        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["living-room"] = "Living and Dining Room",
            ["garden"] = "Secluded Garden",
            // The party's room graph includes the cabins ("Bunkie One/Two/Three"); the ordinal must not become a probe.
            ["bunkie-two"] = "Bunkie Two",
            ["game-room"] = "Game Room",
        };
        var beliefs = new List<PositionBeliefs>
        {
            new(
                "becky",
                [
                    new BelievedPresence(
                        "ken",
                        "Ken",
                        "living-room",
                        55m,
                        PresenceSources.LastKnown,
                        3,
                        "seen-1"),
                ]),
        };

        return DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("becky", render)],
            [
                new AgentPresence("becky", "Becky", Present: true, LocationId: "garden"),
                new AgentPresence("dean", "Dean", Present: true, LocationId: "garden"),
                new AgentPresence("ken", "Ken", Present: true, LocationId: "garden"),
            ],
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            scene is null ? null : new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan],
            SceneLocationId: sceneLocationId,
            LocationLabels: labels,
            Beliefs: beliefs));
    }

    [Fact]
    public void MissingPrivateWordTarget_FailsCfg003()
    {
        var contract = Contract() with { PrivateWordTarget = null };

        var error = Assert.Throws<DramaConfigurationException>(() => Verify(contract, ValidRender));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("PrivateWordTarget", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingPrivateSentenceTarget_FailsCfg003()
    {
        var contract = Contract() with { PrivateSentenceTarget = null };

        var error = Assert.Throws<DramaConfigurationException>(() => Verify(contract, ValidRender));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("PrivateSentenceTarget", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PrivateChannelOverConfiguredTarget_ReportsConfiguredWordAndSentenceCaps()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            privateWordTarget: new WordRange(10, 25),
            privateSentenceTarget: new WordRange(1, 3));
        var raw = "<public>" + DramaVerifyFixtures.PublicText + "</public>\n"
            + "<private>" + DramaVerifyFixtures.Words(30) + "</private>";

        var violations = Verify(contract, raw);

        var violation = Assert.Single(
            violations,
            candidate => candidate.Class == VerificationClass.Style
                && candidate.Evidence.Contains("private target of 25 words", StringComparison.Ordinal));
        Assert.Contains("at most 3 sentences", violation.Evidence, StringComparison.Ordinal);
    }

    private static BeatContract WatcherContract(IReadOnlyList<string>? mustInclude = null)
        => new(
            "ken",
            MustInclude: mustInclude ?? [],
            MustNot: [],
            StopCondition: "His part ends when the beat ends.",
            TempoId: "tempo.steady",
            IntensityCeiling: 2,
            WordTarget: new WordRange(80, 150),
            CovertActionIds: [ContractBuilder.WatcherPovCovertId],
            NoticedActionIds: [],
            BoundaryRuleIds: [],
            PrivateWordTarget: ContractBuilder.WatcherPrivateWordTarget,
            CovertWordTarget: ContractBuilder.WatcherCovertWordTarget,
            PrivateSentenceTarget: DramaFixtures.PrivateTargetPolicy().SentenceRange());

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static IReadOnlyList<VerificationViolation> Verify(
        BeatContract contract,
        string rawText,
        IReadOnlyList<AgentPresence>? presence = null,
        IReadOnlyList<BoundaryRuleEntry>? boundaries = null,
        VerifierPolicy? policy = null,
        AgentControl control = AgentControl.Engine)
        => DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(contract.AgentId, contract, control)],
            [new PositionRender(contract.AgentId, rawText)],
            presence ?? DramaVerifyFixtures.Presence(),
            boundaries ?? [],
            policy ?? DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format));

    /// <summary>
    /// D-123 (2026-11-28): a FINISH-IN-ACT plan is supposed to run past the act into the orgasm, so the same long render that is a
    /// stopOverrun for a stop-at-act beat is not one for it. Both halves are asserted here, because the pair is the whole point:
    /// the flag suppresses the overrun only when the plan says the beat runs to the finish.
    /// </summary>
    [Fact]
    public void FinishInAct_RunsPastTheBandWithoutAStopOverrun_AndStopAtActStillFails()
    {
        var longRender = "<public>" + DramaVerifyFixtures.Words(200) + "</public>";

        var stopAtAct = Verify(Contract(), longRender);
        Assert.Contains(stopAtAct, violation => violation.Evidence.StartsWith("stopOverrun: ", StringComparison.Ordinal));

        var finishInAct = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(Contract().AgentId, Contract(), AgentControl.Engine)],
            [new PositionRender(Contract().AgentId, longRender)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            StopPoint: StoryletStopPoints.FinishInAct));

        Assert.DoesNotContain(finishInAct, violation => violation.Evidence.StartsWith("stopOverrun: ", StringComparison.Ordinal));
    }
}
