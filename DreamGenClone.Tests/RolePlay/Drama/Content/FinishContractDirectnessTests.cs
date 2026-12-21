using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE FINISH CONTRACT IS A SCENE DIRECTION (2026-12-04, operator: "that is not a good prompt for a finish orgasm, it
/// is rambling"). The old contract stacked the quoted register enums, the generic act mechanics and a "lands where the
/// beat's own finishing line says" meta-clause. The finish is now one direct direction: the action, the landing named
/// with its body, the register, her answer and the stop.
/// </summary>
public sealed class FinishContractDirectnessTests
{

    /// <summary>
    /// D-312 (2026-12-10, session 10ce57e1 step 15): the finish clause is written for the MAN'S finish, so a her-finish
    /// move ("His Mouth") demanded "he comes His Mouth" beside the beat's own "she comes" and "one act per beat" - an
    /// unsatisfiable contract that the writer resolved by replaying the previous page's lead-in. Her finish must name HER,
    /// in the move list's own words.
    /// </summary>
    [Theory]
    [InlineData("His Fingers", "on his fingers")]
    [InlineData("Her Own Hand", "on her own hand")]
    [InlineData("His Thigh", "on his thigh")]
    [InlineData("His Mouth", "against his mouth")]
    [InlineData("On His Face", "on his face")]
    [InlineData("Inside Her", "around him, inside her")]
    public void TheHerFinish_NamesHerAsTheFinisher_AndUsesHerMovesOwnWord(string key, string phrase)
    {
        var storylet = Load("finish.her");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            5,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Finish: new FinishChoice(
                new FinishMove(FinishVocabulary.HerListId, key, ["oral"], "nothing", 3, false, "Asks", null, null),
                "oral",
                "ask",
                "Asks",
                "Eager",
                null,
                false,
                false)));

        var clauses = string.Join(" | ", contracts.Positions[0].Contract.MustInclude);

        Assert.Contains($"The finish: she comes {phrase}.", clauses, StringComparison.Ordinal);
        Assert.DoesNotContain("The finish: he comes", clauses, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-312's other half: the man's finish keeps its own clause (and the overridden register) - the fix branches on the
    /// move list, it does not rewrite every finish.
    /// </summary>
    [Theory]
    [InlineData(false, "The finish: he comes across her arse.")]
    [InlineData(true, "The finish: he comes across her arse. He does not ask")]
    public void TheHisFinish_StillSaysHeComes(bool overridden, string expected)
    {
        var storylet = Load("finish.him");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Finish: new FinishChoice(
                new FinishMove(FinishVocabulary.HisListId, "On Ass", ["grinding"], "nothing", 1, false, "Commands", null, null),
                "grinding",
                "will",
                "Commands",
                "Reluctant",
                null,
                false,
                overridden)));

        var clauses = string.Join(" | ", contracts.Positions[0].Contract.MustInclude);

        Assert.Contains(expected, clauses, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("On Hand", "The finish: she keeps using her hand and brings him off")]
    [InlineData("On Ground", "The finish: he comes on the ground.")]
    public void TheManualFinish_HandIsTheHandjobsRelease_AndGroundIsALanding(string place, string expected)
    {
        var storylet = Load("finish.him");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Finish: new FinishChoice(
                new FinishMove(FinishVocabulary.HisListId, place, ["manual"], "nothing", 1, false, "Asks", null, null),
                "manual",
                "will",
                "Asks",
                "Accepting",
                null,
                false,
                false)));

        var clauses = string.Join(" | ", contracts.Positions[0].Contract.MustInclude);

        Assert.Contains(expected, clauses, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-504 (operator, 2026-12-19, session 72718500 step 11): the hand finish is the handjob's release, not a landing
    /// spot. The contract must not say "he comes on her hand" or invite her to ask for it as a target; the storylet's
    /// off-body withdrawal list no longer names her hand.
    /// </summary>
    [Fact]
    public void TheHandFinish_IsTheHandjobsRelease_NotALanding()
    {
        var storylet = Load("finish.him");
        var contracts = ContractBuilder.Build(FinishRequest(storylet, "On Hand", inheritedStaging: null));
        var clauses = string.Join(" | ", contracts.Positions[0].Contract.MustInclude);
        var mustNot = string.Join(" | ", contracts.Positions[0].Contract.MustNot);

        Assert.Contains(ContractBuilder.HandFinishClauseLead, clauses, StringComparison.Ordinal);
        Assert.Contains("there is no landing to ask for", clauses, StringComparison.Ordinal);
        Assert.Contains("She may ask him to let go or not hold back", clauses, StringComparison.Ordinal);
        Assert.Contains("she never names her hand as where he should finish", clauses, StringComparison.Ordinal);
        Assert.DoesNotContain("he comes on her hand", clauses, StringComparison.Ordinal);
        Assert.DoesNotContain("a Facial, her hand, the ground", clauses, StringComparison.Ordinal);
        Assert.Contains(ContractBuilder.HandFinishTargetMustNot, mustNot, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-510 (operator, 2026-12-20, session cfaf5d9f step 10): the generic finish-control example for "Asks" asks
    /// "Tell me where you want it", which is a landing question. The hand finish has no landing to ask for, and she
    /// never names her hand as the target; the control level still shapes how he speaks.
    /// </summary>
    [Fact]
    public void TheHandFinish_ControlAndAskDoNotAskWhereOrNameHerHandAsATarget()
    {
        var storylet = Load("finish.him");
        var contracts = ContractBuilder.Build(FinishRequest(
            storylet,
            "On Hand",
            inheritedStaging: null,
            willingness: "ask",
            control: "Asks",
            finishControlDetail: "Example: \"Is this okay? Tell me where you want it.\" | He asks or checks before "
                + "proceeding; power dynamic is soft and deferential. He asks her where she wants it and does what she says."));
        var clauses = string.Join(" | ", contracts.Positions[0].Contract.MustInclude);
        var mustNot = string.Join(" | ", contracts.Positions[0].Contract.MustNot);

        Assert.Contains("His control at the finish (Asks)", clauses, StringComparison.Ordinal);
        Assert.Contains("whether she wants it, not where it goes", clauses, StringComparison.Ordinal);
        Assert.Contains("she asks him to let go or not hold back", clauses, StringComparison.Ordinal);
        Assert.Contains("She does not ask where he will finish or name her hand as a target", clauses, StringComparison.Ordinal);
        Assert.DoesNotContain("Tell me where you want it", clauses, StringComparison.Ordinal);
        Assert.DoesNotContain("asks her where she wants it", clauses, StringComparison.Ordinal);
        Assert.Contains(ContractBuilder.HandFinishTargetMustNot, mustNot, StringComparison.Ordinal);
    }

    [Fact]
    public void AnInsideFinish_InheritsTheOpenActsStaging_AndAnOffBodyFinishDoesNot()
    {
        // D-413 / session beb2e274 step 11: the legs-up act was followed by a finish whose writer silently reset to lap.
        // The inside landings (Creampie, Inside Her) must continue the open act's position; a landing off her body may
        // need a reposition and is not forced into the open act's staging.
        var storylet = Load("finish.him");
        const string inherited = "on her back, him over her or beside her";

        var inside = ContractBuilder.Build(FinishRequest(storylet, "Creampie", inherited));
        var insideClauses = string.Join(" | ", inside.Positions[0].Contract.MustInclude);
        Assert.Contains("Staged: " + inherited + ".", insideClauses, StringComparison.Ordinal);
        Assert.Contains("Stay in that staging through the finish", insideClauses, StringComparison.Ordinal);

        var offBody = ContractBuilder.Build(FinishRequest(storylet, "On Face", inherited));
        var offBodyClauses = string.Join(" | ", offBody.Positions[0].Contract.MustInclude);
        Assert.DoesNotContain("Staged: " + inherited, offBodyClauses, StringComparison.Ordinal);
        Assert.DoesNotContain("Stay in that staging through the finish", offBodyClauses, StringComparison.Ordinal);
    }

    private static ContractRequest FinishRequest(
        StoryletEntry storylet,
        string moveKey,
        string? inheritedStaging,
        string willingness = "will",
        string control = "Leads",
        string receptivity = "Enthusiastic",
        string? finishControlDetail = null)
        => new(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            5,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Finish: new FinishChoice(
                new FinishMove(FinishVocabulary.HisListId, moveKey, ["penetrative"], "penetration", 3, false, "him", null, null),
                "penetrative",
                willingness,
                control,
                receptivity,
                null,
                false,
                false),
            FinishControlDetail: finishControlDetail,
            OpenActStagingHint: inheritedStaging);

    private static StoryletEntry Load(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var storylet = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, storylet);
    }
}
