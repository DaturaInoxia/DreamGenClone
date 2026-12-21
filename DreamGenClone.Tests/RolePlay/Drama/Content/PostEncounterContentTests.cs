using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-466 (2026-12-19): the content half of the post-encounter/re-entry first slice, revised by the operator's scope
/// corrections. The realization is a generic, stat-dependent exit that does NOT arm the wife-reawakening end-game mode;
/// the world window is generic (scenario world/ambient/timetable content, no forced card table); the next approach uses
/// the existing PostCrossing/exhibitionism/stag/display/direct content with the wife's existing non-mode stats.
/// </summary>
public sealed class PostEncounterContentTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void TheRealization_IsAGenericStatDependentExit_ThatDoesNotArmTheMode()
    {
        var realization = LoadStorylet("wife.realizes");
        Assert.Contains("content:realization", realization.Payload.Tags, StringComparer.Ordinal);
        Assert.Contains("agenda:aftermath", realization.Payload.Tags, StringComparer.Ordinal);
        Assert.Equal("wife", realization.Payload.Initiator.Role);
        Assert.Empty(realization.Payload.Checks);
        Assert.DoesNotContain(realization.Payload.Roles, role => string.Equals(role.Name, "other", StringComparison.Ordinal));
        Assert.DoesNotContain(realization.Payload.Roles, role => string.Equals(role.Name, "husband", StringComparison.Ordinal));
        Assert.DoesNotContain("b: other", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("returned-composed", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("noticed", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("crossed", realization.Payload.Preconditions, StringComparison.Ordinal);

        // The window is generic world/ambient/timetable content; no card table, game room or table is required.
        Assert.DoesNotContain("at-table", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("game-room", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("cards", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("scene-beat", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("gathered", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("joined-activity", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("game-played", realization.Payload.Preconditions, StringComparison.Ordinal);
        // D-482: the got-away gate is per return, not per session. The first window's realization must not close a
        // later encounter's window, and the world beat it reads must be after the latest return.
        Assert.Contains(
            "beats_since(fact('got-away', {a: wife}), none: 9999) >= beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)",
            realization.Payload.Preconditions,
            StringComparison.Ordinal);
        Assert.DoesNotContain("not exists(fact('got-away', {a: wife}))", realization.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains(
            "beats_since(fact('scene-beat', {}), none: 9999) < beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)",
            realization.Payload.Preconditions,
            StringComparison.Ordinal);
        Assert.Contains(
            "beats_since(fact('thread-start', {kind: 'social'}), none: 9999) < beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)",
            realization.Payload.Preconditions,
            StringComparison.Ordinal);

        // The realization writes ONLY the exit. It does not buff her stats or arm the end-game mode; the four example
        // thoughts are not hard-coded - the model writes the thought from her state at the beat.
        Assert.Single(realization.Payload.Effects);
        Assert.StartsWith("fact('got-away'", realization.Payload.Effects[0], StringComparison.Ordinal);
        Assert.Contains("shaped by her own state", realization.Payload.Contract.MustInclude[0], StringComparison.Ordinal);
        Assert.Contains("a fixed script", realization.Payload.Contract.MustNot[0], StringComparison.Ordinal);

        var exit = LoadFactType("got-away");
        Assert.Equal(["a", "what"], exit.Args.Select(arg => arg.Name));
        Assert.All(exit.Args, arg => Assert.True(arg.Required));

        // Observation only: she is 58.77 arousal against the 60 floor (the 1.23 shortfall); the mode is NOT armed here.
        Assert.False(SituationModes.WifeReawakening(58.77m, 59m, 24.06m, landedRungs: 2));
        Assert.Equal(1.23m, SituationModes.ArousalFloor - 58.77m);
        Assert.DoesNotContain(realization.Payload.Effects, effect => effect.Contains("affect.arousal", StringComparison.Ordinal));
        Assert.DoesNotContain(realization.Payload.Effects, effect => effect.Contains("need.sexual", StringComparison.Ordinal));

        // The first-slice difference uses the existing non-mode stats plus PostCrossing, exhibitionism/stag and the
        // direct/invitation/display content. The wife can initiate through those without the awakening acts.
        var invites = LoadStorylet("wife.invites");
        Assert.Equal("wife", invites.Payload.Initiator.Role);
        Assert.Contains("crossed", invites.Payload.Preconditions, StringComparison.Ordinal);

        var meetMe = LoadStorylet("wife.meet-me");
        Assert.Equal("wife", meetMe.Payload.Initiator.Role);
        Assert.Contains("crossed", meetMe.Payload.Preconditions, StringComparison.Ordinal);

        var direct = LoadStorylet("om.assumes");
        Assert.Equal("other", direct.Payload.Initiator.Role);
        Assert.Contains("together(other, wife)", direct.Payload.Preconditions, StringComparison.Ordinal);

        var display = LoadStorylet("display.reach-up");
        Assert.Contains("content:display", display.Payload.Tags, StringComparer.Ordinal);
        Assert.Contains("exhibitionism", display.Payload.Preconditions, StringComparison.Ordinal);

        var initiates = LoadStorylet("awaken.initiates");
        Assert.Equal("wife", initiates.Payload.Initiator.Role);
        Assert.Contains("agent(wife).need.sexual >= 55", initiates.Payload.Preconditions, StringComparison.Ordinal);
        // The realization does not raise need.sexual; the awakening acts stay for the later mode pass.
    }

    [Fact]
    public void TheComposure_DoesNotRepeatAfterTheHusbandNotices()
    {
        var composes = LoadStorylet("wife.composes");
        Assert.DoesNotContain("crossed", composes.Payload.Preconditions, StringComparison.Ordinal);
        // D-482: the composure and the notice are scoped to the RETURN they follow. A notice from an earlier encounter
        // must not block the next encounter's composure; a notice inside this window still does.
        Assert.Contains(
            "beats_since(fact('noticed', {a: husband, b: wife}), none: 9999) >= beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)",
            composes.Payload.Preconditions,
            StringComparison.Ordinal);
        Assert.DoesNotContain("not exists(fact('noticed', {a: husband, b: wife}))", composes.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains(
            "beats_since(fact('returned-composed', {a: wife}), none: 9999) >= beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)",
            composes.Payload.Preconditions,
            StringComparison.Ordinal);
        Assert.Contains(
            "fact('returned-composed', {a: wife, b: husband, what: 'composed'}",
            composes.Payload.Checks.Single().Outcomes.Single(outcome => outcome.Id == "lands").Effects.Aggregate(string.Empty, (all, effect) => all + effect),
            StringComparison.Ordinal);
        Assert.Contains(
            "fact('noticed', {a: husband, b: wife}",
            composes.Payload.Checks.Single().Outcomes.Single(outcome => outcome.Id == "falls-flat").Effects.Aggregate(string.Empty, (all, effect) => all + effect),
            StringComparison.Ordinal);
    }

    [Fact]
    public void ThePostEncounterGates_ArePerReturn_SoASecondEncounterGetsItsOwnWindow()
    {
        // D-482: run 5 d1b959b3. Encounter 1: open 4, finish 10, resolve 11, return 13, compose 14, world 15/16,
        // got-away 17. Encounter 2: finish 27, resolve 28. The old session-wide one-shots blocked the second return
        // (`not exists(aftermath return)`), the second compose (`not exists(returned-composed)`), the second
        // realization (`not exists(got-away)`), and the husband's earlier noticed blocked the compose forever.
        var state = new FakeCelState { StepIndex = 29 };
        state.AddAgent(Wife);
        state.AddAgent(Other);
        state.AddAgent(Husband);
        state.SetPresence(Wife, "living-room");
        state.SetPresence(Other, "living-room");
        state.SetPresence(Husband, "living-room");
        state.AddFactAtStep("scene-open", A(("a", Wife), ("b", Other), ("scene", 1m)), 100, 4);
        state.AddFactAtStep("finish", A(("a", Other), ("b", Wife), ("place", "In Mouth Swallow"), ("scene", 1m)), 130, 10);
        state.AddFactAtStep("scene-close", A(("a", Wife), ("b", Other), ("scene", 1m)), 130, 10);
        state.AddFactAtStep("finish-resolved", A(("a", Wife), ("b", Other), ("how", "swallow")), 139, 11);
        state.AddFactAtStep("aftermath", A(("a", Wife), ("kind", "return")), 149, 13);
        state.AddFactAtStep("returned-composed", A(("a", Wife), ("b", Husband), ("what", "composed")), 154, 14);
        state.AddFactAtStep("scene-beat", A(("code", "world.movement.wife-garden")), 159, 15);
        state.AddFactAtStep("got-away", A(("a", Wife), ("what", "she got away with it")), 184, 17);
        state.AddFactAtStep("noticed", A(("a", Husband), ("b", Wife)), 222, 22);
        state.AddFactAtStep("scene-open", A(("a", Wife), ("b", Other), ("scene", 3m)), 239, 23);
        state.AddFactAtStep("finish", A(("a", Other), ("b", Wife), ("place", "On Tits"), ("scene", 3m)), 301, 27);
        state.AddFactAtStep("scene-close", A(("a", Wife), ("b", Other), ("scene", 3m)), 301, 27);
        state.AddFactAtStep("finish-resolved", A(("a", Wife), ("b", Other), ("how", "leave")), 312, 28);

        // D-482: the return and resolve families carried 99-step storylet cooldowns, session-wide one-shots that blocked
        // a later encounter's return or its same-landing resolve. The per-finish/per-return gates scope them now, so
        // the cooldowns must not block the next encounter.
        Assert.True(LoadStorylet("finishresolve.return").Payload.Cooldown.Steps <= 1);
        foreach (var resolveId in new[]
        {
            "finishresolve.body.clean",
            "finishresolve.body.leave",
            "finishresolve.facial.eat",
            "finishresolve.facial.feed",
            "finishresolve.facial.wipe",
            "finishresolve.ground.leave",
            "finishresolve.hand.wipe",
            "finishresolve.mouth.show",
            "finishresolve.mouth.swallow",
            "finishresolve.pussy.clean",
            "finishresolve.pussy.hold",
            "finishresolve.pussy.leak",
        })
        {
            Assert.True(LoadStorylet(resolveId).Payload.Cooldown.Steps <= 1, resolveId + " cooldown blocks the next resolve");
        }

        // Head 29: the second finish is resolved and no return has followed it yet. The first window's facts must not
        // block the second return.
        Assert.True(Holds("finishresolve.return", state));
        Assert.False(Holds("wife.composes", state));
        Assert.False(Holds("wife.realizes", state));

        // Head 30: the second return landed at 29. A fresh window opens: compose is eligible despite the old
        // returned-composed (14) and the husband's earlier noticed (22); there is no world beat after the return yet.
        state.AddFactAtStep("aftermath", A(("a", Wife), ("kind", "return")), 320, 29);
        state.StepIndex = 30;
        Assert.False(Holds("finishresolve.return", state));
        Assert.True(Holds("wife.composes", state));
        Assert.False(Holds("wife.realizes", state));

        // The compose is once per return.
        state.AddFactAtStep("returned-composed", A(("a", Wife), ("b", Husband), ("what", "composed")), 330, 30);
        state.StepIndex = 31;
        Assert.False(Holds("wife.composes", state));
        Assert.False(Holds("wife.realizes", state));

        // The first world beat after the return opens the realization's content gate (the engine phase still requires
        // the second distinct beat, D-478); the first window's got-away does not block this window.
        state.AddFactAtStep("scene-beat", A(("code", "world.movement.wife-garden")), 340, 31);
        state.StepIndex = 32;
        Assert.True(Holds("wife.realizes", state));

        // Window 2 closes at its got-away. A third finished encounter gets a third window: the second window's
        // returned-composed (30), got-away (32) and a notice at 32 are history, not the new window's exit.
        state.AddFactAtStep("got-away", A(("a", Wife), ("what", "she got away with it")), 350, 32);
        state.AddFactAtStep("noticed", A(("a", Husband), ("b", Wife)), 350, 32);
        state.AddFactAtStep("scene-open", A(("a", Wife), ("b", Other), ("scene", 4m)), 360, 33);
        state.AddFactAtStep("finish", A(("a", Other), ("b", Wife), ("place", "On Tits"), ("scene", 4m)), 370, 34);
        state.AddFactAtStep("scene-close", A(("a", Wife), ("b", Other), ("scene", 4m)), 370, 34);
        state.AddFactAtStep("finish-resolved", A(("a", Wife), ("b", Other), ("how", "leave")), 380, 35);
        state.AddFactAtStep("aftermath", A(("a", Wife), ("kind", "return")), 390, 36);
        state.StepIndex = 37;
        Assert.True(Holds("wife.composes", state));
        Assert.False(Holds("finishresolve.return", state));
        Assert.False(Holds("wife.realizes", state));

        // A notice inside this window still blocks the composure.
        state.AddFactAtStep("noticed", A(("a", Husband), ("b", Wife)), 400, 37);
        state.StepIndex = 38;
        Assert.False(Holds("wife.composes", state));
    }

    [Fact]
    public void TheWorldWindow_IsGeneric_AndDoesNotRequireACardTable()
    {
        foreach (var id in new[]
        {
            "ambient.light-and-hour",
            "ambient.weather-turn",
            "world.guest-arrives",
            "world.guest-departs",
            "world.background-conversation",
            "world.background-activity",
            "world.regular-life-message",
            "world.interruption-noise",
        })
        {
            var entry = LoadStorylet(id);
            Assert.True(SceneThread.IsWorldBeat(entry.Payload), id + " must be a world/ambient beat");
            Assert.True(entry.Payload.Initiator.World, id + " must be world-initiated");
            Assert.True(
                entry.Payload.Tags.Contains("content:world", StringComparer.Ordinal)
                || entry.Payload.Tags.Contains("content:ambient", StringComparer.Ordinal),
                id + " must be in the world/ambient family");
            Assert.Contains(
                "fact('scene-beat'",
                entry.Payload.Effects.Aggregate(string.Empty, (all, effect) => all + effect),
                StringComparison.Ordinal);
            var text = string.Join(" ", entry.Payload.Contract.MustInclude);
            Assert.DoesNotContain("game-room", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("card table", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("card-table", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("cards", text, StringComparison.OrdinalIgnoreCase);
        }

        // The Party remains ordinary content: the optional cards activity is still there, and no forced card-table
        // activity was added to the scenario. The engine's post-encounter window does not require either.
        var setup = LoadPartySetup();
        var activities = Assert.IsAssignableFrom<IReadOnlyList<ActivityArena>>(setup.Activities);
        Assert.DoesNotContain(activities, activity => activity.Id == "a-card-table");
        var cards = activities.Single(activity => activity.Id == "cards");
        Assert.Contains("husband", cards.ExpectedRoles);
        Assert.Contains("other", cards.ExpectedRoles);
        Assert.Contains("guests", cards.ExpectedRoles);

        // The realization's world window is the generic one, not the card table/table.
        Assert.Contains("scene-beat", LoadStorylet("wife.realizes").Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("at-table", LoadStorylet("wife.realizes").Payload.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRealization_ResolvesTheConceal_AndTheExistingDirectContentReopensTheApproach()
    {
        var realization = LoadStorylet("wife.realizes");
        var display = LoadStorylet("display.reach-up");
        var wifeInvite = LoadStorylet("wife.invites");
        var wifeMeetMe = LoadStorylet("wife.meet-me");
        var direct = LoadStorylet("om.assumes");

        Assert.Equal(SceneThread.Social, SceneThread.KindOf(realization));
        Assert.Equal(SceneThread.Exposure, SceneThread.KindOf(display));
        Assert.Equal(SceneThread.Exposure, SceneThread.KindOf(wifeInvite));
        Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(wifeMeetMe));
        Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(direct));
        Assert.Contains(SceneThread.Conceal, SceneThread.Resolves(SceneThread.Social));
        Assert.Contains(SceneThread.Social, SceneThread.Resolves(SceneThread.Escalation));

        // D-188 stays intact: the display does not interrupt a social thread; the next approach's direct/invitation
        // (Escalation) resolves the Social thread the realization started. The display is the offer once that thread
        // is over (or under the live exhibitionism theme).
        Assert.False(SceneThread.CanInterrupt(SceneThread.Exposure, SceneThread.Social));
        Assert.True(SceneThread.CanInterrupt(SceneThread.Escalation, SceneThread.Social));

        var liveConceal = new SceneThreadState(
            new LiveSceneThread(SceneThread.Conceal, 1, Wife, Other, Husband, 1, SceneThread.MinBeats),
            null);
        var afterRealization = SceneThread.Effects(liveConceal, realization, Bindings(), []);
        Assert.Equal(2, afterRealization.Count);
        Assert.Contains("fact('thread-resolve'", afterRealization[0], StringComparison.Ordinal);
        Assert.Contains("kind: 'conceal'", afterRealization[0], StringComparison.Ordinal);
        Assert.Contains("fact('thread-start'", afterRealization[1], StringComparison.Ordinal);
        Assert.Contains("kind: 'social'", afterRealization[1], StringComparison.Ordinal);

        var liveSocial = new SceneThreadState(
            new LiveSceneThread(SceneThread.Social, 1, Wife, Other, Husband, 1, SceneThread.MinBeats),
            null);
        var afterDirect = SceneThread.Effects(liveSocial, direct, Bindings(), []);
        Assert.Contains("fact('thread-resolve'", afterDirect[0], StringComparison.Ordinal);
        Assert.Contains("kind: 'social'", afterDirect[0], StringComparison.Ordinal);
        Assert.Contains("fact('thread-start'", afterDirect[1], StringComparison.Ordinal);
        Assert.Contains("kind: 'escalation'", afterDirect[1], StringComparison.Ordinal);

        var afterInvitation = SceneThread.Effects(liveSocial, wifeMeetMe, Bindings(), []);
        Assert.Contains("fact('thread-resolve'", afterInvitation[0], StringComparison.Ordinal);
        Assert.Contains("kind: 'social'", afterInvitation[0], StringComparison.Ordinal);
        Assert.Contains("fact('thread-start'", afterInvitation[1], StringComparison.Ordinal);
        Assert.Contains("kind: 'escalation'", afterInvitation[1], StringComparison.Ordinal);

        // The display re-enters as its own Exposure thread once the regular-life Social thread is over.
        var afterDisplay = SceneThread.Effects(SceneThreadState.None, display, Bindings(), []);
        Assert.Single(afterDisplay);
        Assert.Contains("fact('thread-start'", afterDisplay[0], StringComparison.Ordinal);
        Assert.Contains("kind: 'exposure'", afterDisplay[0], StringComparison.Ordinal);
    }

    [Fact]
    public void TheWifeHusbandProbe_IsThePostEncounterCoupleBeat_AndIsGatedPerReturnWindow()
    {
        var probe = LoadStorylet("world.movement.wife-husband-probe");
        Assert.Contains("content:world", probe.Payload.Tags, StringComparer.Ordinal);
        Assert.Equal(2, probe.Payload.Roles.Count);
        Assert.Contains(probe.Payload.Roles, role => role.Name == "wife");
        Assert.Contains(probe.Payload.Roles, role => role.Name == "husband");
        Assert.DoesNotContain(probe.Payload.Roles, role => role.Name == "other");
        Assert.Contains(probe.Payload.Effects, effect => effect.Contains("move_to('wife', 'husband')", StringComparison.Ordinal));
        Assert.Contains(probe.Payload.Effects, effect => effect.Contains("fact('scene-beat'", StringComparison.Ordinal));
        Assert.DoesNotContain(probe.Payload.Effects, effect => effect.Contains("got-away", StringComparison.Ordinal));
        Assert.DoesNotContain(probe.Payload.Effects, effect => effect.Contains("noticed", StringComparison.Ordinal));
        Assert.Empty(probe.Payload.Checks);

        Assert.Contains(
            "beats_since(fact('got-away', {a: wife}), none: 9999) >= beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)",
            probe.Payload.Preconditions,
            StringComparison.Ordinal);
        Assert.Contains(
            "beats_since(fact('scene-open', {}), none: 9999) >= beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)",
            probe.Payload.Preconditions,
            StringComparison.Ordinal);
        Assert.Contains(
            "beats_since(fact('scene-beat', {code: 'world.movement.wife-husband-probe'}), none: 9999) >= beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)",
            probe.Payload.Preconditions,
            StringComparison.Ordinal);

        Assert.Contains(probe.Payload.Contract.MustInclude, clause => clause.Contains("trying to read him", StringComparison.Ordinal));
        Assert.Contains(probe.Payload.Contract.MustInclude, clause => clause.Contains("does not let on", StringComparison.Ordinal));
        Assert.Contains(probe.Payload.Contract.MustNot, clause => clause.Contains("the other man", StringComparison.Ordinal));
        Assert.Contains(probe.Payload.Contract.MustNot, clause => clause.Contains("her learning for certain", StringComparison.Ordinal));

        // The post-encounter allow-list refuses the solo wife air beat and admits the couple probe. The same garden
        // beat remains an ordinary pre-encounter world beat (the phase test covers that side).
        Assert.False(EncounterPhasePolicy.ServesInPostEncounter(LoadStorylet("world.movement.wife-garden")));
        Assert.True(EncounterPhasePolicy.ServesInPostEncounter(probe));

        var state = new FakeCelState { StepIndex = 14 };
        state.AddAgent(Wife);
        state.AddAgent(Other);
        state.AddAgent(Husband);
        state.SetPresence(Wife, "living-room");
        state.SetPresence(Other, "garden");
        state.SetPresence(Husband, "living-room");
        state.AddFactAtStep("aftermath", A(("a", Wife), ("kind", "return")), 130, 13);
        Assert.True(Holds("world.movement.wife-husband-probe", state));

        // Closed by the realization; a later return opens a fresh window (D-482).
        state.AddFactAtStep("got-away", A(("a", Wife), ("what", "she got away with it")), 150, 15);
        state.StepIndex = 16;
        Assert.False(Holds("world.movement.wife-husband-probe", state));
        state.AddFactAtStep("aftermath", A(("a", Wife), ("kind", "return")), 170, 17);
        state.StepIndex = 18;
        Assert.True(Holds("world.movement.wife-husband-probe", state));

        // A new scene after the return is not the post-encounter window.
        state.AddFactAtStep("scene-open", A(("a", Wife), ("b", Other), ("scene", 4m)), 180, 18);
        state.StepIndex = 19;
        Assert.False(Holds("world.movement.wife-husband-probe", state));
    }

    private static bool Holds(string storyletId, FakeCelState state)
    {
        var storylet = LoadStorylet(storyletId);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };
        return CelEvaluator.Evaluate(CelParser.Parse(storylet.Payload.Preconditions), state, bindings) is true;
    }

    private static SortedDictionary<string, object> A(params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return values;
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, payload);
    }

    private static FactType LoadFactType(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<FactType>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static ScenarioSetup LoadPartySetup()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(),
            "content",
            "drama",
            "ScenarioSetup",
            "a3f6e87d-a6b0-4161-9888-efec7db35039.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<ScenarioSetup>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static SortedDictionary<string, string> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };
}
