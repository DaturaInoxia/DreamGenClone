using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-316 W2/W3: the appended watcher POV must not change anything the pair's scene reads Ã¢â‚¬â€ the word band, the scene's
/// cast, the scene contract. The operator's ruling (2026-12-11) is that an act is watcher-independent: "there should be
/// no difference wheather there is a watcher or not".
/// </summary>
public sealed class WatcherPovContractTests
{
    [Fact]
    public void TheSceneWordTarget_DoesNotCountAWatcherPosition()
    {
        var pair = new[]
        {
            Position("becky", PositionKind.Scene, new WordRange(200, 400)),
            Position("dean", PositionKind.Scene, new WordRange(200, 400)),
        };
        var watcher = Position("ken", PositionKind.WatcherPov, ContractBuilder.WatcherWordTarget);

        var without = ContractBuilder.SceneWordTarget(pair);
        var with = ContractBuilder.SceneWordTarget([.. pair, watcher]);

        Assert.Equal(without.Min, with.Min);
        Assert.Equal(without.Max, with.Max);
        // 200+200 words and 400+400 + the close allowance (80), not a word of it the watcher's.
        Assert.Equal(400, without.Min);
        Assert.Equal(880, without.Max);
    }

    [Fact]
    public void TheSceneWordCount_StillThrowsWhenOnlyWatchersArePlanned()
    {
        var watcher = Position("ken", PositionKind.WatcherPov, ContractBuilder.WatcherWordTarget);

        Assert.Throws<DramaConfigurationException>(() => ContractBuilder.SceneWordTarget([watcher]));
    }

    [Fact]
    public void ScenePositionsOf_KeepsEveryNonWatcherPosition()
    {
        var pair = new[]
        {
            Position("becky", PositionKind.Scene, new WordRange(200, 400)),
            Position("dean", PositionKind.Scene, new WordRange(200, 400)),
        };

        var scene = ContractBuilder.ScenePositionsOf([.. pair, Position("ken", PositionKind.WatcherPov, ContractBuilder.WatcherWordTarget)]);

        Assert.Equal(["becky", "dean"], scene.Select(position => position.AgentId));
    }

    [Fact]
    public void AnActWithAConcealedWatcher_AppendsThePovPositionLast()
    {
        var positions = Build(Encounter(), watcherPovAgentId: "ken").Positions;

        Assert.Equal(3, positions.Count);
        Assert.Equal(["becky", "dean", "ken"], positions.Select(position => position.AgentId));

        var watcher = positions[2];
        Assert.Equal(PositionKind.WatcherPov, watcher.Kind);
        Assert.Equal([ContractBuilder.WatcherPovCovertId], watcher.Contract.CovertActionIds);
        Assert.Equal(ContractBuilder.WatcherPrivateWordTarget, watcher.Contract.PrivateWordTarget);
        Assert.Equal(ContractBuilder.WatcherWordTarget, watcher.Contract.WordTarget);
        Assert.Contains(watcher.Contract.MustNot, clause => clause == ContractBuilder.WatcherPovUnseenClause);
        Assert.Contains(watcher.Contract.MustNot, clause => clause == ContractBuilder.WatcherPovNoPartInItClause);
        Assert.Contains(watcher.Contract.MustNot, clause => clause == ContractBuilder.WatcherPovNoKnowledgeClause);
    }

    [Fact]
    public void AConcealedPreludeObserver_DoesNotAcquireEncounterOrSpeechInstructions()
    {
        var watcher = Build(LoadStorylet("om.flirt"), watcherPovAgentId: "ken")
            .Positions.Single(position => position.AgentId == "ken");

        Assert.Equal(PositionKind.WatcherPov, watcher.Kind);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSightClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause =>
            clause == ContractBuilder.FirstWatcherReactionClause
            || clause == ContractBuilder.RepeatWatcherReactionClause);
        Assert.Contains(watcher.Contract.MustNot, clause => clause == ContractBuilder.WatcherPovNoPartInItClause);
    }

    [Fact]
    public void ConcealedWatcher_RequiresItsOwnControl_AndDoesNotUseTheOpenWatchersControl()
    {
        var error = Assert.Throws<DramaConfigurationException>(() => Build(
            Encounter(), watcherPovAgentId: "ken", watcherAgentId: "another",
            watcherControl: AgentControl.Operator, watcherPovControl: null));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("ken", error.Message);

        var positions = Build(Encounter(), watcherPovAgentId: "ken", watcherAgentId: "another",
            watcherControl: AgentControl.Operator, watcherPovControl: AgentControl.Engine).Positions;
        var watcher = Assert.Single(positions, position => position.Kind == PositionKind.WatcherPov);
        Assert.Equal("ken", watcher.AgentId);
        Assert.Equal(AgentControl.Engine, watcher.Control);
        Assert.DoesNotContain(positions, position => position.AgentId == "another");
    }

    [Fact]
    public void TheFirstWatchedEncounter_SwitchesThePrivateToAFirstTimeReaction_AndALaterOneToRecognition()
    {
        // D-432: the novelty belongs in his private reaction, not his cover. The first watched encounter is not written
        // as a practiced cuckold; a later watched encounter is not written as a fresh discovery.
        var first = Build(Encounter(), watcherPovAgentId: "ken", firstWatchedEncounter: true)
            .Positions.Single(position => position.AgentId == "ken");
        Assert.Contains(first.Contract.MustInclude, clause => clause == ContractBuilder.FirstWatcherReactionClause);
        Assert.DoesNotContain(first.Contract.MustInclude, clause => clause == ContractBuilder.RepeatWatcherReactionClause);

        var repeat = Build(Encounter(), watcherPovAgentId: "ken", firstWatchedEncounter: false)
            .Positions.Single(position => position.AgentId == "ken");
        Assert.Contains(repeat.Contract.MustInclude, clause => clause == ContractBuilder.RepeatWatcherReactionClause);
        Assert.DoesNotContain(repeat.Contract.MustInclude, clause => clause == ContractBuilder.FirstWatcherReactionClause);

        // No flag means no assumption: the caller that cannot know does not get either clause.
        var unknown = Build(Encounter(), watcherPovAgentId: "ken")
            .Positions.Single(position => position.AgentId == "ken");
        Assert.DoesNotContain(unknown.Contract.MustInclude, clause => clause == ContractBuilder.FirstWatcherReactionClause);
        Assert.DoesNotContain(unknown.Contract.MustInclude, clause => clause == ContractBuilder.RepeatWatcherReactionClause);
    }

    [Fact]
    public void AFirstTrailWatcher_GetsTheFirstTimeReactionInHisPrivateDirectives()
    {
        // D-432: the pre-act trail is a Scene watcher position, not a WatcherPov; it is the first time he sees them.
        var trail = DramaFixtures.MakeStorylet(
            "conceal.watcher.trail",
            roles: [DramaFixtures.Role(DramaRoles.Husband, order: 0)]);
        var ken = Build(trail, watcherAgentId: "ken", firstWatchedEncounter: true)
            .Positions.Single(position => position.AgentId == "ken");
        Assert.Contains(ken.Contract.PrivateDirectives!, clause => clause == ContractBuilder.FirstWatcherReactionClause);

        var later = Build(trail, watcherAgentId: "ken", firstWatchedEncounter: false)
            .Positions.Single(position => position.AgentId == "ken");
        Assert.Contains(later.Contract.PrivateDirectives!, clause => clause == ContractBuilder.RepeatWatcherReactionClause);
    }

    [Fact]
    public void AFinishResolveWatcher_GetsTheResidueActCoverClause()
    {
        // D-436 (session dc4505d7 step 12): the residue beat's own act (the facial feed) is what the watcher must cover;
        // the finish beat clause is not on this step.
        var residue = DramaFixtures.MakeStorylet(
            "finishresolve.facial.feed",
            tags: ["finish-resolve", "content:finish-resolve"],
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
            ]);
        var watcher = Build(residue, watcherPovAgentId: "ken")
            .Positions.Single(position => position.AgentId == "ken");
        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherResidueCoverClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherFinishCoverClause);
    }

    /// <summary>
    /// D-464 (2026-12-18, session 707bef99 step 11, operator: "Kens concealed needs to say what he is seeing not talk all
    /// around it, she is wiping cum of her face and putting in her mouth"): the watcher residue clause follows the
    /// SELECTED residue. The facial eat is her own fingers/tongue at the cheek, lip, under-eye and chin, tasting and
    /// swallowing; it is not the facial feed's cum-wet cock and it must name the cum explicitly.
    /// </summary>
    [Fact]
    public void AFinishResolveWatcher_OnFacialEat_GetsTheEatClause_NotTheFacialFeed()
    {
        var eat = LoadStorylet("finishresolve.facial.eat");
        var watcher = Build(eat, watcherPovAgentId: "ken")
            .Positions.Single(position => position.AgentId == "ken");
        var residue = Assert.Single(
            watcher.Contract.MustInclude,
            clause => clause.StartsWith(ContractBuilder.WatcherResiduePrefix, StringComparison.Ordinal));

        Assert.Contains("under her eye, her chin", residue, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tastes it and swallows", residue, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Name the cum, where it was, and how she takes it", residue, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("never 'it', 'the wet' or 'the mess'", residue, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cum-wet cock", residue, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("facial feed", residue, StringComparison.OrdinalIgnoreCase);
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    [Fact]
    public void TheWifePrivate_SwitchesOnFirstWithThisManAndFirstCheating()
    {
        // D-434: the wife's two novelty axes are independent. First with a new man after earlier cheating gets the
        // first-man novelty but the repeat-cheating experience; a history with this man but no earlier cheating gets
        // the reverse.
        var firstBoth = Wife(Encounter(), firstTimeWithThisMan: true, firstTimeCheating: true);
        Assert.Contains(firstBoth.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeFirstTimeWithThisManClause);
        Assert.Contains(firstBoth.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeFirstCheatingClause);
        Assert.DoesNotContain(firstBoth.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeRepeatWithThisManClause);
        Assert.DoesNotContain(firstBoth.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeRepeatCheatingClause);

        var newManOldCheat = Wife(Encounter(), firstTimeWithThisMan: true, firstTimeCheating: false);
        Assert.Contains(newManOldCheat.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeFirstTimeWithThisManClause);
        Assert.Contains(newManOldCheat.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeRepeatCheatingClause);

        var oldManFirstCheat = Wife(Encounter(), firstTimeWithThisMan: false, firstTimeCheating: true);
        Assert.Contains(oldManFirstCheat.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeRepeatWithThisManClause);
        Assert.Contains(oldManFirstCheat.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeFirstCheatingClause);

        var repeatBoth = Wife(Encounter(), firstTimeWithThisMan: false, firstTimeCheating: false);
        Assert.Contains(repeatBoth.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeRepeatWithThisManClause);
        Assert.Contains(repeatBoth.Contract.PrivateDirectives!, clause => clause == ContractBuilder.WifeRepeatCheatingClause);
    }

    [Fact]
    public void AClothedTouchOfHisCock_PrivateCarriesHisEndowmentAndTheWantToSeeItBare()
    {
        // D-475: the target actor's own endowed bands, not the wife's own (20/20 = Short/Narrow) and not a generic guess.
        var storylet = LoadStorylet("act.touch.clothed.performative");
        var other = With(
            DramaFixtures.Agent("dean", "other"),
            ("sex.endowmentLength", 72m),
            ("sex.endowmentGirth", 76m));
        var agents = new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["becky"] = With(
                DramaFixtures.Agent("becky", "wife"),
                ("sex.endowmentLength", 20m),
                ("sex.endowmentGirth", 20m)),
            ["dean"] = other,
            ["ken"] = DramaFixtures.Agent("ken", "husband"),
        };

        var positions = Build(storylet, watcherPovAgentId: "ken", agents: agents).Positions;
        var wife = positions.Single(position => position.AgentId == "becky");
        var clause = Assert.Single(
            wife.Contract.PrivateDirectives!,
            entry => entry.Contains("Her palm is on the front of his trousers", StringComparison.Ordinal));

        var length = CharacterBodyProjection.BandWord("sex.endowmentLength", 72m);
        var girth = CharacterBodyProjection.BandWord("sex.endowmentGirth", 76m);
        Assert.NotNull(length);
        Assert.NotNull(girth);
        Assert.Contains(length!.ToLowerInvariant() + " length", clause, StringComparison.Ordinal);
        Assert.Contains(girth!.ToLowerInvariant() + " girth", clause, StringComparison.Ordinal);
        Assert.Contains("wants to see it bare", clause, StringComparison.Ordinal);
        Assert.Contains("it does not say she has not learned his shape", clause, StringComparison.Ordinal);

        // The husband and the other man do not get her tactile knowledge.
        foreach (var agentId in new[] { "dean", "ken" })
        {
            var position = positions.Single(p => p.AgentId == agentId);
            Assert.DoesNotContain(
                position.Contract.PrivateDirectives ?? [],
                entry => entry.Contains("Her palm is on the front of his trousers", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void ThePairPositionsAreIdenticalWithAndWithoutTheWatcher()
    {
        // The operator's ruling, as a test: "there should be no difference wheather there is a watcher or not".
        var without = Build(Encounter());
        var with = Build(Encounter(), watcherPovAgentId: "ken");

        Assert.Equal(2, without.Positions.Count);
        Assert.Equal(3, with.Positions.Count);
        for (var index = 0; index < without.Positions.Count; index++)
        {
            Assert.Equal(without.Positions[index].AgentId, with.Positions[index].AgentId);
            Assert.Equal(without.Positions[index].Kind, with.Positions[index].Kind);
            Assert.Equal(
                ContractBuilder.Render(without.Positions[index].Contract),
                ContractBuilder.Render(with.Positions[index].Contract));
        }

        // The scene's band is unchanged: the watcher writes a covert and a private, never the scene.
        Assert.Equal(
            ContractBuilder.SceneWordTarget(without.Positions),
            ContractBuilder.SceneWordTarget(with.Positions));
    }

    [Fact]
    public void AnActAfterTheWatcherLearned_CarriesTheConcealFrameNotTheWatchFrame()
    {
        // W4b: once the watched act records `hides-knows` (his knowledge -> Secret, stance Watches) the ordinary table
        // would pick the "watch" frame, whose clause tells THEIR scene that he is watching. The POV beats that: their
        // scene stays the conceal frame, written from her belief.
        var learned = Build(
            Encounter(),
            watcherPovAgentId: "ken",
            knowledge: KnowledgeState.Secret,
            stance: SceneStance.Watches);

        var wife = learned.Positions[0];
        Assert.Contains(
            wife.Contract.MustInclude,
            clause => clause.Contains("Nobody knows where she is", StringComparison.Ordinal));
        Assert.DoesNotContain(
            wife.Contract.MustInclude,
            clause => clause.Contains("He is in the room and excluded from it", StringComparison.Ordinal));
    }

    [Fact]
    public void AWatchFrameBeat_WithAConcealedWatcher_GetsThePovPositionOnly()
    {
        // Both ids set (the open-watcher path and the POV path): the POV wins, because the open path's contract has no
        // covert at all and his sight would be lost.
        var positions = Build(
            Encounter(),
            watcherPovAgentId: "ken",
            knowledge: KnowledgeState.Secret,
            stance: SceneStance.Watches,
            watcherAgentId: "ken").Positions;

        var kens = positions.Where(position => position.AgentId == "ken").ToList();
        Assert.Single(kens);
        Assert.Equal(PositionKind.WatcherPov, kens[0].Kind);
        Assert.Equal([ContractBuilder.WatcherPovCovertId], kens[0].Contract.CovertActionIds);
    }

    [Fact]
    public void AnActUnderAConcealedWatcher_CarriesTheSameFrameAsWithoutHim()
    {
        // W4's guard: no frame is added or replaced for the PAIR's benefit. Their scene keeps the conceal frame (their
        // belief) in both builds; the only difference is his appended position.
        var without = Build(Encounter(), knowledge: KnowledgeState.Unaware, stance: SceneStance.Unaware);
        var with = Build(
            Encounter(),
            watcherPovAgentId: "ken",
            knowledge: KnowledgeState.Unaware,
            stance: SceneStance.Unaware);

        Assert.Equal(
            ContractBuilder.Render(without.Positions[0].Contract),
            ContractBuilder.Render(with.Positions[0].Contract));
        Assert.Contains(
            with.Positions[0].Contract.MustInclude,
            clause => clause.Contains("Nobody knows where she is", StringComparison.Ordinal));
    }

    [Fact]
    public void TheFinishBeatsWatcherContract_CarriesNoFinishClause()
    {
        // A finish beat gives the pair "he comes <where>". The watcher POSITION must never carry it: the landing is not
        // his act, and its presence in his contract would make his render write another man's finish.
        var finish = new FinishChoice(
            new FinishMove("finish-him", "On Face", ["6a"], "true", 1, Submission: false, "asks", null, "Eyes Closed"),
            "6a",
            "will",
            "asks",
            "eager",
            "Eyes Closed",
            Swallow: false,
            Overridden: false);

        var positions = Build(Encounter(), watcherPovAgentId: "ken", finish: finish).Positions;

        Assert.Contains(
            positions[0].Contract.MustInclude,
            clause => clause.Contains("The finish:", StringComparison.Ordinal));
        var watcher = positions.Single(position => position.AgentId == "ken");
        Assert.DoesNotContain(
            watcher.Contract.MustInclude,
            clause => clause.Contains("The finish:", StringComparison.Ordinal));
        // D-429: the watcher cover must cover the whole finish beat (orgasm and request before the emission), not only
        // the final emission.
        Assert.Contains(ContractBuilder.WatcherFinishCoverClause, watcher.Contract.MustInclude);
    }

    [Fact]
    public void TheWatchersCovert_CarriesALength_AndTheExplicitDetailClause()
    {
        // D-319 (operator 2026-12-13): the cover was coming back at 20-90 words while the private carried the sight of
        // the act. The POV contract now states a covert floor and an explicit, detailed sight clause.
        var watcher = Build(Encounter(), watcherPovAgentId: "ken").Positions.Single(position => position.AgentId == "ken");

        Assert.Equal(ContractBuilder.WatcherCovertWordTarget, watcher.Contract.CovertWordTarget);
        Assert.Equal(ContractBuilder.WatcherPrivateWordTarget, watcher.Contract.PrivateWordTarget);
        // D-425: the cover must track the current act pose, not the previous page's water/lap geometry.
        Assert.Contains(ContractBuilder.WatcherCurrentStagingClause, watcher.Contract.MustInclude);

        var render = ContractBuilder.Render(watcher.Contract);
        Assert.Contains("Covert words: 180-340", render, StringComparison.Ordinal);
        Assert.Contains("explicit and detailed", render, StringComparison.Ordinal);
        Assert.Contains("what reaches him as sound", render, StringComparison.Ordinal);
        // D-417: the cover is first-person, the act-first sight is first, and the hiding cost belongs to the private.
        Assert.Contains("first-person voice (I/me/my)", render, StringComparison.Ordinal);
        Assert.Contains("on a finish beat the finish itself", render, StringComparison.Ordinal);
        Assert.Contains("cost of staying hidden", render, StringComparison.Ordinal);
        // D-430: the private reaction comes from this man's character, not a news report of the acts.
        Assert.Contains("character and composition", render, StringComparison.Ordinal);
        Assert.Contains("compersion ('good for her')", render, StringComparison.Ordinal);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause.Contains("The cost of staying hidden belongs to him", StringComparison.Ordinal));
    }

    [Fact]
    public void ANoSpeechAct_DoesNotAskTheWatcherForWordsOrMouths()
    {
        // D-406 (session bb709d9d step 9): act.hand-brush's authored sound is "the room noise; neither of them says
        // anything". The watcher's contract unconditionally asked "What she says reaches him ... the words", and the
        // covert invented an exchange. The no-speech act must replace that clause (and the sight's "mouths") with the
        // no-speech material.
        var entry = DramaFixtures.MakeStorylet(
            "act.hand-brush",
            tags: ["ladder"],
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
            ],
            effects:
            [
                "fact('intimacy-step', {a: wife, b: other, code: '1b', scene: world.scene.number}, channel: 'Private')",
            ]);
        var noSpeech = new StoryletEntry(
            entry.Id,
            entry.Version,
            entry.Payload with
            {
                Mechanics = new StoryletMechanics(Sound: "the room noise; neither of them says anything"),
            });

        var watcher = Build(noSpeech, watcherPovAgentId: "ken")
            .Positions.Single(position => position.AgentId == "ken");

        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSpeechClause);
        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSightClauseNoSpeech);
        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovNoSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause.Contains("the mouths", StringComparison.Ordinal));
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause.Contains("the bamboo", StringComparison.Ordinal));
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause.Contains("the fountain", StringComparison.Ordinal));
    }

    [Fact]
    public void ASpeechAct_StillGetsTheWatcherSpeechClause()
    {
        // The D-406 fix is conditional: a beat whose sound supplies speech keeps the D-316/D-319 "what she says" clause.
        var entry = DramaFixtures.MakeStorylet(
            "act.hand-brush",
            tags: ["ladder"],
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
            ]);
        var speech = new StoryletEntry(
            entry.Id,
            entry.Version,
            entry.Payload with
            {
                Mechanics = new StoryletMechanics(Sound: "she whispers his name against his jaw"),
            });

        var watcher = Build(speech, watcherPovAgentId: "ken")
            .Positions.Single(position => position.AgentId == "ken");

        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSpeechClause);
        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSightClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovNoSpeechClause);
    }

    [Fact]
    public void AQuietBandsBeat_GivesTheWatcherTheMuffledClause()
    {
        // D-437 (Â§0 ruling 6): a V0-V1 encounter's words do not carry. The watcher gets breath, pitch and the shape of a
        // voice - never the words themselves - from the SAME bands the scene's audibility line is composed from.
        var bands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
        {
            ["becky"] = new SpeechBeat(1, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            ["dean"] = new SpeechBeat(1, 1, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
        };

        var watcher = Build(Encounter(), watcherPovAgentId: "ken", speechBands: bands)
            .Positions.Single(position => position.AgentId == "ken");

        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovMuffledSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovNoSpeechClause);
    }

    [Fact]
    public void ALoudBandsBeat_GivesTheWatcherTheFullSpeechClause()
    {
        var bands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
        {
            ["becky"] = new SpeechBeat(4, 2, SpeechAdoration.Praise, true, SpeechHusbandReference.None, false),
            ["dean"] = new SpeechBeat(3, 1, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
        };

        var watcher = Build(Encounter(), watcherPovAgentId: "ken", speechBands: bands)
            .Positions.Single(position => position.AgentId == "ken");

        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovMuffledSpeechClause);
    }

    [Fact]
    public void ABeatWithNoBands_KeepsThePreFeatureSpeechClause()
    {
        // Documented absence: no speech-mode facts for the open scene (a pre-D-437 journal, a fixture) leaves the
        // watcher's clause exactly as D-316/D-319 wrote it â€” no band is invented.
        var watcher = Build(Encounter(), watcherPovAgentId: "ken")
            .Positions.Single(position => position.AgentId == "ken");

        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovMuffledSpeechClause);
    }

    [Fact]
    public void AFacadeVoiceBeat_GivesTheWatcherTheFacadeHearingClause()
    {
        // D-568 (Step 6): the pair's loudest facade-flagged carrying voice (V>0) decides the clause. A flagged
        // V4/V2 beat would otherwise read as the loud ordinary clause; it gets the facade clause instead.
        var bands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
        {
            ["becky"] = new SpeechBeat(4, 1, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                FacadeVoice: true, Whisper: 2, WhisperExplicit: 1, NonSpokenIntensity: 2),
            ["dean"] = new SpeechBeat(2, 1, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                FacadeVoice: true, Whisper: 2, WhisperExplicit: 1, NonSpokenIntensity: 2),
        };

        var watcher = Build(Encounter(), watcherPovAgentId: "ken", speechBands: bands)
            .Positions.Single(position => position.AgentId == "ken");

        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovFacadeSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovMuffledSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovNoSpeechClause);
    }

    [Fact]
    public void TheFacadeHearingClause_KeepsTheWhisperedWordsOutOfHisReach()
    {
        // The facade clause is the ONE hearing clause: it hands him the conversation at room physics and states
        // that the whispered fragments and every non-spoken sound never arrive as intelligible words.
        var bands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
        {
            ["becky"] = new SpeechBeat(3, 1, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                FacadeVoice: true, Whisper: 2, WhisperExplicit: 2, NonSpokenIntensity: 2),
        };

        var watcher = Build(Encounter(), watcherPovAgentId: "ken", speechBands: bands)
            .Positions.Single(position => position.AgentId == "ken");

        var hearing = watcher.Contract.MustInclude.Where(clause =>
            clause == ContractBuilder.WatcherPovFacadeSpeechClause
            || clause == ContractBuilder.WatcherPovSpeechClause
            || clause == ContractBuilder.WatcherPovMuffledSpeechClause
            || clause == ContractBuilder.WatcherPovNoSpeechClause).ToList();
        Assert.Equal([ContractBuilder.WatcherPovFacadeSpeechClause], hearing);
        Assert.Contains("do not reach him as intelligible words", ContractBuilder.WatcherPovFacadeSpeechClause, StringComparison.Ordinal);
    }

    [Fact]
    public void AFlaggedAllV0Beat_FallsThroughToTheMuffledClause()
    {
        // A flagged beat whose every speaker is V0 has no carrying conversation: it never gets a conversation
        // clause of its own and falls through to the quiet-pair clause.
        var bands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
        {
            ["becky"] = new SpeechBeat(0, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                FacadeVoice: true, Whisper: 0, WhisperExplicit: 0, NonSpokenIntensity: 2),
            ["dean"] = new SpeechBeat(0, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                FacadeVoice: true, Whisper: 0, WhisperExplicit: 0, NonSpokenIntensity: 2),
        };

        var watcher = Build(Encounter(), watcherPovAgentId: "ken", speechBands: bands)
            .Positions.Single(position => position.AgentId == "ken");

        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovMuffledSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovFacadeSpeechClause);
    }

    [Fact]
    public void AMixedFacadeOrdinaryBeat_GivesTheWatcherTheFacadeClause()
    {
        // The loudest FLAGGED voice decides, not the loudest voice overall: an ordinary V5 beside a facade V2
        // still renders the conversation the watcher hears under the cover.
        var bands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
        {
            ["becky"] = new SpeechBeat(2, 1, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                FacadeVoice: true, Whisper: 2, WhisperExplicit: 1, NonSpokenIntensity: 2),
            ["dean"] = new SpeechBeat(5, 2, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
        };

        var watcher = Build(Encounter(), watcherPovAgentId: "ken", speechBands: bands)
            .Positions.Single(position => position.AgentId == "ken");

        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovFacadeSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSpeechClause);
    }

    [Fact]
    public void AnActForbiddingSpeech_StillWinsOverTheBands()
    {
        // D-406's precedence is unchanged: an act whose authored sound says neither of them says anything gets the
        // no-speech clause whatever the bands say - the act is content, the bands are a range.
        var entry = DramaFixtures.MakeStorylet(
            "act.hand-brush",
            tags: ["ladder"],
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
            ]);
        var noSpeech = new StoryletEntry(
            entry.Id,
            entry.Version,
            entry.Payload with
            {
                Mechanics = new StoryletMechanics(Sound: "the room noise; neither of them says anything"),
            });
        var bands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
        {
            ["becky"] = new SpeechBeat(4, 2, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            ["dean"] = new SpeechBeat(4, 2, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
        };

        var watcher = Build(noSpeech, watcherPovAgentId: "ken", speechBands: bands)
            .Positions.Single(position => position.AgentId == "ken");

        Assert.Contains(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovNoSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovSpeechClause);
        Assert.DoesNotContain(watcher.Contract.MustInclude, clause => clause == ContractBuilder.WatcherPovMuffledSpeechClause);
    }

    [Fact]
    public void AHusbandWhoKnows_CarriesTheKnowledgeAndTheActsHeWatched_OnHisPositionOnly()
    {
        // D-325 (operator 2026-12-13: "he should have full memory of what he saw each act"). Session 0b4c33f8's return and
        // failed confront read him as a man who merely suspects, because his prompt carried no knowledge and no act list.
        var storylet = DramaFixtures.MakeStorylet(
            "husband.confront",
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Husband, order: 1),
            ]);
        IReadOnlyList<string> acts = ["his hands on her bare skin", "his mouth on her breast"];

        var positions = Build(storylet, knowledge: KnowledgeState.Secret, stance: SceneStance.Watches, watchedActs: acts).Positions;
        var husband = positions.Single(position => position.AgentId == "ken");
        Assert.Contains(husband.Contract.PrivateDirectives!, clause => clause == ContractBuilder.HusbandKnowledgeClause(KnowledgeState.Secret));
        Assert.Contains(husband.Contract.PrivateDirectives!, clause => clause == ContractBuilder.HusbandWatchedActsClause(acts));

        // D-630: the shared scene is built from his contract on a husband-led beat, so neither the knowledge nor a
        // prohibition about it may appear there.
        var scene = ContractBuilder.Render(ContractBuilder.SceneContractFor(husband.Contract, husband.Contract.WordTarget));
        Assert.DoesNotContain("He knows", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("private", scene, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(acts[0], scene, StringComparison.Ordinal);

        var wife = positions.Single(position => position.AgentId == "becky");
        Assert.Null(wife.Contract.PrivateDirectives);

        // An acknowledged knowledge is shared, so the scene does carry it.
        var open = Build(storylet, knowledge: KnowledgeState.Open, stance: SceneStance.Watches, watchedActs: acts).Positions;
        Assert.Contains(
            ContractBuilder.HusbandKnowledgeClause(KnowledgeState.Open),
            open.Single(position => position.AgentId == "ken").Contract.MustInclude);

        // An unaware husband carries nothing: no knowledge, no act list.
        var unaware = Build(storylet, knowledge: KnowledgeState.Unaware, stance: SceneStance.Unaware, watchedActs: acts).Positions;
        var unawareHusband = unaware.Single(position => position.AgentId == "ken");
        Assert.DoesNotContain(
            unawareHusband.Contract.PrivateDirectives ?? [],
            clause => clause.StartsWith("What he has already watched", StringComparison.Ordinal));
    }

    [Fact]
    public void AConcealWatcherFamilyBeat_RendersTheWatchersCovertProse()
    {
        // D-350 (2026-12-13, operator: "the follow steps should have had Ken Concealed Prose but did not"): the family's
        // position was a Scene, so the page carried no covert segment at all. The husband's position on take/trail/follow is
        // now the WatcherPov kind with the covert target - his own hidden prose.
        var storylet = DramaFixtures.MakeStorylet(
            "conceal.watcher.follow",
            roles:
            [
                DramaFixtures.Role(DramaRoles.Husband, order: 0),
                DramaFixtures.Role(DramaRoles.Wife, renders: false, order: 1),
                DramaFixtures.Role(DramaRoles.Other, renders: false, order: 2),
            ],
            contract: new StoryletContract(["He follows them and settles in the dark."], [], "stop once he is hidden", []));

        var positions = Build(storylet).Positions;

        var ken = Assert.Single(positions, position => position.AgentId == "ken");
        // D-350 addendum: the kind stays Scene (the scene band counts Scene positions), and the concealed prose is the
        // scene contract's covert segment.
        Assert.Equal(PositionKind.Scene, ken.Kind);
        // The crash this addendum fixes: SceneWordTarget counts Scene positions only, so a WatcherPov-only beat threw
        // DRAMA-CFG-002 ("A scene word target needs at least one rendering position").
        var band = ContractBuilder.SceneWordTarget(positions);
        Assert.True(band.Min > 0);
        Assert.Equal(ContractBuilder.WatcherCovertWordTarget, ken.Contract.CovertWordTarget);
        Assert.Contains(ContractBuilder.WatcherPovCovertId, ken.Contract.CovertActionIds);
    }

    [Fact]
    public void TheConcealWatcherReturn_IsNotAWatchCoverBeat()
    {
        // D-424 (session d87df4c5 step 13): the return was caught by the `conceal.watcher.` prefix and got the 180-340
        // watch cover; the writer filled the cover with a recap from the gap while the shared scene showed his return.
        // The return's recall belongs to the private, so it must carry no covert target and no watch action.
        var storylet = DramaFixtures.MakeStorylet(
            "conceal.watcher.return",
            roles:
            [
                DramaFixtures.Role(DramaRoles.Husband, order: 0),
                DramaFixtures.Role(DramaRoles.Wife, renders: false, order: 1),
                DramaFixtures.Role(DramaRoles.Other, renders: false, order: 2),
            ],
            contract: new StoryletContract(["Show him leaving and getting back to his believed place."], [], "stop once he is back", []));

        var ken = Assert.Single(
            Build(storylet, knowledge: KnowledgeState.Secret, stance: SceneStance.Watches, watchedEncounter: true).Positions,
            position => position.AgentId == "ken");

        Assert.Null(ken.Contract.CovertWordTarget);
        Assert.DoesNotContain(ContractBuilder.WatcherPovCovertId, ken.Contract.CovertActionIds);
        Assert.Equal(ContractBuilder.ReturnPrivateWordTarget, ken.Contract.PrivateWordTarget);
        Assert.NotEmpty(ken.Contract.PrivateDirectives ?? []);
    }

    [Fact]
    public void ThePovContract_UsesTheLocationsVoyeurText_NotTheGenericVantageFact()
    {
        // D-377 T1 (2026-12-15, session 597d281e): the generic vantage fact ("a gap or a door-width ... he cannot see the
        // whole of them at once") made the hot tub's covert text echo "never both whole". The POV contract states the
        // location's own voyeur text instead.
        var positions = Build(
            Encounter(),
            watcherPovAgentId: "ken",
            watcherVantage: "a gap or a door-width: a strip of the floor and the low edge of the furniture at his eye level",
            sceneVoyeurDescription: "The bamboo screen opens at eye level at the deck's garden edge, a gap in the stalks six feet from the tub.").Positions;
        var watcher = positions.Single(position => position.AgentId == "ken" && position.Kind == PositionKind.WatcherPov);

        // D-417: the sight comes first; the vantage is the second must-include, still the location's own voyeur text.
        Assert.Equal(ContractBuilder.WatcherPovSightClause, watcher.Contract.MustInclude[0]);
        var limit = watcher.Contract.MustInclude.Single(clause => clause.StartsWith("The limit on his sight", StringComparison.Ordinal));
        Assert.Contains("The bamboo screen opens at eye level", limit, StringComparison.Ordinal);
        Assert.DoesNotContain("a gap or a door-width", limit, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSight_IsStatedFirst_AndTheVantageAfterItLimitsIt()
    {
        // D-339 held the sightline; D-417 (session 83105d9b steps 8-10) makes the act the subject and the vantage its
        // limit. The first must-include is the sight; the recorded vantage is second, not the lead instruction.
        const string vantage = "a gap under a baseboard: a strip of the floor edge, and the sound carries";
        var positions = Build(Encounter(), watcherPovAgentId: "ken", watcherVantage: vantage).Positions;
        var watcher = positions.Single(position => position.AgentId == "ken" && position.Kind == PositionKind.WatcherPov);

        Assert.Equal(ContractBuilder.WatcherPovSightClause, watcher.Contract.MustInclude[0]);
        Assert.Equal(ContractBuilder.WatcherVantageClause(vantage), watcher.Contract.MustInclude[1]);
        Assert.Contains("The limit on his sight is his hiding place", watcher.Contract.MustInclude[1], StringComparison.Ordinal);
        Assert.Contains("say plainly what it hides", watcher.Contract.MustInclude[1], StringComparison.Ordinal);
        Assert.Contains("event continuity only, never proof of what he can see or hear", watcher.Contract.MustInclude[1], StringComparison.Ordinal);
        Assert.Contains("faces, expressions, mouths or words", watcher.Contract.MustInclude[1], StringComparison.Ordinal);
    }
    [Theory]
    [InlineData("finishresolve.return")]
    [InlineData("brief.return-composed")]
    [InlineData("publicfacade.composed-return")]
    public void TheReturnBeat_GivesTheHusbandWhoKnows_TheOrdinarySurfaceClause(string returnId)
    {
        // D-322 (operator: "the return is now different, the husband knows what she was doing he saw it"): the return is
        // the one place his knowledge shows in the pair's scene Ã¢â‚¬â€ performed, never spoken. Session 0b4c33f8 step 22 used
        // `brief.return-composed`, so the whole return family carries it.
        var storylet = DramaFixtures.MakeStorylet(
            returnId,
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Husband, order: 1),
            ]);

        var knowing = Build(
            storylet,
            knowledge: KnowledgeState.Secret,
            stance: SceneStance.Watches,
            watchedActs: ["his hand inside her", "finish.him", "finishresolve.pussy.hold"]).Positions;
        var husband = knowing.Single(position => position.AgentId == "ken");
        Assert.DoesNotContain(husband.Contract.MustInclude, clause => clause == ContractBuilder.HusbandKnowsReturnClause);
        var wife = knowing.Single(position => position.AgentId == "becky");
        Assert.DoesNotContain(wife.Contract.MustInclude, clause => clause == ContractBuilder.HusbandKnowsReturnClause);

        // D-378 / D-630: the knowledge, memory and pretence contract reach him only through his private directives.
        Assert.Contains(husband.Contract.PrivateDirectives!, clause => clause == ContractBuilder.HusbandKnowsReturnClause);
        Assert.Contains(husband.Contract.PrivateDirectives!, clause => clause == ContractBuilder.HusbandReturnRecallClause);
        Assert.Contains(husband.Contract.PrivateDirectives!, clause => clause == ContractBuilder.HusbandReturnPretenceClause);
        Assert.Contains(husband.Contract.PrivateDirectives!, clause => clause.StartsWith("What he has already watched tonight", StringComparison.Ordinal));
        Assert.Equal(ContractBuilder.ReturnPrivateWordTarget, husband.Contract.PrivateWordTarget);
        Assert.Equal(ContractBuilder.ReturnPrivateSentenceTarget, husband.Contract.PrivateSentenceTarget);
        Assert.Contains(husband.Contract.PrivateDirectives!, clause => clause.Contains("Do not write him as surprised, suspicious, or accidentally discovering", StringComparison.Ordinal));

        // The wife's side never learns he watched, so no private directive reaches her position.
        Assert.Null(wife.Contract.PrivateDirectives);

        // An unaware husband's return carries nothing about what he saw.
        var unaware = Build(storylet, knowledge: KnowledgeState.Unaware, stance: SceneStance.Unaware).Positions;
        Assert.DoesNotContain(
            unaware.Single(position => position.AgentId == "ken").Contract.PrivateDirectives ?? [],
            clause => clause == ContractBuilder.HusbandKnowsReturnClause);
    }

    [Fact]
    public void ADisplayWitnessSecret_WithoutWatcherPovMemory_DoesNotClaimTheHusbandSawTheFinish()
    {
        // D-393 (session 644e1335 step 13): the display witness at step 3 made Ken Secret (hides-knows), but he never
        // watched the garden finish. The return must not claim he saw her do it or put the finish in his private just
        // because the generic knowledge state is Secret.
        var storylet = DramaFixtures.MakeStorylet(
            "finishresolve.return",
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Husband, order: 1),
            ]);
        var finish = new FinishMemory("Pearl Necklace", "grinding", 70, "clean");

        var positions = Build(
            storylet,
            knowledge: KnowledgeState.Secret,
            stance: SceneStance.Watches,
            finishMemory: finish,
            watchedEncounter: false).Positions;
        var husband = positions.Single(position => position.AgentId == "ken");

        Assert.DoesNotContain(husband.Contract.MustInclude, clause => clause == ContractBuilder.HusbandKnowsReturnClause);
        Assert.DoesNotContain(
            husband.Contract.PrivateDirectives ?? [],
            clause => clause == ContractBuilder.HusbandKnowsReturnClause
                || clause == ContractBuilder.HusbandReturnRecallClause
                || clause.StartsWith("The finish he watched:", StringComparison.Ordinal));

        // The wife's residue still reaches her private: the finish happened to her whether or not he watched it.
        var wife = positions.Single(position => position.AgentId == "becky");
        Assert.Contains(
            wife.Contract.PrivateDirectives ?? [],
            clause => clause.StartsWith("Carry the physical finish back", StringComparison.Ordinal));
    }

    private static PositionPlan Wife(
        StoryletEntry storylet,
        bool? firstTimeWithThisMan = null,
        bool? firstTimeCheating = null)
        => Build(
                storylet,
                firstTimeWithThisMan: firstTimeWithThisMan,
                firstTimeCheating: firstTimeCheating)
            .Positions.Single(position => position.AgentId == "becky");

    private static StoryletEntry Encounter()
        => DramaFixtures.MakeStorylet(
            "act.oral.mutual",
            tags: ["ladder"],
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
            ],
            effects:
            [
                "fact('intimacy-step', {a: wife, b: other, code: '6a', scene: world.scene.number}, channel: 'Private')",
            ]);

    private static ContractSet Build(
        StoryletEntry storylet,
        string? watcherPovAgentId = null,
        KnowledgeState? knowledge = null,
        SceneStance? stance = null,
        string? watcherAgentId = null,
        FinishChoice? finish = null,
        IReadOnlyList<string>? watchedActs = null,
        string? watcherVantage = null,
        string? sceneVoyeurDescription = null,
        bool watchedEncounter = false,
        FinishMemory? finishMemory = null,
        bool? firstWatchedEncounter = null,
        bool? firstTimeWithThisMan = null,
        bool? firstTimeCheating = null,
        IReadOnlyDictionary<string, SpeechBeat>? speechBands = null,
        IReadOnlyDictionary<string, AgentRuntime>? agents = null,
        AgentControl? watcherControl = AgentControl.Engine,
        AgentControl? watcherPovControl = AgentControl.Engine)
        => ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Wife] = "becky",
                [DramaRoles.Other] = "dean",
                [DramaRoles.Husband] = "ken",
            },
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
                ["ken"] = "Ken",
            },
            Knowledge: knowledge,
            WatchedActs: watchedActs,
            WatchedEncounter: watchedEncounter,
            FirstWatchedEncounter: firstWatchedEncounter,
            FirstTimeWithThisMan: firstTimeWithThisMan,
            FirstTimeCheating: firstTimeCheating,
            SpeechBands: speechBands,
            FinishMemory: finishMemory,
            WatcherVantage: watcherVantage,
            SceneVoyeurDescription: sceneVoyeurDescription,
            Stance: stance,
            Finish: finish,
            WatcherAgentId: watcherAgentId,
            WatcherControl: watcherControl,
            WatcherPovAgentId: watcherPovAgentId,
            WatcherPovControl: watcherPovControl,
            Agents: agents));

    private static AgentRuntime With(AgentRuntime agent, params (string Path, decimal Value)[] dims)
    {
        var copy = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dims)
        {
            copy[path] = value;
        }

        return agent with { Dims = copy };
    }

    private static PositionPlan Position(string agentId, PositionKind kind, WordRange target)
        => new(
            agentId,
            AgentControl.Engine,
            new BeatContract(
                agentId,
                MustInclude: [],
                MustNot: [],
                StopCondition: "stop",
                TempoId: "tempo.steady",
                IntensityCeiling: 2,
                WordTarget: target,
                CovertActionIds: [],
                NoticedActionIds: [],
                BoundaryRuleIds: []),
            kind);
}
