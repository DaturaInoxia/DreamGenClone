using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §2-§7): the additive content, pinned at the gates and the facts the
/// selector reads. The family is additive only — every entry is an ordinary candidate under the ordinary rules — so these
/// tests prove the wiring, not a pipeline:
/// <list type="bullet">
/// <item>the direct moves and her invitations gate on the PAIR's crossing (`crossed`), never on a phase;</item>
/// <item>the return's composure/read/reveal are state-driven (presence + attentiveness, his voyeurism vs his
/// humiliation) and the reveal records `knownToWife`;</item>
/// <item>the watcher family requires the SECRET knowledge and is not offered once the stance is `confronts`;</item>
/// <item>the catch writes `mutual-pretense`, which is what opens the pretence display;</item>
/// <item>the scenario's cheating line is the STORY: the handjob rationalisation reads the granular contact plus a line it
/// does not reach.</item>
/// </list>
/// </summary>
public sealed class CrossingContentTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void EveryPostCrossingBeat_ExistsAndValidates()
    {
        foreach (var id in new[]
                 {
                     "om.assumes",
                     "om.asks-again",
                     "om.hovers",
                     "wife.invites",
                     "wife.meet-me",
                     "wife.waiting",
                     "wife.declines",
                     "wife.guilty",
                     "wife.composes",
                     "husband.reads",
                     "husband.keeps-it-secret",
                     "husband.reveals",
                     "husband.covers",
                     "husband.listens",
                     "wife.catches-him",
                     "wife.performs-for-him",
                     "after.justifies.only-a-handjob",
                 })
        {
            Assert.NotNull(Load(id));
        }
    }

    [Fact]
    public void TheDirectMovesAndHerInvitations_GateOnThePairsCrossing()
    {
        foreach (var id in new[] { "om.assumes", "om.asks-again", "om.hovers", "wife.invites", "wife.waiting" })
        {
            var beat = Load(id);
            Assert.Contains("fact('crossed'", beat.Preconditions, StringComparison.Ordinal);
        }

        var assumes = Load("om.assumes");
        Assert.False(Eligible(assumes, View(crossed: false)), "no crossing: he does not assume");
        Assert.True(Eligible(assumes, View(crossed: true)), "crossed: the direct move is offered");
    }

    [Fact]
    public void HerInvitationChain_IsTheDisplayAndTheArrangement()
    {
        // The display as invitation: the fact om.touch answers, written by her own beat.
        Assert.Contains(Load("wife.invites").Effects, effect => effect.Contains("fact('displayed'", StringComparison.Ordinal));

        // The whisper sets the meeting; she can only be waiting once it is set.
        Assert.Contains(
            Load("wife.meet-me").Checks.Single().Outcomes.Single(outcome => outcome.Id == "lands").Effects,
            effect => effect.Contains("fact('secret-meeting'", StringComparison.Ordinal));
        Assert.Contains("fact('secret-meeting'", Load("wife.waiting").Preconditions, StringComparison.Ordinal);

        // The decline is a decision recorded as an aftermath, not a refusal of a staged act.
        Assert.Contains(Load("wife.declines").Effects, effect => effect.Contains("kind: 'declined'", StringComparison.Ordinal));
        Assert.DoesNotContain(Load("wife.declines").Effects, effect => effect.Contains("advance-refused", StringComparison.Ordinal));
    }

    [Fact]
    public void TheRevealAndTheSecret_AreHisState_NotAPlayerChoice()
    {
        var secret = Load("husband.keeps-it-secret");
        Assert.Contains("disposition.voyeurism", secret.Preconditions, StringComparison.Ordinal);
        Assert.Contains(secret.Effects, effect => effect.Contains("stance: 'knows-and-ignores'", StringComparison.Ordinal) && effect.Contains("knownToWife: 'false'", StringComparison.Ordinal));

        var reveal = Load("husband.reveals");
        Assert.Contains("disposition.humiliation", reveal.Preconditions, StringComparison.Ordinal);
        Assert.Contains(reveal.Effects, effect => effect.Contains("stance: 'confronts'", StringComparison.Ordinal) && effect.Contains("knownToWife: 'true'", StringComparison.Ordinal));
        Assert.Contains(reveal.Effects, effect => effect.Contains("fact('told'", StringComparison.Ordinal));

        // Both require a knowledge fact the watcher wrote, and both are one-shot on the stance they set.
        foreach (var beat in new[] { secret, reveal })
        {
            Assert.Contains("fact('hides-knows'", beat.Preconditions, StringComparison.Ordinal);
            Assert.Contains("not exists(fact('husband-stance'", beat.Preconditions, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheWatcherFamily_RequiresTheSecretKnowledge_AndStopsWhenHeHasRevealed()
    {
        foreach (var id in new[] { "husband.covers", "husband.listens", "wife.catches-him" })
        {
            var beat = Load(id);
            Assert.Contains("fact('hides-knows'", beat.Preconditions, StringComparison.Ordinal);
            Assert.Contains("not exists(fact('husband-stance'", beat.Preconditions, StringComparison.Ordinal);
            Assert.Contains("stance: 'confronts'", beat.Preconditions, StringComparison.Ordinal);
        }

        // The cover and the listen write the facts the return reads; neither can run after the reveal.
        var covers = Load("husband.covers");
        Assert.Contains(covers.Effects, effect => effect.Contains("fact('excuse-cover'", StringComparison.Ordinal));
        Assert.Contains("excuse-cover", Load("wife.composes").Checks.Single().Propensity, StringComparison.Ordinal);

        var listens = Load("husband.listens");
        Assert.Contains(listens.Effects, effect => effect.Contains("fact('overheard'", StringComparison.Ordinal));
        Assert.Contains("overheard", Load("husband.reads").Checks.Single().Propensity, StringComparison.Ordinal);

        Revealed(View(crossed: true)); // the three internal assertions are the proof
    }

    [Fact]
    public void TheCatch_RequiresAnActiveEncounterAndAHiddenWatcher()
    {
        var hiddenDuringEncounter = View(crossed: true);
        hiddenDuringEncounter.AddFact("hides-knows", Args(("a", Husband), ("b", Wife)), 1200);
        hiddenDuringEncounter.AddFact("concealed", Args(("agent", Husband), ("cover", "dark")), 1200);
        hiddenDuringEncounter.AddFact("scene-open", Args(("a", Wife), ("b", Other)), 1200);
        Assert.True(
            Eligible(Load("wife.catches-him"), hiddenDuringEncounter),
            "the catch fires during an active encounter with the husband hidden");

        var noEncounter = View(crossed: true);
        noEncounter.AddFact("hides-knows", Args(("a", Husband), ("b", Wife)), 1200);
        noEncounter.AddFact("concealed", Args(("agent", Husband), ("cover", "dark")), 1200);
        Assert.False(Eligible(Load("wife.catches-him"), noEncounter), "no active scene: the catch must not fire");

        var notHidden = View(crossed: true);
        notHidden.AddFact("hides-knows", Args(("a", Husband), ("b", Wife)), 1200);
        notHidden.AddFact("scene-open", Args(("a", Wife), ("b", Other)), 1200);
        Assert.False(Eligible(Load("wife.catches-him"), notHidden), "the husband must be hidden/watching");
    }

    [Fact]
    public void TheCatch_IsTheKnowledgeRegister_AndOpensThePretence()
    {
        var catches = Load("wife.catches-him");
        Assert.Contains("fact('hides-knows'", catches.Preconditions, StringComparison.Ordinal);
        Assert.Contains(
            catches.Checks.Single().Outcomes.Single(outcome => outcome.Id == "lands").Effects,
            effect => effect.Contains("fact('mutual-pretense'", StringComparison.Ordinal));

        var performs = Load("wife.performs-for-him");
        Assert.Contains("fact('mutual-pretense'", performs.Preconditions, StringComparison.Ordinal);
        Assert.Contains(performs.Effects, effect => effect.Contains("fact('displayed'", StringComparison.Ordinal));
        Assert.Contains(performs.Effects, effect => effect.Contains("fact('watched'", StringComparison.Ordinal));

        // Not before she has caught him.
        Assert.False(PerformsEligible(mutual: false), "no catch: the pretence display is not offered");
        Assert.True(PerformsEligible(mutual: true), "caught: the pretence display is offered");
    }

    [Fact]
    public void TheHandjobRationalisation_ReadsTheContactAndALineItDoesNotReach()
    {
        var justifies = Load("after.justifies.only-a-handjob");
        Assert.Contains("fact('sexual-contact', {a: wife, what: 'manual'}", justifies.Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('cheating-line', {what: 'penetrative'}", justifies.Preconditions, StringComparison.Ordinal);
        Assert.Contains(
            justifies.Contract.MustInclude,
            clause => clause.Contains("only a handjob", StringComparison.OrdinalIgnoreCase));

        // The line is the story, never a gate on an act: no act beat reads it, and the rationalisation is the only reader.
        foreach (var entry in Storylets())
        {
            if (string.Equals(entry.Key, "after.justifies.only-a-handjob", StringComparison.Ordinal))
            {
                continue;
            }

            Assert.DoesNotContain("fact('cheating-line'", entry.Value.Preconditions, StringComparison.Ordinal);
        }
    }

    // ── evaluation ────────────────────────────────────────────────────────────────────────────────────────────────

    private static bool Eligible(Storylet beat, FakeCelState view)
        => CelEvaluator.Evaluate(CelParser.Parse(beat.Preconditions), view, Bindings()) is bool value && value;

    private static FakeCelState View(bool crossed)
    {
        var view = new FakeCelState();
        view.SetPresence(Wife, "living-room");
        view.SetPresence(Other, "living-room");
        view.SetPresence(Husband, "living-room");
        view.SetLocationPrivacy(Wife, 40m);
        view.SetAgentDimension(Other, "disposition.assertiveness", 60m);
        view.SetAgentDimension(Other, "affect.arousal", 50m);
        view.SetAgentDimension(Other, "sex.sexualConfidence", 50m);
        view.SetAgentDimension(Wife, "affect.arousal", 60m);
        view.SetAgentDimension(Wife, "affect.thrill", 50m);
        view.SetAgentDimension(Wife, "disposition.receptivity", 50m);
        view.SetAgentDimension(Wife, "disposition.conscience", 40m);
        view.SetAgentDimension(Wife, "disposition.boundaryFirmness", 40m);
        view.SetAgentDimension(Wife, "disposition.exhibitionism", 50m);
        view.SetAgentDimension(Wife, "disposition.perceptiveness", 60m);
        view.SetAgentDimension(Husband, "disposition.attentiveness", 60m);
        view.SetAgentDimension(Husband, "disposition.perceptiveness", 60m);
        view.SetAgentDimension(Husband, "disposition.voyeurism", 60m);
        view.SetAgentDimension(Husband, "disposition.humiliation", 60m);
        view.SetAgentDimension(Husband, "affect.tension", 40m);
        view.SetDyadDimension(Wife, Other, "attraction", 60m);
        view.SetDyadDimension(Wife, Other, "concealment", 40m);
        view.SetDyadDimension(Wife, Other, "opportunity", 50m);
        if (crossed)
        {
            view.AddFact("crossed", Args(("a", Wife), ("b", Other)), 1200);
            view.AddFact("sexual-contact", Args(("a", Wife), ("b", Other), ("what", "manual")), 1200);
        }

        return view;
    }

    /// <summary>The pair has caught him: the secret knowledge plus the pretence fact the catch writes.</summary>
    private static bool Revealed(FakeCelState view)
    {
        view.AddFact("hides-knows", Args(("a", Husband), ("b", Wife)), 1200);
        view.AddFact("husband-stance", Args(("a", Husband), ("b", Wife), ("stance", "confronts")), 1200);

        // The watcher family's gate says "not after a confrontation": every one of the three must be ineligible.
        foreach (var id in new[] { "husband.covers", "husband.listens", "wife.catches-him" })
        {
            Assert.False(Eligible(Load(id), view), id + " must not be offered after the reveal");
        }

        return true;
    }

    private static bool PerformsEligible(bool mutual)
    {
        var view = View(crossed: true);
        if (mutual)
        {
            view.AddFact("mutual-pretense", Args(("a", Husband), ("b", Wife)), 1200);
        }

        if (!mutual)
        {
            // Without the catch the beat is refused by its own gate (the pair is otherwise eligible).
            Assert.DoesNotContain("mutual-pretense", view.AllFacts().Select(fact => fact.FactTypeId));
        }

        return Eligible(Load("wife.performs-for-him"), view);
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] pairs)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            args[key] = value;
        }

        return args;
    }

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static SortedDictionary<string, Storylet> Storylets()
    {
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        var dir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        foreach (var file in Directory.EnumerateFiles(dir, "*.md", SearchOption.TopDirectoryOnly))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            storylets[entry.EntryId] = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        }

        return storylets;
    }
}
