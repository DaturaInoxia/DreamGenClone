using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The display acts (Slice 1, 2026-12-15): Exhibitionism's focus beats and the <c>displayed</c> fact. Each act is a
/// VISUAL display aimed at the OTHER MAN; the husband is optional on sixteen rows and required only by the three
/// knowledge rows. The display no longer encodes universal blindness or a storylet <c>watched</c> effect: the display
/// witness seam owns his perception/response. Deniability climbs through committed facts (plain -> deniable ->
/// unmistakable), never through a phase.
/// </summary>
public sealed class DisplayContentTests
{
    private static readonly string[] Acts =
    [
        "display.bend",
        "display.bend.daring",
        "display.bend.unaware",
        "display.down-blouse",
        "display.flash.ass",
        "display.flash.pussy",
        "display.flash.tits",
        "display.kneel",
        "display.kneel.daring",
        "display.kneel.unaware",
        "display.knows-she-does-not",
        "display.pretends",
        "display.reach-up",
        "display.self-touch",
        "display.unaware",
        "display.upskirt",
        "display.upskirt.daring",
        "display.upskirt.showpussy",
        "display.upskirt.unaware",
    ];

    [Fact]
    public void EveryDisplayAct_IsPresent_WithTheExhibitionTag()
    {
        var storylets = Storylets();
        Assert.Equal(Acts.Length, storylets.Count);

        foreach (var act in Acts)
        {
            var payload = storylets[act];
            Assert.Contains("theme:exhibitionism", payload.Tags);
            Assert.Contains("content:display", payload.Tags);
            Assert.Contains("display:witness", payload.Tags);
            Assert.Equal("wife", payload.Initiator.Role);
            Assert.DoesNotContain("content:theme", payload.Tags);
            Assert.Empty(payload.Checks);
        }
    }

    [Fact]
    public void OnlyTheThreeKnowledgeRowsBindTheHusband_TheOtherSixteenAreLegalWithoutHim()
    {
        var knowledge = new HashSet<string>(StringComparer.Ordinal)
        {
            "display.unaware",
            "display.pretends",
            "display.knows-she-does-not",
        };

        foreach (var act in Acts)
        {
            var payload = Storylets()[act];
            var hasHusband = payload.Roles.Any(role => role.Name == "husband");
            if (knowledge.Contains(act))
            {
                Assert.True(hasHusband, act + " must bind the husband for its knowledge premise");
                Assert.Contains("present(husband)", payload.Preconditions, StringComparison.Ordinal);
            }
            else
            {
                Assert.False(hasHusband, act + " must work without the husband");
                Assert.DoesNotContain("present(husband)", payload.Preconditions, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void EveryDisplayAct_WritesTheDisplayedFact_OnThePrivateChannel_WithWhatDeniabilityAndAim()
    {
        foreach (var act in Acts)
        {
            var payload = Storylets()[act];
            var effect = Assert.Single(payload.Effects, candidate => candidate.Contains("fact('displayed'", StringComparison.Ordinal));

            Assert.Contains("what: '" + act["display.".Length..] + "'", effect, StringComparison.Ordinal);
            Assert.Contains("deniability: '", effect, StringComparison.Ordinal);
            Assert.Contains("aim: '", effect, StringComparison.Ordinal);
            // Private is the channel that names exactly the wife and the other man; the husband is not a perceiver.
            Assert.Contains("channel: 'Private'", effect, StringComparison.Ordinal);
            Assert.Contains("a: wife", effect, StringComparison.Ordinal);
            Assert.Contains("b: other", effect, StringComparison.Ordinal);

            // Visual only: the act carries no touch fact and the contract forbids physical contact.
            Assert.DoesNotContain(payload.Effects, candidate => candidate.Contains("forbidden-touch", StringComparison.Ordinal));
            Assert.DoesNotContain(payload.Checks, check => check.Outcomes.Any(outcome =>
                outcome.Effects.Any(candidate => candidate.Contains("touch", StringComparison.OrdinalIgnoreCase))));
            Assert.Contains(
                payload.Contract.MustNot,
                clause => clause.Contains("physical contact", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Deniability_IsAStateChain_NotAPhase()
    {
        var storylets = Storylets();

        Assert.Equal("plain", Deniability(storylets["display.kneel"]));
        Assert.Equal("plain", Deniability(storylets["display.reach-up"]));
        Assert.Equal("deniable", Deniability(storylets["display.down-blouse"]));
        Assert.Equal("deniable", Deniability(storylets["display.bend"]));
        Assert.Equal("deniable", Deniability(storylets["display.upskirt"]));
        Assert.Equal("deniable", Deniability(storylets["display.flash.ass"]));
        Assert.Equal("deniable", Deniability(storylets["display.unaware"]));
        Assert.Equal("deniable", Deniability(storylets["display.pretends"]));
        Assert.Equal("deniable", Deniability(storylets["display.knows-she-does-not"]));
        Assert.Equal("unmistakable", Deniability(storylets["display.flash.tits"]));
        Assert.Equal("unmistakable", Deniability(storylets["display.flash.pussy"]));
        Assert.Equal("unmistakable", Deniability(storylets["display.upskirt.showpussy"]));
        Assert.Equal("unmistakable", Deniability(storylets["display.self-touch"]));

        // A deniable act requires a committed PLAIN display; an unmistakable act requires a committed DENIABLE one.
        foreach (var act in new[] { "display.down-blouse", "display.bend", "display.upskirt", "display.flash.ass" })
        {
            Assert.Contains(
                "deniability: 'plain'",
                storylets[act].Preconditions,
                StringComparison.Ordinal);
        }

        foreach (var act in new[] { "display.flash.tits", "display.flash.pussy", "display.upskirt.showpussy", "display.self-touch" })
        {
            Assert.Contains(
                "deniability: 'deniable'",
                storylets[act].Preconditions,
                StringComparison.Ordinal);
        }

        // D-621 Slice 5: unaware/knows-she-does-not still enter on a plain display; pretends now opens on a resolved
        // witness/knowledge state instead of a prior plain display.
        foreach (var act in new[] { "display.unaware", "display.knows-she-does-not" })
        {
            Assert.Contains("deniability: 'plain'", storylets[act].Preconditions, StringComparison.Ordinal);
        }

        Assert.Contains("display-response", storylets["display.pretends"].Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("deniability: 'plain'", storylets["display.pretends"].Preconditions, StringComparison.Ordinal);

        // A plain act has no earlier-display requirement: it is the chain's entry.
        Assert.DoesNotContain("deniability: '", storylets["display.kneel"].Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("deniability: '", storylets["display.reach-up"].Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheThreeKnowledgeVariants_AreExpressibleWithoutTheOldWatchedChannel()
    {
        var storylets = Storylets();

        // (i) unaware: the tag forces the witness miss; D-621 removed the static attentiveness ceiling.
        var unaware = storylets["display.unaware"];
        Assert.DoesNotContain("attentiveness", unaware.Preconditions, StringComparison.Ordinal);
        Assert.Contains("display:knowledge-unaware", unaware.Tags);
        Assert.DoesNotContain(unaware.Effects, effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
        Assert.Contains(unaware.Contract.MustNot, clause => clause.Contains("the husband seeing the display", StringComparison.Ordinal));

        // (ii) pretends: hinges on hides-knows or an attentive husband; the witness seam writes hides-knows on a
        // pretence response, not a storylet watched/covert effect.
        var pretends = storylets["display.pretends"];
        Assert.Contains("exists(fact('hides-knows', {a: husband, b: wife}))", pretends.Preconditions, StringComparison.Ordinal);
        Assert.Contains("display:knowledge-pretends", pretends.Tags);
        Assert.DoesNotContain(pretends.Effects, effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
        Assert.Contains(pretends.Contract.MustNot, clause => clause.Contains("giving any sign", StringComparison.Ordinal));
        Assert.Empty(pretends.Contract.CovertActions);

        // (iii) knows-she-does-not: hinges on the coupling fact, and the prose must not tell her.
        var coupling = storylets["display.knows-she-does-not"];
        Assert.Contains(
            "exists(fact('knows-she-does-not', {a: husband, b: wife}))",
            coupling.Preconditions,
            StringComparison.Ordinal);
        Assert.Contains("display:knowledge-knows-she-does-not", coupling.Tags);
        Assert.DoesNotContain(coupling.Effects, effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
        Assert.Contains(coupling.Contract.MustNot, clause => clause.Contains("tells her he is watching", StringComparison.Ordinal));
        Assert.Contains(coupling.Contract.MustNot, clause => clause.Contains("her behaving as though she knows", StringComparison.Ordinal));
        Assert.Empty(coupling.Contract.CovertActions);
    }

    /// <summary>
    /// D-515 (2026-12-20, session 9d5555aa step 8): the current display gating makes the display the wife's offer to the
    /// OTHER man; the husband is the witness/risk, and only the three knowledge rows keep him as a premise. The old
    /// display.pretends contract still targeted "the room" and its stop refused the other man's brief answer, so a scene
    /// that let the party thin out (or ended on his answer) failed even when the display landed on the other man.
    /// </summary>
    [Fact]
    public void ThePretendsDisplay_TargetsTheOtherMan_AndAllowsHisBriefAnswer()
    {
        var pretends = Storylets()["display.pretends"];

        // The latest gating: the knowledge row keeps the husband as its premise and uses the witness seam, with the
        // pretends mode as its own knowledge tag (sees / knows / pretends).
        Assert.Contains("present(husband)", pretends.Preconditions, StringComparison.Ordinal);
        Assert.Contains("display:knowledge-pretends", pretends.Tags);
        Assert.Contains("display:witness", pretends.Tags);

        // The display is aimed at the other man. The room is not its target and the room's presence is not the gate; the
        // husband's watching is the witness seam's decision (his own position), not a demand that the room stays full.
        Assert.Contains(pretends.Contract.MustInclude, clause =>
            clause.StartsWith("She displays for the other man;", StringComparison.Ordinal));
        Assert.DoesNotContain(pretends.Contract.MustInclude, clause =>
            clause.Contains("for the room", StringComparison.Ordinal));
        Assert.Contains(pretends.Contract.MustInclude, clause =>
            clause.Contains("anyone else in the room sees only the surface", StringComparison.Ordinal));

        // The husband is the premise and the witness: the latest gating keeps a principal in the staged place, so he
        // stays in the room to see it and gives no sign.
        Assert.Contains("present(husband)", pretends.Preconditions, StringComparison.Ordinal);
        Assert.Contains(pretends.Contract.MustNot, clause =>
            clause.Contains("the husband leaving the room", StringComparison.Ordinal));

        // D-449/D-502: the beat may close on the other man's brief answer; nothing further follows it.
        Assert.Contains("the beat may close on his brief answer", pretends.Contract.StopCondition, StringComparison.Ordinal);
        Assert.Contains("nothing further follows in this beat", pretends.Contract.StopCondition, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryDisplayAct_IsPromotedByTheExhibitionismBundle_AndReadsHisState()
    {
        var storylets = Storylets();
        foreach (var act in Acts)
        {
            var payload = storylets[act];
            // The interest rises with her exhibitionism tendency and with the other man able to see her (his arousal and
            // attention), and the cover/privacy reading is the physical half.
            Assert.Contains("agent(wife).disposition.exhibitionism", payload.Interest, StringComparison.Ordinal);
            Assert.Contains("agent(other).affect.arousal", payload.Interest, StringComparison.Ordinal);
            Assert.Contains("dyad(wife, other).concealment", payload.Interest, StringComparison.Ordinal);
            // THE DISPLAY IS THE WIFE'S SEDUCTION OF THE OTHER MAN. The manifest now marks every row for the witness
            // seam; no row keeps the old husband-blindness sightline. Only the three knowledge rows require him.
            Assert.Contains("display:witness", payload.Tags);
            Assert.DoesNotContain("(not sees(husband, wife) or hidden(wife))", payload.Preconditions, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// EROTIC-ARC PHASE 3 (2026-12-02): the three pivot displays' registers are ALTERNATIVES for the same moment, not a
    /// ladder. Each pivot's base and its two register rows share the act's deniability stage and the whole pivot's
    /// one-shot guards — the base refuses the registers' committed <c>displayed</c> facts and each register refuses the
    /// base's and its sibling's — so at most one of the three can fire in a night. The registers are the same act, done
    /// for a different reason: `unaware` (she did not register what she was showing) and `daring` (she showed it to be
    /// seen).
    /// </summary>
    [Fact]
    public void TheThreePivotDisplays_HaveOpposedRegistersThatAreAlternativesForTheSameMoment()
    {
        var storylets = Storylets();

        foreach (var (pivot, stage) in new[]
                 {
                     ("display.kneel", "plain"),
                     ("display.bend", "deniable"),
                     ("display.upskirt", "deniable"),
                 })
        {
            var members = new[] { pivot, pivot + ".unaware", pivot + ".daring" };

            foreach (var id in members)
            {
                Assert.True(storylets.ContainsKey(id), $"no display register row '{id}'.");
                // Same act, same chain stage: the register is HOW, never a different rung.
                Assert.Equal(stage, Deniability(storylets[id]));

                var preconditions = storylets[id].Preconditions;
                foreach (var sibling in members)
                {
                    Assert.Contains(
                        $"not exists(fact('displayed', {{a: wife, b: other, what: '{sibling["display.".Length..]}'}}))",
                        preconditions,
                        StringComparison.Ordinal);
                }
            }

            // The contract names the register, so the page shows the reason and not only the act.
            Assert.Contains("The register is unaware: ", string.Join(" ", storylets[pivot + ".unaware"].Contract.MustInclude), StringComparison.Ordinal);
            Assert.Contains("The register is daring: ", string.Join(" ", storylets[pivot + ".daring"].Contract.MustInclude), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheDisplayedFactType_IsInThePack_WithTheFiveArgs()
    {
        var entries = LoadPack();
        var fact = Assert.Single(entries, entry =>
            entry.Kind == CatalogKinds.FactType && entry.EntryId == "displayed");
        var payload = Assert.IsType<FactType>(fact.Payload);

        Assert.Equal(
            new[] { "a", "b", "what", "deniability", "aim" },
            payload.Args.Select(arg => arg.Name).ToArray());
    }

    /// <summary>
    /// B6 (2026-11-28, session 4b579265): `display.kneel` was the one act of twelve with no concrete reveal - it said only "close
    /// enough to be looked at". A display has to name ONE thing that is revealed plus the innocent reading of the same movement,
    /// or the writer invents both.
    /// </summary>
    [Fact]
    public void Kneel_CarriesAConcreteRevealAndAnInnocentReading()
    {
        var kneel = Assert.Single(
            Storylets().Values,
            payload => payload.Contract.MustInclude.Any(
                clause => clause.Contains("could have been only the way she knelt", StringComparison.Ordinal)));

        var clause = Assert.Single(kneel.Contract.MustInclude);
        Assert.Contains("neckline", clause, StringComparison.Ordinal);
        Assert.Contains("aimed at him", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("close enough to be looked at", clause, StringComparison.Ordinal);
    }

    /// <summary>
    /// The upskirt pivot's daring register must name what he actually sees, not "between her legs". The operator's
    /// 2026-12-04 note on the entry: "is she wearing underwear? what do they look like? ... it needs to register more
    /// explicit that it is coming out." The page has to show the skirt staying up, the panties, her eyes on him and his
    /// stare - the four things the vague clause left the writer to invent.
    /// </summary>
    [Fact]
    public void UpskirtDaring_NamesTheUnderwearTheHeldLookAndTheSkirtStayingUp()
    {
        var clause = Assert.Single(Storylets()["display.upskirt.daring"].Contract.MustInclude);

        Assert.Contains("panties", clause, StringComparison.Ordinal);
        Assert.Contains("lace", clause, StringComparison.Ordinal);
        Assert.Contains("does not pull the hem back down", clause, StringComparison.Ordinal);
        Assert.Contains("holds his eyes", clause, StringComparison.Ordinal);
        Assert.Contains("his gaze drops", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("see between her legs", clause, StringComparison.Ordinal);
    }

    /// <summary>
    /// Operator correction, 2026-12-04: the first rung is the bare thigh, not the panties. `.unaware` is the least
    /// exposing row; the base is the first panty flash.
    /// </summary>
    [Fact]
    public void UpskirtUnaware_IsTheThighRung_AndShowsNoPanties()
    {
        var clause = Assert.Single(Storylets()["display.upskirt.unaware"].Contract.MustInclude);

        Assert.Contains("bare inside of her thigh", clause, StringComparison.Ordinal);
        Assert.Contains("No panties are shown", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("flash of her panties", clause, StringComparison.Ordinal);
    }

    /// <summary>
    /// The upskirt chain's fourth rung (operator ruling 2026-12-04: the chain is
    /// `upskirt.unaware > upskirt > upskirt.daring > upskirt.showpussy`). It is unmistakable: bare pussy, she may have
    /// taken the panties off before the beat, held long enough to be seen, and he knows it is on purpose.
    /// </summary>
    [Fact]
    public void UpskirtShowPussy_IsTheChainsFourthRung_AndNamesTheRemovedPanties()
    {
        var clause = Assert.Single(Storylets()["display.upskirt.showpussy"].Contract.MustInclude);

        Assert.Contains("bare pussy", clause, StringComparison.Ordinal);
        Assert.Contains("taken her panties off", clause, StringComparison.Ordinal);
        Assert.Contains("nothing under the skirt", clause, StringComparison.Ordinal);
        Assert.Contains("knows it is on purpose", clause, StringComparison.Ordinal);
        Assert.Contains("no accident", clause, StringComparison.Ordinal);

        // Operator ruling 2026-12-25: the bare flash is the offer, allowed in front of the party. The four explicit rows
        // lost the display_safe_audience gate; the explicit-nudity tag and the display-only exposure separation stay.
        var payload = Storylets()["display.upskirt.showpussy"];
        Assert.Contains("display:explicit-nudity", payload.Tags);
        Assert.DoesNotContain("display_safe_audience", payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("exposureTier", payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("publicContact", payload.Preconditions, StringComparison.Ordinal);
    }

    /// <summary>
    /// Operator ruling 2026-12-25: "Do Flash = the bare offer, allowed in front of the party. Remove display_safe_audience."
    /// The four explicit rows (the three bare flashes and the bare-pussy upskirt rung) no longer carry the audience
    /// gate, so the visible party guests do not block them; the explicit tag and the pair/place clauses stay.
    /// </summary>
    [Fact]
    public void ExplicitDisplays_AreAllowedInFrontOfTheParty_AndCarryNoAudienceGate()
    {
        var storylets = Storylets();
        foreach (var id in new[]
                 {
                     "display.flash.ass", "display.flash.pussy", "display.flash.tits", "display.upskirt.showpussy",
                 })
        {
            var payload = storylets[id];
            Assert.Contains("display:explicit-nudity", payload.Tags);
            Assert.DoesNotContain("display_safe_audience", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains("together(wife, other)", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains("present(wife)", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains("present(other)", payload.Preconditions, StringComparison.Ordinal);
        }

        // The non-explicit rows never carried it and still do not.
        foreach (var id in new[] { "display.bend", "display.bend.daring", "display.kneel", "display.upskirt" })
        {
            Assert.DoesNotContain("display_safe_audience", storylets[id].Preconditions, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The chain's mechanics (operator ruling 2026-12-04: the first three stay alternatives, the bare-pussy top is the
    /// NEXT rung). `showpussy` reads one of the three committed panty facts; once it fires, the panty rows close; and the
    /// two bare-pussy acts (upskirt route vs direct flash) are alternatives at the unmistakable rung.
    /// </summary>
    [Fact]
    public void UpskirtShowPussy_RequiresAPantyRung_AndClosesThePantyRowsOnceItFires()
    {
        var storylets = Storylets();
        var show = storylets["display.upskirt.showpussy"].Preconditions;

        foreach (var panty in new[] { "upskirt", "upskirt.unaware", "upskirt.daring" })
        {
            Assert.Contains($"what: '{panty}'", show, StringComparison.Ordinal);
        }

        Assert.Contains(
            "not exists(fact('displayed', {a: wife, b: other, what: 'flash.pussy'}))",
            show,
            StringComparison.Ordinal);

        foreach (var panty in new[] { "display.upskirt", "display.upskirt.unaware", "display.upskirt.daring" })
        {
            Assert.Contains(
                "not exists(fact('displayed', {a: wife, b: other, what: 'upskirt.showpussy'}))",
                storylets[panty].Preconditions,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "not exists(fact('displayed', {a: wife, b: other, what: 'upskirt.showpussy'}))",
            storylets["display.flash.pussy"].Preconditions,
            StringComparison.Ordinal);
    }

    private static string Deniability(Storylet payload)
    {
        var effect = Assert.Single(payload.Effects, candidate => candidate.Contains("fact('displayed'", StringComparison.Ordinal));
        var marker = "deniability: '";
        var start = effect.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        return effect[start..effect.IndexOf('\'', start)];
    }

    private static SortedDictionary<string, Storylet> Storylets()
    {
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var entry in LoadPack())
        {
            if (entry.Kind == CatalogKinds.Storylet && entry.Payload is Storylet payload && entry.EntryId.StartsWith("display.", StringComparison.Ordinal))
            {
                storylets[entry.EntryId] = payload;
            }
        }

        return storylets;
    }

    private static IReadOnlyList<CatalogEntryPayload> LoadPack()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
