using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// D-500 (2026-12-19): the writer-facing BELIEFS renderer. It prints natural language naming the cast, suppresses the
/// presence propositions LOCATION already owns, never prints the state-table fields, and fails by name for an unknown
/// proposition type instead of dumping its key.
/// </summary>
public sealed class BeliefWriterTests
{
    [Fact]
    public void SeenAndPresentPresenceBeliefs_AreSuppressed_BecauseLocationOwnsThatSurface()
    {
        var view = View(
            new BeliefView("seen(observer=becky,target=ken,loc=living-room)", true, 1m, 2, "ken", string.Empty, "f-seen"),
            new BeliefView("present(a=ken)", true, 0.7m, 2, null, string.Empty, null));

        Assert.Equal(string.Empty, BeliefWriter.Render(view));
    }

    /// <summary>
    /// D-621 R2-07: a witness-response miss that records its origin room renders the location context, so the husband's
    /// prompt states where the moment he missed happened.
    /// </summary>
    [Fact]
    public void AWitnessMissWithLocation_RendersTheRoomContext()
    {
        var fact = new Fact(
            "f-witness-miss",
            "witness-response",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "ken",
                ["b"] = "becky",
                ["c"] = "dean",
                ["what"] = "om.flirt",
                ["perception"] = "misses",
                ["knowledge"] = "miss",
                ["response"] = "misses",
                ["missReason"] = "attention-elsewhere",
                ["sourceKind"] = "public-surface",
                ["loc"] = DramaFixtures.LivingRoom,
            },
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            300,
            2,
            false,
            null,
            null);
        var view = ViewFor("ken", DramaRoles.Husband, "Ken", [new ViewFactSegment(fact)]);

        var text = BeliefWriter.Render(view);

        Assert.Equal(
            "You were present but did not notice a moment between Becky and Dean during om flirt, at living-room; do not invent having seen or heard it.",
            text);
    }

    [Fact]
    public void NaturalBeliefs_NameThePeople_AndCarryNoPropositionSyntax()
    {
        var view = View(
            new BeliefView("told(a=dean,b=becky)", true, 0.7m, 2, null, string.Empty, null),
            new BeliefView("asked(a=ken,b=becky)", true, 0.7m, 2, null, string.Empty, null),
            new BeliefView("suspected(a=becky,b=ken)", true, 0.7m, 2, null, string.Empty, null),
            new BeliefView("discovered(a=becky,b=dean)", true, 0.9m, 2, "dean", string.Empty, null),
            new BeliefView("hides-knows(a=becky,b=ken)", true, 0.7m, 2, "ken", "he knows and shows nothing", null));

        var text = BeliefWriter.Render(view);

        Assert.Contains("You believe that Dean told you the truth about what was hidden.", text, StringComparison.Ordinal);
        Assert.Contains("You believe that Ken pressed you for an answer that matters.", text, StringComparison.Ordinal);
        Assert.Contains("You believe that you suspect Ken is hiding something.", text, StringComparison.Ordinal);
        Assert.Contains("You believe that you know something Ken is hiding and are concealing it.", text, StringComparison.Ordinal);
        // D-506: the generic "learned what X was hiding" sentence is suppressed; the belief adds no concrete knowledge.
        Assert.DoesNotContain("learned what", text, StringComparison.Ordinal);
        Assert.DoesNotContain("told(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("a=", text, StringComparison.Ordinal);
        Assert.DoesNotContain("b=", text, StringComparison.Ordinal);
        Assert.DoesNotContain("dean", text, StringComparison.Ordinal);
        Assert.DoesNotContain("becky", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ken", text, StringComparison.Ordinal);
    }

    [Fact]
    public void DiscoveredBelief_IsSuppressedByTheNamedSet_AndDoesNotEraseOtherBeliefs()
    {
        Assert.Contains("discovered", BeliefWriter.SuppressedFactTypes);
        var view = View(
            new BeliefView("discovered(a=becky,b=dean)", true, 0.9m, 2, "dean", string.Empty, null),
            new BeliefView("told(a=dean,b=becky)", true, 0.7m, 2, null, string.Empty, null));

        var text = BeliefWriter.Render(view);

        Assert.DoesNotContain("learned what", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Becky was hiding", text, StringComparison.Ordinal);
        Assert.Contains("You believe that Dean told you the truth about what was hidden.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void DiscoveredBeliefWithConcreteEvidence_RendersCleanly_AndPresentAtPrefixStaysSuppressed()
    {
        var view = View(
            new BeliefView("discovered(a=becky,b=dean)", true, 0.9m, 2, "dean", "he knows and shows nothing", "f-1", "a note in his jacket pocket"),
            new BeliefView("present-at:living-room", true, 1m, 2, "ken", string.Empty, "f-2", "Living room"));

        var text = BeliefWriter.Render(view);

        Assert.Equal("You believe that you discovered about Dean: a note in his jacket pocket.", text);
        Assert.DoesNotContain("present-at:", text, StringComparison.Ordinal);
        Assert.DoesNotContain("he knows and shows nothing", text, StringComparison.Ordinal);
        Assert.DoesNotContain("f-1", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ABelievedFalse_IsANaturalNegative_NotEqualsFalse()
    {
        var view = View(new BeliefView("asked(a=dean,b=becky)", false, 0.7m, 2, null, string.Empty, null));

        var text = BeliefWriter.Render(view);

        Assert.Equal("You no longer believe that Dean pressed you for an answer that matters.", text);
        Assert.DoesNotContain("= false", text, StringComparison.Ordinal);
        Assert.DoesNotContain("false", text, StringComparison.Ordinal);
        Assert.DoesNotContain("= true", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfidenceLevelPretenceAndSourceFactId_AreNeverPrinted()
    {
        var view = View(new BeliefView(
            "told(a=dean,b=becky)",
            true,
            0.9m,
            2,
            "dean",
            "he knows and shows nothing",
            "f-source-fact"));

        var text = BeliefWriter.Render(view);

        Assert.DoesNotContain("0.9", text, StringComparison.Ordinal);
        Assert.DoesNotContain("confidence", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("level", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pretence", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("he knows and shows nothing", text, StringComparison.Ordinal);
        Assert.DoesNotContain("f-source-fact", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownPropositionType_FailsWithCfg002_InsteadOfPrintingTheRawKey()
    {
        var view = View(new BeliefView("mystery(a=becky,b=dean)", true, 0.7m, 2, null, string.Empty, null));

        var error = Assert.Throws<DramaConfigurationException>(() => BeliefWriter.Render(view));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("mystery", error.Message, StringComparison.Ordinal);
        Assert.Contains("no writer-language template", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMalformedPropositionKey_FailsWithCfg002()
    {
        var view = View(new BeliefView("not-a-proposition", true, 0.7m, 2, null, string.Empty, null));

        var error = Assert.Throws<DramaConfigurationException>(() => BeliefWriter.Render(view));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("not in 'factType(args)' form", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnresolvableAgentArgument_FailsWithCfg002_InsteadOfLeakingAnInternalId()
    {
        var view = View(new BeliefView("told(a=ghost-agent,b=becky)", true, 0.7m, 2, null, string.Empty, null));

        var error = Assert.Throws<DramaConfigurationException>(() => BeliefWriter.Render(view));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("ghost-agent", error.Message, StringComparison.Ordinal);
        Assert.Contains("not in the view's cast names", error.Message, StringComparison.Ordinal);
    }

    private static ActorView View(params BeliefView[] beliefs)
        => ViewFor("becky", DramaRoles.Wife, "Becky", [], beliefs);

    private static ActorView ViewFor(
        string agentId,
        string role,
        string displayName,
        IReadOnlyList<ViewSegment> history,
        params BeliefView[] beliefs)
    {
        var frame = new ActorFrame(
            agentId,
            role,
            displayName,
            "character." + agentId,
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            [],
            [],
            [],
            [],
            [],
            []);
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["becky"] = "Becky",
            ["dean"] = "Dean",
            ["ken"] = "Ken",
        };
        return new ActorView(
            agentId,
            AgentControl.Engine,
            frame,
            DramaFixtures.LivingRoom,
            [],
            history,
            beliefs,
            names,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            DramaFixtures.Setup(),
            8,
            []);
    }
}
