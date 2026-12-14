using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-271 (2026-12-09, operator-ruled): THE SITUATION MODEL's SHAPE. The shape of the encounter is derived per beat from
/// the scene kind and the pair's history - quick (facade, seen) / brief (the slip, hidden) / long (the night, hidden) /
/// extended (the affair, hidden with life in between) - and a shape-exclusive act does not play in another shape.
/// </summary>
public sealed class SituationShapeTests
{
    [Fact]
    public void TheShape_FollowsTheSceneKind_AndTheHistoryDecidesLongVsExtended()
    {
        // Exposure is the scene kind: a facade is the quick/seen shape, a brief is the brief/hidden shape.
        Assert.Equal(SituationShape.Quick, SituationShapes.Of("facade", pairHadEachOtherBefore: false));
        Assert.Equal(SituationShape.Quick, SituationShapes.Of("facade", pairHadEachOtherBefore: true));
        Assert.Equal(SituationShape.Brief, SituationShapes.Of("brief", pairHadEachOtherBefore: false));

        // A hidden scene is the long night - or the extended affair when the pair already had each other.
        Assert.Equal(SituationShape.Long, SituationShapes.Of("private", pairHadEachOtherBefore: false));
        Assert.Equal(SituationShape.Extended, SituationShapes.Of("private", pairHadEachOtherBefore: true));
        Assert.Equal(SituationShape.Long, SituationShapes.Of("open", pairHadEachOtherBefore: false));
        Assert.Equal(SituationShape.Extended, SituationShapes.Of("open", pairHadEachOtherBefore: true));

        // An unknown kind is not a default the shape invents: it reads as a hidden scene.
        Assert.Equal(SituationShape.Long, SituationShapes.Of(null, pairHadEachOtherBefore: false));
    }

    [Fact]
    public void TheShapeExclusiveActs_AreTheFacadeBriefAndAffairFamilies_AndTheFlingIsHistoryGated()
    {
        // The content family is the id prefix (the tag list mixes families, so the tag is not the reading).
        Assert.Equal(SituationShape.Quick, SituationShapes.ExclusiveShapeOf("publicfacade.under-cover", []));
        Assert.Equal(SituationShape.Quick, SituationShapes.ExclusiveShapeOf("facade.almost-seen", []));
        Assert.Equal(SituationShape.Brief, SituationShapes.ExclusiveShapeOf("brief.slip-away", []));
        Assert.Equal(SituationShape.Extended, SituationShapes.ExclusiveShapeOf("affair.cover-story", []));

        // The fling is NOT a shape: "the first time with this man" is a history condition, so its acts stay available at
        // any shape (their own gate is `not exists(lovers-before)`).
        Assert.Null(SituationShapes.ExclusiveShapeOf("fling.approach", ["theme:fling"]));
        Assert.Null(SituationShapes.ExclusiveShapeOf("fling.first-time", ["theme:fling"]));

        // The ladder, the display, the guard and the world beats belong to no shape.
        Assert.Null(SituationShapes.ExclusiveShapeOf("act.kiss", ["theme:exhibitionism"]));
        Assert.Null(SituationShapes.ExclusiveShapeOf("display.kneel", ["theme:exhibitionism"]));
        Assert.Null(SituationShapes.ExclusiveShapeOf("husband.watchful", []));
        Assert.Null(SituationShapes.ExclusiveShapeOf("world.join-the-party", []));
    }

    [Fact]
    public void TheShapeGate_ExcludesAnotherShapesAct_ByItsName()
    {
        // The gate's failure line is the shape the encounter is in, so a refused quick act in a brief scene reads
        // `shape:brief` in the journal.
        Assert.Equal("shape:brief", StoryletSelector.ShapeFailure("brief"));
        Assert.Equal("shape:quick", StoryletSelector.ShapeFailure("quick"));
    }
}
