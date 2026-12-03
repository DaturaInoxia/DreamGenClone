using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// FINISH-LOCATIONS IS THE FINISH (2026-11-30). The move catalog was designed, authored, validated — and then bypassed by
/// twelve per-act finish beats with a hard-coded place rotation. These tests pin the selector that replaces the rotation:
/// <list type="number">
/// <item>a move is offered only after an act its <c>Acts:</c> field lists;</item>
/// <item>her HARD limit is absolute — no amount of dominance takes it;</item>
/// <item>a submission move needs the dominance line, and then records <c>willingness: 'comply'</c>;</item>
/// <item>her state sets the register: she reads as Tolerating/Reluctant, not Enthusiastic, when he overrode her.</item>
/// </list>
/// </summary>
public sealed class FinishMoveSelectorTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";

    /// <summary>The catalog parses: every move declares its acts and tier, and 16 + 6 rows are read from the pack.</summary>
    [Fact]
    public void TheMoveCatalog_IsRead_FromThePack()
    {
        var his = FinishVocabulary.Parse(ReadVocabulary(FinishVocabulary.HisListId));
        var hers = FinishVocabulary.Parse(ReadVocabulary(FinishVocabulary.HerListId));

        Assert.Equal(16, his.Count);
        Assert.Equal(6, hers.Count);

        var creampie = his.Single(move => move.Key == "Creampie");
        Assert.Contains("penetrative", creampie.Acts);
        Assert.Equal(3, creampie.Tier);
        Assert.False(creampie.Submission);

        var onFace = his.Single(move => move.Key == "On Face");
        Assert.True(onFace.Submission);
        Assert.Equal(30m, FinishMoveSelector.FacialIntensity);
        Assert.Contains("ejaculationIntensity", onFace.Requires);
    }

    /// <summary>A move whose Acts do not list the open act's family is never offered.</summary>
    [Fact]
    public void AMove_IsOfferedOnlyAfterAnActItLists()
    {
        var his = HisMoves();
        var manual = Choose(his, actFamily: "manual");
        var oral = Choose(his, actFamily: "oral");

        Assert.Contains("manual", manual.Move.Acts);
        Assert.Contains("oral", oral.Move.Acts);
        // The mouth moves require an oral act; a handjob can never land in a mouth.
        Assert.NotEqual("In Mouth Swallow", manual.Move.Key);
    }

    /// <summary>A hard limit is absolute: the move is never offered, however dominant he is.</summary>
    [Fact]
    public void AHardLimit_IsNeverOverridden()
    {
        var his = HisMoves();
        var forbidden = new List<Limit> { new("on-face", Hard: true) };

        foreach (var draw in new[] { 0.0, 0.5, 0.99 })
        {
            var request = Request(his, "manual", draw, forbidden, hisAssertiveness: 100m);
            var choice = FinishMoveSelector.Select(request);
            Assert.NotEqual("On Face", choice.Move.Key);
            Assert.NotEqual("Facial Open Mouth", choice.Move.Key);
        }
    }

    /// <summary>A submission move needs the dominance line; below it, only the non-submission moves are offered.</summary>
    [Fact]
    public void SubmissionMoves_NeedTheDominanceLine_AndRecordComply()
    {
        var his = HisMoves();

        var dominant = FinishMoveSelector.Select(Request(his, "manual", 0.0, [], hisAssertiveness: 100m));
        Assert.True(dominant.Overridden);
        Assert.Equal("comply", dominant.Willingness);

        var gentle = FinishMoveSelector.Select(Request(his, "manual", 0.0, [], hisAssertiveness: 0m));
        Assert.False(gentle.Overridden);
        Assert.Equal("will", gentle.Willingness);
        Assert.False(gentle.Move.Submission);
    }

    /// <summary>Her state sets the register: overridden and only moderately aroused reads Tolerating, not Enthusiastic.</summary>
    [Fact]
    public void TheRegister_FollowsHerState()
    {
        var his = HisMoves();

        var overridden = FinishMoveSelector.Select(Request(his, "manual", 0.0, [], hisAssertiveness: 100m, arousal: 55m, thrill: 40m, selfRegard: 45m));
        Assert.Equal("Tolerating", overridden.Receptivity);

        var willing = FinishMoveSelector.Select(Request(his, "manual", 0.0, [], hisAssertiveness: 0m, arousal: 85m));
        Assert.Equal("Enthusiastic", willing.Receptivity);
    }

    /// <summary>A soft limit is a preference: it holds until he can override it.</summary>
    [Fact]
    public void ASoftLimit_Holds_UntilTheOverride()
    {
        var his = HisMoves();
        var soft = new List<Limit> { new("on-ass", Hard: false) };

        var gentle = FinishMoveSelector.Select(Request(his, "manual", 0.0, soft, hisAssertiveness: 0m));
        Assert.NotEqual("On Ass", gentle.Move.Key);

        var dominant = FinishMoveSelector.Select(Request(his, "manual", 0.0, soft, hisAssertiveness: 100m));
        Assert.Equal("comply", dominant.Willingness);
    }

    /// <summary>The act family of a rung, read from the ladder codes.</summary>
    [Fact]
    public void TheActFamily_IsReadFromTheRung()
    {
        Assert.Equal("grinding", FinishMoveSelector.ActFamilyOf("1g"));
        Assert.Equal("grinding", FinishMoveSelector.ActFamilyOf("2e"));
        Assert.Equal("manual", FinishMoveSelector.ActFamilyOf("3a"));
        // 4c is the "grinding naked" rung (the retired ladder's own table): the act on it is act.grind.her, and the
        // grinding finishes are the ones that can end it. It was misclassified as manual, which is what let a hand act
        // live under the grind's name (D-160).
        Assert.Equal("grinding", FinishMoveSelector.ActFamilyOf("4c"));
        Assert.Equal("oral", FinishMoveSelector.ActFamilyOf("5b"));
        Assert.Equal("penetrative", FinishMoveSelector.ActFamilyOf("6b"));
    }

    private static FinishChoice Choose(IReadOnlyList<FinishMove> moves, string actFamily, double draw = 0.0)
        => FinishMoveSelector.Select(new FinishMoveRequest(
            moves,
            actFamily,
            HerArousal: 85m,
            HerThrill: 60m,
            HerSelfRegard: 55m,
            HerAssertiveness: 40m,
            HisAssertiveness: 60m,
            HisEjaculationIntensity: 60m,
            HerLimits: [],
            Draw: draw));

    private static FinishMoveRequest Request(
        IReadOnlyList<FinishMove> moves,
        string actFamily,
        double draw,
        IReadOnlyList<Limit> limits,
        decimal hisAssertiveness = 60m,
        decimal arousal = 85m,
        decimal thrill = 60m,
        decimal selfRegard = 55m)
        => new(
            moves,
            actFamily,
            HerArousal: arousal,
            HerThrill: thrill,
            HerSelfRegard: selfRegard,
            HerAssertiveness: 40m,
            HisAssertiveness: hisAssertiveness,
            HisEjaculationIntensity: 60m,
            HerLimits: limits,
            Draw: draw);

    private static IReadOnlyList<FinishMove> HisMoves()
        => FinishVocabulary.Parse(ReadVocabulary(FinishVocabulary.HisListId));

    private static Vocabulary ReadVocabulary(string listId)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Vocabulary");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, listId + ".md")));
        return Assert.IsType<Vocabulary>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
