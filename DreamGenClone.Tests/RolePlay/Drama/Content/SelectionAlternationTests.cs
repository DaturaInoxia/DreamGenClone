using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE DIRECTOR STOPS LOOPING (D-048, D-049 — 2026-11-26). Session <c>12caf9d3</c> played EIGHT consecutive ladder beats
/// (19-26), and after beat 18 the husband was never bound again: twenty beats in which the page had two people in it and
/// the engine had two roles. Nothing in selection could see either, because the only history a beat received was a bag of
/// tags and a tension number. These proofs pin the two rules that make a run visible:
/// <list type="bullet">
/// <item><b>alternation</b> — no more than <see cref="StoryletSelector.AlternationRun"/> consecutive committed beats of
/// one act kind, while another kind is available to play;</item>
/// <item><b>principal rotation</b> — if the husband has been off the page for
/// <see cref="StoryletSelector.HusbandRotationBeats"/> beats he is due, while a beat that would bind him is available.</item>
/// </list>
/// Both rules are deliberately guarded: a night whose only drawable content is the kind that has just run, or a beat the
/// pack has nothing for the husband in, plays on rather than dying with <c>DRAMA-SEL-001</c>. The proofs pin the guard too,
/// because a rule that can empty the pool is a worse defect than the run it fixes.
/// </summary>
public sealed class SelectionAlternationTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void Alternation_RefusesAFourthConsecutiveEscalationBeat_WhileAnotherKindIsAvailable()
    {
        // Two beats of different kinds are both eligible; the escalation family has just run three times.
        var outcome = Select(
            [
                Storylet("ladder.probe", tags: ["ladder", "agenda:intimacy"], roles: ["wife", "other"]),
                Storylet("facilitate.probe", tags: ["content:facilitate", "agenda:couple-time"], roles: ["wife", "husband"]),
            ],
            Recent(3, SceneThread.Escalation));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("facilitate.probe", chosen.Storylet.Id);

        // The refused beat is journaled with its own name, not silently dropped.
        var escalation = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "ladder.probe");
        Assert.False(escalation.Eligible);
        Assert.Contains(
            StoryletSelector.AlternationFailurePrefix + SceneThread.Escalation,
            escalation.Failed);
    }

    [Fact]
    public void Alternation_KeepsTheFourthBeat_WhenItIsTheOnlyKindThereIs()
    {
        // The pack has nothing else to play. The cap must NOT empty the pool: a fourth escalation beat is a worse night,
        // but a step that cannot select is no night at all.
        var outcome = Select(
            [Storylet("ladder.probe", tags: ["ladder", "agenda:intimacy"], roles: ["wife", "other"])],
            Recent(3, SceneThread.Escalation));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("ladder.probe", chosen.Storylet.Id);
        var only = Assert.Single(outcome.Report.Candidates);
        Assert.True(only.Eligible);
        Assert.DoesNotContain(StoryletSelector.AlternationFailurePrefix + SceneThread.Escalation, only.Failed);
    }

    [Fact]
    public void Alternation_NeedsARealRun_SoTwoBeatsOfAKindDoNotTripIt()
    {
        var outcome = Select(
            [
                Storylet("ladder.probe", tags: ["ladder", "agenda:intimacy"], roles: ["wife", "other"]),
                Storylet("facilitate.probe", tags: ["content:facilitate", "agenda:couple-time"], roles: ["wife", "husband"]),
            ],
            Recent(StoryletSelector.AlternationRun - 1, SceneThread.Escalation));

        Assert.All(outcome.Report.Candidates, candidate => Assert.True(candidate.Eligible));
    }

    [Fact]
    public void HusbandRotation_ForcesAHusbandBeat_WhenHeHasBeenOffThePage()
    {
        var outcome = Select(
            [
                Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"]),
                Storylet("couple.probe", tags: ["agenda:socialize"], roles: ["wife", "husband"]),
            ],
            // Four beats, none of which put the husband on the page.
            SoloBeats(StoryletSelector.HusbandRotationBeats));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("couple.probe", chosen.Storylet.Id);
        Assert.Equal(Husband, chosen.Bindings[DramaRoles.Husband]);

        var solo = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "wife.solo-probe");
        Assert.False(solo.Eligible);
        Assert.Contains(StoryletSelector.HusbandDueFailure, solo.Failed);
    }

    [Fact]
    public void HusbandRotation_StopsAsking_OnceHeHasBeenBound()
    {
        var outcome = Select(
            [
                Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"]),
                Storylet("couple.probe", tags: ["agenda:socialize"], roles: ["wife", "husband"]),
            ],
            [
                .. SoloBeats(StoryletSelector.HusbandRotationBeats - 1),
                new RecentBeat("couple.probe", SceneThread.Social, ["wife", "husband"]),
            ]);

        Assert.All(outcome.Report.Candidates, candidate => Assert.True(candidate.Eligible));
    }

    [Fact]
    public void HusbandRotation_DoesNotRefuseWhenNoCandidateCouldBindHim()
    {
        var outcome = Select(
            [Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"])],
            Recent(StoryletSelector.HusbandRotationBeats, SceneThread.Social));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("wife.solo-probe", chosen.Storylet.Id);
        Assert.True(Assert.Single(outcome.Report.Candidates).Eligible);
    }

    [Fact]
    public void HusbandRotation_IgnoresAnOperatorControlledHusband()
    {
        // The player writes the husband: the engine has nothing to rotate to, and the rule must not refuse the night.
        var agents = Agents(husbandControl: AgentControl.Operator);
        var outcome = Select(
            [
                Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"]),
                Storylet("couple.probe", tags: ["agenda:socialize"], roles: ["wife", "husband"]),
            ],
            Recent(StoryletSelector.HusbandRotationBeats, SceneThread.Social),
            agents);

        Assert.All(outcome.Report.Candidates, candidate => Assert.True(candidate.Eligible));
    }

    // ── D-036: nobody on stage is not a beat ────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// D-035/D-036 (measured twice in real nights: session <c>3a05e13a</c> steps 33 and 39, session <c>abe001ae</c> steps
    /// 34 and 43): a storylet whose every role is non-rendering stages nobody, so its beat renders nothing. It is refused
    /// by name while a beat that stages someone is available.
    /// </summary>
    [Fact]
    public void AStoryletThatStagesNobody_IsNotTheWholeOfABeat_WhileAnotherBeatCanRender()
    {
        var outcome = Select(
            [
                SilentStorylet("world.arrival"),
                Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"]),
            ],
            recent: []);

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("wife.solo-probe", chosen.Storylet.Id);

        var silent = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "world.arrival");
        Assert.False(silent.Eligible);
        Assert.Contains(StoryletSelector.SilentBeatFailure, silent.Failed);
    }

    /// <summary>
    /// The guard: when the night has NOTHING else to play, a silent beat still plays. A hole in the page is bad; a step
    /// that cannot select is worse, and the first attempt at this rule broke twenty-odd tests by refusing outright.
    /// </summary>
    [Fact]
    public void AStoryletThatStagesNobody_StillPlays_WhenItIsAllThereIs()
    {
        var outcome = Select([SilentStorylet("world.arrival")], recent: []);

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("world.arrival", chosen.Storylet.Id);
        Assert.True(Assert.Single(outcome.Report.Candidates).Eligible);
    }

    /// <summary>A world storylet of the shape that produced the silent beats: real facts, no rendered role.</summary>
    private static StoryletEntry SilentStorylet(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:world"],
            // A real role so the binder can fill it — the point is that nobody is STAGED, not that nobody is bound.
            roles: [DramaFixtures.Role("wife", renders: false)],
            effects: [$"fact('scene-beat', {{code: '{id}'}}, channel: 'Public')"]);
    // ── helpers ───────────────────────────────────────────────────────────────────────────────────────────────────
    private static RecentBeat[] SoloBeats(int beats)
    {
        var recent = new RecentBeat[beats];
        for (var index = 0; index < beats; index++)
        {
            recent[index] = new RecentBeat("wife.solo-probe", SceneThread.Social, ["wife"]);
        }

        return recent;
    }

    // ── B10: a stated intention is due on the next beat ─────────────────────────────────────────────────────

    /// <summary>
    /// B10 (2026-11-28, session 4b579265): beat 8 ended with Becky saying she would choose - but after she had pushed him - and
    /// beat 9 never bound Ken, never staged the push, and returned her to the other men. While a live `intention` fact names a
    /// person, a beat that binds them is preferred over one that does not.
    /// </summary>
    [Fact]
    public void StatedIntention_PrefersTheBeatThatBindsThePersonItNames()
    {
        var outcome = Select(
            [
                Storylet("ladder.probe", tags: ["ladder", "agenda:intimacy"], roles: ["wife", "other"]),
                Storylet("facilitate.probe", tags: ["content:facilitate", "agenda:couple-time"], roles: ["wife", "husband"]),
            ],
            Recent(1, SceneThread.Social),
            intentionTarget: Husband);

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("facilitate.probe", chosen.Storylet.Id);
        Assert.Contains(
            StoryletSelector.IntentionFailure,
            Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "ladder.probe").Failed);
    }

    [Fact]
    public void StatedIntention_KeepsTheOnlyBeatThereIs()
    {
        // Nothing available binds the person the intention names: the night plays on rather than dying with DRAMA-SEL-001.
        var outcome = Select(
            [Storylet("ladder.probe", tags: ["ladder", "agenda:intimacy"], roles: ["wife", "other"])],
            Recent(1, SceneThread.Social),
            intentionTarget: Husband);

        Assert.IsType<SelectionResult>(outcome.Result);
    }

    [Fact]
    public void NoLiveIntention_ChangesNothing()
    {
        var outcome = Select(
            [
                Storylet("ladder.probe", tags: ["ladder", "agenda:intimacy"], roles: ["wife", "other"]),
                Storylet("facilitate.probe", tags: ["content:facilitate", "agenda:couple-time"], roles: ["wife", "husband"]),
            ],
            Recent(1, SceneThread.Social));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.NotNull(chosen.Storylet.Id);
    }

    // ── D-048's second half: the same beat does not come round twice in a row ─────────────────────────────────

    /// <summary>
    /// Night <c>11b1053a</c> (2026-11-28) played <c>husband.confront</c> five times and <c>ambient.more-guests</c> four times
    /// in 43 beats, alternating so the consecutive-family cap never fired. The night reads as a loop of two scenes. A storylet
    /// chosen inside the window is now refused by name while anything else is available.
    /// </summary>
    [Fact]
    public void Repeat_RefusesABeatChosenInsideTheWindow_WhileAnotherIsAvailable()
    {
        var outcome = Select(
            [
                Storylet("husband.confront", tags: ["agenda:confront"], roles: ["wife", "husband"]),
                Storylet("facilitate.probe", tags: ["content:facilitate", "agenda:couple-time"], roles: ["wife", "husband"]),
            ],
            RecentWith("husband.confront", "wife.sits", "husband.confront"));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.NotEqual("husband.confront", chosen.Storylet.Id);
        Assert.Contains(
            StoryletSelector.RepeatFailure,
            Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "husband.confront").Failed);
    }

    [Fact]
    public void Repeat_KeepsTheBeat_WhenItIsTheOnlyThingTheNightCouldPlay()
    {
        var outcome = Select(
            [Storylet("husband.confront", tags: ["agenda:confront"], roles: ["wife", "husband"])],
            RecentWith("husband.confront"));

        Assert.IsType<SelectionResult>(outcome.Result);
    }

    [Fact]
    public void Repeat_WindowExpires()
    {
        // Chosen seven beats ago: outside the six-beat window, so it is playable again.
        var outcome = Select(
            [
                Storylet("husband.confront", tags: ["agenda:confront"], roles: ["wife", "husband"]),
                Storylet("facilitate.probe", tags: ["content:facilitate", "agenda:couple-time"], roles: ["wife", "husband"]),
            ],
            RecentWith("husband.confront", "facilitate.probe", "wife.sits", "ambient.rain", "bg.host", "om.claim", "ladder.1a"));

        Assert.IsType<SelectionResult>(outcome.Result);
        Assert.DoesNotContain(
            StoryletSelector.RepeatFailure,
            Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "husband.confront").Failed);
    }

    private static RecentBeat[] RecentWith(params string[] storyletIds)
    {
        var recent = new RecentBeat[storyletIds.Length];
        for (var index = 0; index < storyletIds.Length; index++)
        {
            // The filler KIND is Escalation so the alternation cap never fires inside these proofs: the rule under test is
            // recency, and a kind collision would refuse a candidate for the wrong reason.
            recent[index] = new RecentBeat(storyletIds[index], SceneThread.Escalation, ["wife", "other"]);
        }

        return recent;
    }

    private static RecentBeat[] Recent(int beats, string kind)
    {
        var recent = new RecentBeat[beats];
        for (var index = 0; index < beats; index++)
        {
            recent[index] = new RecentBeat("beat." + index, kind, ["wife", "other"]);
        }

        return recent;
    }

    private static StoryletEntry Storylet(string id, IReadOnlyList<string> tags, IReadOnlyList<string> roles)
    {
        var roles_ = new List<StoryletRole>(roles.Count);
        for (var index = 0; index < roles.Count; index++)
        {
            roles_.Add(DramaFixtures.Role(roles[index], order: index));
        }

        return DramaFixtures.MakeStorylet(
            id,
            initiatorRole: roles[0],
            preconditions: "true",
            interest: "10",
            tags: tags,
            roles: roles_,
            location: DramaFixtures.LivingRoom);
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<RecentBeat> recent,
        IReadOnlyList<AgentRuntime>? agents = null,
        string? intentionTarget = null)
    {
        var cast = agents ?? Agents();
        var state = DramaFixtures.State(agents: cast);
        if (intentionTarget is not null)
        {
            // B10: a live intention committed on the immediately previous step (step 2 sees step 1).
            state = DramaFixtures.State(
                agents: cast,
                facts:
                [
                    DramaFixtures.MakeFact(
                        "test:intention",
                        StoryletSelector.IntentionFactType,
                        clockMinute: 10,
                        args:
                        [
                            ("a", (object)Wife),
                            ("b", (object)intentionTarget),
                            ("what", (object)"she said she would push him first"),
                        ]),
                ]);
        }

        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(cast, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            cast,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            2,
            11L,
            0,
            0,
            DramaFixtures.Locations(),
            SceneSelectionContext.None,
            null,
            null,
            null,
            null,
            null,
            recent));
    }

    private static IReadOnlyList<AgentRuntime> Agents(AgentControl husbandControl = AgentControl.Engine) =>
    [
        DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.LivingRoom),
        DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom),
        DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom, control: husbandControl),
    ];
}
