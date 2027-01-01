using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE COMPOSED MATRIX (2026-12-08, after the sprint's regression). The unit suites prove each component; they cannot
/// see a plan where two components contradict each other. These compose the real pack payloads and assert the
/// invariants that the night failures violated: a display's husband is background, a clothed grind stages standing with
/// the cloth on, a her-grind stages over him, the party-end frame is late, and a check-bearing beat does not put the
/// subject's instruction on the other role's page.
/// </summary>
public sealed class ComposedPromptMatrixTests
{
    /// <summary>
    /// Slice 1 (2026-12-15): the display's husband side is the witness seam, not a storylet check and not the old
    /// authored blindness. The kneel pivot and the other optional rows carry no husband role or blindness clause; the
    /// three knowledge rows keep him only for their explicit premise.
    /// </summary>
    [Fact]
    public void TheDisplayRows_UseTheWitnessSeam_NotTheOldKneelCheck()
    {
        foreach (var id in new[] { "display.kneel", "display.kneel.unaware", "display.kneel.daring", "display.reach-up" })
        {
            var storylet = Load(id);
            Assert.DoesNotContain(storylet.Roles, role => role.Name == "husband");
            Assert.DoesNotContain(
                storylet.Contract.MustNot,
                clause => clause.Contains("the husband seeing the display", StringComparison.Ordinal));
            Assert.Empty(storylet.Checks);
            Assert.Contains("display:witness", storylet.Tags);
        }

        // The three knowledge rows keep the husband as the premise, and still leave the response to the seam.
        foreach (var id in new[] { "display.unaware", "display.pretends", "display.knows-she-does-not" })
        {
            var storylet = Load(id);
            Assert.Contains(storylet.Roles, role => role.Name == "husband");
            Assert.Empty(storylet.Checks);
        }
    }

    [Fact]
    public void TheClothedGrind_StagesStandingWithTheClothOn()
    {
        var storylet = Load("act.grind.through-cloth");
        var staging = ActStaging.Select(
            storylet,
            ["floor", "wall", "seat"],
            "partial",
            registerKind: null,
            entryId: "act.grind.through-cloth");

        Assert.NotNull(staging);
        Assert.Equal("Standing", staging!.Position);
        Assert.Equal("cloth", staging.Exposure);
        var clause = ActStaging.Clause(staging);
        Assert.Contains("The cloth stays between them", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("bed", clause, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheHerGrind_StagesHerOverHim()
    {
        var storylet = Load("act.grind.her");
        var staging = ActStaging.Select(storylet, ["bed", "floor"], "full", registerKind: null, entryId: "act.grind.her");

        Assert.NotNull(staging);
        Assert.Equal("Cowgirl", staging!.Position);
        Assert.DoesNotContain("back", staging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("naked", storylet.Mechanics!.Body!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheLastGuestFrame_IsLateNight()
    {
        var storylet = Load("frame.window.opens.last-guest");

        Assert.Contains("world.clock.hour >= 22", storylet.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWatchfulBeat_DoesNotPutTheHusbandsInstructionOnTheWife()
    {
        // D-252: the base must-include was the HUSBAND's action ("Keep half an eye on her"), applied to every position -
        // the wife's page carried the husband's instruction. The check's own outcomes carry the instruction now.
        var storylet = Load("husband.watchful");

        Assert.Empty(storylet.Contract.MustInclude);
        var check = Assert.Single(storylet.Checks);
        Assert.Equal("husband", check.SubjectRole);
        Assert.Contains(check.Outcomes, outcome => outcome.Id == "lands");
        Assert.Contains(check.Outcomes, outcome => outcome.Id == "falls-flat");
    }

    [Fact]
    public void TheWatcherBeats_RequireTheHusbandsVoyeurism_SoAnObliviousHusbandCannotHideAndWatch()
    {
        // D-253 (2026-12-08, session 090d789d step 13): the reluctant watcher was eligible for the OBLIVIOUS husband
        // (attentiveness 0-20, perceptiveness 0-20, voyeurism 0-15) because the beat only checked presence and an
        // intimacy-step. A man who would never hide to watch must not be selected to hide and watch.
        var storylet = Load("conceal.watcher.take.reluctant");

        Assert.Contains("agent(husband).disposition.voyeurism >= 20", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("agent(husband).disposition.attentiveness >= 25", storylet.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFacadeChain_SlipAsideWritesTheFact_AndTheComposedReturnReadsIt()
    {
        // D-258 (2026-12-08, operator: "lets fix the facade's actual bug"): the entry is already authored. The
        // slip-aside writes `facade-stepped-aside`, and the composed-return reads it. The two blockers are the theme
        // (the public-facade must be live) and the arrangement (the wife must NOT be together with the husband).
        var slip = Load("publicfacade.slip-aside");
        var composed = Load("publicfacade.composed-return");

        Assert.Contains(slip.Effects, effect => effect.Contains("facade-stepped-aside", StringComparison.Ordinal));
        Assert.Contains("facade-stepped-aside", composed.Preconditions, StringComparison.Ordinal);
        // D-271 (2026-12-09): the theme gate is gone (the labels are shapes) and the arrangement gate is the at-table
        // configuration - co-location is "together" at a party, so the old `not together(wife, husband)` was unsatisfiable.
        Assert.DoesNotContain("theme-ignited", slip.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('at-table'", slip.Preconditions, StringComparison.Ordinal);
        // D-621 Slice 5: the static attentiveness ceiling is gone; the cover/witness state and the observed-knowledge
        // negatives own the row.
        Assert.DoesNotContain("attentiveness", composed.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not hidden(husband)", composed.Preconditions, StringComparison.Ordinal);
    }

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
