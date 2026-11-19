using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The composer is the last place a prompt can go wrong before it costs a render, so it refuses rather than
/// guesses: an unfilled slot throws naming itself, and a caption can never carry an invariant. Both are
/// cheap to check here and expensive to discover in a training set.
/// </summary>
public sealed class LoraCellPromptComposerTests
{
    private const string RenderTemplate =
        "Photorealistic photograph of {Subject}. {Facing}. {Wardrobe}. {Pose}. {Expression}. {Lighting}. Background: {Background}.";

    private const string CaptionTemplate =
        "{TriggerToken}, {Wardrobe}, {Angle}, {Distance}, {Pose}, {Expression}, {Lighting}, {Background}";

    [Fact]
    public void ComposeRenderPrompt_FillsEverySlotFromThePlan()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(plan, record, BodyCard, RenderTemplate);

        Assert.DoesNotContain("{", prompt, StringComparison.Ordinal);
        Assert.Contains(BodyCard, prompt, StringComparison.Ordinal);
        Assert.Contains("facing the camera straight on", prompt, StringComparison.Ordinal);
        Assert.Contains("wearing a plain t-shirt and jeans", prompt, StringComparison.Ordinal);
        Assert.Contains("a plain neutral wall", prompt, StringComparison.Ordinal);
        // The stance belongs to a framing that can show one, so it is asserted on the BODY record - and the close-up
        // record above must not carry one at all.
        var bodyRecord = plan.Records.First(record => record.Distance != LoraCoverageDistance.CloseUp);
        var bodyPrompt = LoraCellPromptComposer.ComposeRenderPrompt(plan, bodyRecord, BodyCard, RenderTemplate);
        Assert.Contains("sitting", bodyPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("sitting", prompt, StringComparison.Ordinal);
    }

    /// <summary>The invariant card is pasted verbatim — never paraphrased, never reworded by the app.</summary>
    [Fact]
    public void ComposeRenderPrompt_PastesTheBodyCardVerbatim()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(plan, record, BodyCard, RenderTemplate);

        Assert.Contains(BodyCard, prompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// A template whose slot nobody fills is a template bug. Sending the prompt anyway would ship the literal
    /// text "{Facing}" to the model, which is worse than not rendering.
    /// </summary>
    [Fact]
    public void ComposeRenderPrompt_RefusesToLeaveASlotUnfilled()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var error = Assert.Throws<InvalidOperationException>(() => LoraCellPromptComposer.ComposeRenderPrompt(
            plan, record, BodyCard, RenderTemplate + " {PoseClause}"));

        Assert.Contains("{PoseClause}", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeRenderPrompt_RequiresTheBodyCard()
    {
        var plan = Plan();

        var error = Assert.Throws<InvalidOperationException>(() => LoraCellPromptComposer.ComposeRenderPrompt(
            plan, plan.Records[0], "   ", RenderTemplate));

        Assert.Contains("body card", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The caption starts with the trigger token, and the token is the only word that carries identity.</summary>
    [Fact]
    public void ComposeCaption_PutsTheTriggerTokenFirst()
    {
        var plan = Plan();

        var caption = LoraCellPromptComposer.ComposeCaption(plan, plan.Records[0], CaptionTemplate);

        // No stance tag on a close-up: the frame cannot show one, so teaching the tag would teach the trainer a
        // condition the image contradicts. The list stays well formed - the tag takes its comma with it.
        Assert.Equal(
            "ohwx-becky, clothed, front view, close-up, a neutral relaxed expression, "
            + "dim indoor lighting with soft shadows, a plain neutral wall",
            caption);
        Assert.DoesNotContain("{", caption, StringComparison.Ordinal);
        Assert.DoesNotContain(", ,", caption, StringComparison.Ordinal);
    }

    /// <summary>Every tag is comma-separated, because a trainer can only shuffle a caption that is tagged.</summary>
    [Fact]
    public void ComposeCaption_IsCommaSeparatedTags()
    {
        var plan = Plan();

        var caption = LoraCellPromptComposer.ComposeCaption(plan, plan.Records[0], CaptionTemplate);

        // Seven tags on the close-up, because the stance tag is absent there; eight on the body cell, which carries
        // the full tag set. Both prove the same thing: every tag is comma-separated.
        Assert.Equal(7, caption.Split(", ", StringSplitOptions.None).Length);

        var bodyRecord = plan.Records.First(record => record.Distance != LoraCoverageDistance.CloseUp);
        var bodyCaption = LoraCellPromptComposer.ComposeCaption(plan, bodyRecord, CaptionTemplate);
        Assert.Equal(8, bodyCaption.Split(", ", StringSplitOptions.None).Length);
    }

    /// <summary>
    /// The caption describes the axes that vary and nothing else. No invariant feature may appear, because a
    /// described invariant stops binding to the token and starts being optional.
    /// </summary>
    [Theory]
    [InlineData("body shape")]
    [InlineData("proportions")]
    [InlineData("skin")]
    [InlineData("body hair")]
    [InlineData("pubic")]
    [InlineData("tattoo")]
    [InlineData("scar")]
    [InlineData("piercing")]
    public void ComposeCaption_NeverCarriesAnInvariant(string invariant)
    {
        var plan = Plan();

        foreach (var record in plan.Records)
        {
            var caption = LoraCellPromptComposer.ComposeCaption(plan, record, CaptionTemplate);
            Assert.DoesNotContain(invariant, caption, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>The render prompt and the caption read the same axes, so a cell cannot claim two different states.</summary>
    [Fact]
    public void Compose_KeepsTheRenderAndTheCaptionInAgreement()
    {
        var plan = Plan();
        var unclothed = plan.Records.First(record => record.WardrobeState == LoraCoverageWardrobeState.Unclothed);

        var caption = LoraCellPromptComposer.ComposeCaption(plan, unclothed, CaptionTemplate);
        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(plan, unclothed, BodyCard, RenderTemplate);

        Assert.Contains("nude", caption, StringComparison.Ordinal);
        Assert.Contains("completely unclothed", prompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// A FAR cell states the one stance its templates actually shoot: standing a long way off. It must not inherit a
    /// lying/all-fours label from a stored plan; the "far and lying down" card is the operator's report (2026-11-13).
    /// </summary>
    [Fact]
    public void ComposeCaption_ForAFarCell_StatesTheStandingItIsShotIn()
    {
        var plan = Plan();
        var far = plan.Records.Single(record => record.Distance == LoraCoverageDistance.Far);

        var caption = LoraCellPromptComposer.ComposeCaption(plan, far, CaptionTemplate);

        Assert.Contains("far", caption, StringComparison.Ordinal);
        Assert.Contains("standing", caption, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("lying", caption, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("plain neutral wall", caption, StringComparison.Ordinal);
        Assert.DoesNotContain(",,", caption, StringComparison.Ordinal);
    }

    [Fact]
    public void RenderTemplateKey_FollowsTheAngleAndTheDistance()
    {
        var plan = Plan();

        Assert.Equal(
            "lora.cell.render.front.close",
            LoraCellPromptComposer.RenderTemplateKey(plan.Records[0]));

        var full = plan.Records.First(record =>
            record.AngleFamily == LoraCoverageAngleFamily.Profile && record.Distance == LoraCoverageDistance.FullBody);
        Assert.Equal("lora.cell.render.profile.full", LoraCellPromptComposer.RenderTemplateKey(full));
    }

    /// <summary>
    /// D4, the whole point of it: a reference image that supplies an element means the prompt must NOT describe that
    /// element as well. Writing the build in prose while also conditioning on a body image makes the reference
    /// redundant and invites the model to average the two - which is not the character anyone asked for.
    /// </summary>
    [Fact]
    public void ComposeRenderPrompt_OmitsTheElementAReferenceSupplies()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(
            plan, record, BodyCard, RenderTemplate, null, [ImageStepSlotKind.Body], SubjectNoun);

        // The build is in the body reference image, so it is not described as well...
        Assert.DoesNotContain(BodyCard, prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("curvy", prompt, StringComparison.OrdinalIgnoreCase);

        // ...but the SUBJECT is not something an image of a body supplies: a prompt whose subject slot goes with the
        // build stops saying a person is in the frame at all, and reads "Photorealistic photograph." - a gap the
        // model fills with its own prior. The noun is what survives.
        Assert.Contains(SubjectNoun, prompt, StringComparison.Ordinal);

        // Framing is not an element a reference supplies, so it survives - and the sentence the card was welded into
        // is not left reading "photograph of .".
        Assert.Contains("facing the camera straight on", prompt, StringComparison.Ordinal);
        Assert.Contains("a plain neutral wall", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("of .", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("  ", prompt, StringComparison.Ordinal);

        // The BODY reference supplies the build, NOT the outfit. The plan's clothing phrase is the cell's garment and
        // must be in the prompt; letting the state-matched reference carry it made every plan outfit disappear.
        Assert.Contains("wearing a plain t-shirt and jeans", prompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// With a body reference bound but no stated subject noun, the slot is left out rather than filled with a guess -
    /// the same path an unknown face takes, and never a made-up noun.
    /// </summary>
    [Fact]
    public void ComposeRenderPrompt_WithNoSubjectNounStated_RemovesTheSubjectSlot()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(
            plan, record, BodyCard, RenderTemplate, null, [ImageStepSlotKind.Body]);

        Assert.DoesNotContain("{", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("of .", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("woman", prompt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("man", prompt, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Photorealistic", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeRenderPrompt_OmittingTheClothingDropsTheWardrobeSentence()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(
            plan, record, BodyCard, RenderTemplate, null, [ImageStepSlotKind.Wardrobe]);

        Assert.DoesNotContain("wearing a plain t-shirt and jeans", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("wearing", prompt, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(BodyCard, prompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// A bound reference is expressed by the ABSENCE of the text it supplies — never by an instruction in the prompt.
    ///
    /// This is a correction (2026-09-27): the prompt used to end with "SUPPLIED BY THE REFERENCE IMAGES — AUTHORITATIVE
    /// (…): do NOT describe, restate or re-derive them". The cell's prompt reaches the image model VERBATIM —
    /// <c>SceneAssetPromptCompiler</c> is a deterministic transform, not a model — so nothing obeys that sentence. It
    /// spent budget against the qualified 800-character Pony limit and on Pony was comma-shredded into fake tags.
    /// The operator already sees which elements a bound reference supplies, from the step's own badges.
    /// </summary>
    [Fact]
    public void ComposeRenderPrompt_StatesAnOmissionByLeavingTheTextOut_NotByAnInstruction()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(
            plan, record, BodyCard, RenderTemplate, null,
            [ImageStepSlotKind.Body, ImageStepSlotKind.Wardrobe]);

        // No instruction text of any kind reaches the model.
        Assert.DoesNotContain("SUPPLIED BY THE REFERENCE IMAGES", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("do NOT describe", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("AUTHORITATIVE", prompt, StringComparison.Ordinal);
        // The supplied text is simply gone, and what was not supplied survives.
        Assert.DoesNotContain(BodyCard, prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("wearing a plain t-shirt and jeans", prompt, StringComparison.Ordinal);
        Assert.Contains("Photorealistic", prompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// B-132: the face is its own element, so a face reference removes the FACE text and leaves the build text alone.
    /// That separation is the whole reason the face has a placeholder of its own rather than sharing the appearance
    /// line with the build.
    /// </summary>
    [Fact]
    public void ComposeRenderPrompt_AFaceReferenceRemovesOnlyTheFaceText()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(
            plan, record, BodyCard, FaceRenderTemplate, FaceLine, [ImageStepSlotKind.Face]);

        Assert.DoesNotContain(FaceLine, prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Bun", prompt, StringComparison.Ordinal);
        // The build is NOT supplied by the face reference, so it survives.
        Assert.Contains(BodyCard, prompt, StringComparison.Ordinal);
    }

    /// <summary>With no face reference, the face text is described in the prompt like any other element.</summary>
    [Fact]
    public void ComposeRenderPrompt_WithoutAFaceReference_KeepsTheFaceText()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(
            plan, record, BodyCard, FaceRenderTemplate, FaceLine, []);

        Assert.Contains(FaceLine, prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("REFERENCE IMAGES", prompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// A character whose card states no face must not leave the placeholder behind - a gap where a description
    /// belongs reads as information the model is free to invent, and an unfilled slot would throw.
    /// </summary>
    [Fact]
    public void ComposeRenderPrompt_WithNoFaceStated_RemovesThePlaceholder()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var prompt = LoraCellPromptComposer.ComposeRenderPrompt(
            plan, record, BodyCard, FaceRenderTemplate, faceLine: null, omittedSlots: null);

        Assert.DoesNotContain("{", prompt, StringComparison.Ordinal);
        Assert.Contains(BodyCard, prompt, StringComparison.Ordinal);
    }

    /// <summary>Fully-textual is the other extreme and must be untouched: no omission, no notice.</summary>
    [Fact]
    public void ComposeRenderPrompt_WithNothingOmitted_IsUnchanged()
    {
        var plan = Plan();
        var record = plan.Records[0];

        var withEmptyList = LoraCellPromptComposer.ComposeRenderPrompt(
            plan, record, BodyCard, RenderTemplate, null, []);
        var withNoArgument = LoraCellPromptComposer.ComposeRenderPrompt(plan, record, BodyCard, RenderTemplate);

        Assert.Equal(withNoArgument, withEmptyList);
        Assert.Contains(BodyCard, withNoArgument, StringComparison.Ordinal);
        Assert.Contains("wearing a plain t-shirt and jeans", withNoArgument, StringComparison.Ordinal);
        Assert.DoesNotContain("REFERENCE IMAGES", withNoArgument, StringComparison.Ordinal);
    }

    private const string FaceRenderTemplate =
        "Photorealistic photograph of {Subject}. {Face}. {Facing}. {Wardrobe}. Background: {Background}.";

    private const string SubjectNoun = "a 50s woman";

    private const string FaceLine = "dark hair in a Bun, Blue eyes, oval face, small and straight nose";

    private const string BodyCard =
        "50-year-old woman, 5'8\", curvy, full bust, soft waist, wide hips, fair smooth skin";

    private static CoveragePlan Plan()
    {
        var plan = new CoveragePlan
        {
            CharacterProfileId = "character-1",
            IdentityPackId = "pack-1",
            IdentityPackVersion = 9,
            TriggerToken = "ohwx-becky",
            TargetModelFamily = "biglust",
            SeedRangeStart = 41000,
            GeneratedUtc = new DateTime(2026, 9, 25, 0, 0, 0, DateTimeKind.Utc),
            Vocabulary = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [LoraCellWorkflowKeys.VocabularyFacingCamera] = "facing the camera straight on",
                [LoraCellWorkflowKeys.VocabularyFacingAway] = "with the back of the head toward the camera",
                [LoraCellWorkflowKeys.VocabularyOutfitCasual] = "wearing a plain t-shirt and jeans",
                [LoraCellWorkflowKeys.VocabularyOutfitUnclothed] =
                    "completely unclothed, with no clothing at all and nothing covering the body",
                [LoraCellWorkflowKeys.VocabularyPoseStanding] = "standing",
                [LoraCellWorkflowKeys.VocabularyPoseSitting] = "sitting",
                [LoraCellWorkflowKeys.VocabularyExpressionNeutral] = "a neutral relaxed expression",
                [LoraCellWorkflowKeys.VocabularyLightingIndoorDim] = "dim indoor lighting with soft shadows",
                [LoraCellWorkflowKeys.VocabularyBackgroundPlainWall] = "a plain neutral wall",
                [LoraCellWorkflowKeys.VocabularyWardrobeClothed] = "clothed",
                [LoraCellWorkflowKeys.VocabularyWardrobeUnclothed] = "nude",
                [LoraCellWorkflowKeys.VocabularyAngleFront] = "front view",
                [LoraCellWorkflowKeys.VocabularyAngleProfile] = "profile view",
                [LoraCellWorkflowKeys.VocabularyDistanceClose] = "close-up",
                [LoraCellWorkflowKeys.VocabularyDistanceHalf] = "half-body",
                [LoraCellWorkflowKeys.VocabularyDistanceFull] = "full-body",
                [LoraCellWorkflowKeys.VocabularyDistanceFar] = "far"
            }
        };

        plan.Records.Add(new CoverageRecord
        {
            Key = "core.front.cu.1",
            Role = LoraCoverageCellRole.Core,
            AngleFamily = LoraCoverageAngleFamily.Front,
            AngleYawDeg = 0,
            FaceVisible = true,
            FaceCanonicalSlot = SceneImageReferenceFaceView.Front,
            BodyCanonicalSlot = SceneImageReferenceBodyView.Front,
            BodyState = SceneImageReferenceBodyState.Clothed,
            Distance = LoraCoverageDistance.CloseUp,
            WardrobeState = LoraCoverageWardrobeState.Clothed,
            // A close-up claims no stance: the frame cannot show one, so neither the prompt nor the caption states it.
            PoseClass = null,
            ExpressionKey = LoraCellWorkflowKeys.VocabularyExpressionNeutral,
            LightingKey = LoraCellWorkflowKeys.VocabularyLightingIndoorDim,
            BackgroundKey = LoraCellWorkflowKeys.VocabularyBackgroundPlainWall,
            OutfitKey = LoraCellWorkflowKeys.VocabularyOutfitCasual,
            Aspect = "1024x1024",
            Seed = 41000,
            Split = CharacterLoraDatasetSplit.Train
        });

        plan.Records.Add(new CoverageRecord
        {
            Key = "core.front.hb.1",
            Role = LoraCoverageCellRole.Core,
            AngleFamily = LoraCoverageAngleFamily.Front,
            AngleYawDeg = 0,
            FaceVisible = true,
            FaceCanonicalSlot = SceneImageReferenceFaceView.Front,
            BodyCanonicalSlot = SceneImageReferenceBodyView.Front,
            BodyState = SceneImageReferenceBodyState.Unclothed,
            Distance = LoraCoverageDistance.HalfBody,
            WardrobeState = LoraCoverageWardrobeState.Unclothed,
            PoseClass = LoraCoveragePoseClass.Sitting,
            ExpressionKey = LoraCellWorkflowKeys.VocabularyExpressionNeutral,
            LightingKey = LoraCellWorkflowKeys.VocabularyLightingIndoorDim,
            BackgroundKey = LoraCellWorkflowKeys.VocabularyBackgroundPlainWall,
            OutfitKey = LoraCellWorkflowKeys.VocabularyOutfitUnclothed,
            Aspect = "832x1216",
            Seed = 41001,
            Split = CharacterLoraDatasetSplit.Train
        });

        plan.Records.Add(new CoverageRecord
        {
            Key = "variation.behind",
            Role = LoraCoverageCellRole.Variation,
            AngleFamily = LoraCoverageAngleFamily.Profile,
            AngleYawDeg = -90,
            FaceVisible = true,
            FaceCanonicalSlot = SceneImageReferenceFaceView.ProfileLeft,
            BodyCanonicalSlot = SceneImageReferenceBodyView.ProfileLeft,
            BodyState = SceneImageReferenceBodyState.Clothed,
            Distance = LoraCoverageDistance.FullBody,
            WardrobeState = LoraCoverageWardrobeState.Clothed,
            PoseClass = LoraCoveragePoseClass.Standing,
            ExpressionKey = LoraCellWorkflowKeys.VocabularyExpressionNeutral,
            LightingKey = LoraCellWorkflowKeys.VocabularyLightingIndoorDim,
            BackgroundKey = LoraCellWorkflowKeys.VocabularyBackgroundPlainWall,
            OutfitKey = LoraCellWorkflowKeys.VocabularyOutfitCasual,
            Aspect = "832x1216",
            Seed = 41002,
            Split = CharacterLoraDatasetSplit.Validation
        });

        plan.Records.Add(new CoverageRecord
        {
            Key = "core.pl.far.1",
            Role = LoraCoverageCellRole.Core,
            AngleFamily = LoraCoverageAngleFamily.Profile,
            AngleYawDeg = -90,
            FaceVisible = true,
            FaceCanonicalSlot = SceneImageReferenceFaceView.ProfileLeft,
            BodyCanonicalSlot = SceneImageReferenceBodyView.ProfileLeft,
            BodyState = SceneImageReferenceBodyState.Clothed,
            Distance = LoraCoverageDistance.Far,
            WardrobeState = LoraCoverageWardrobeState.Clothed,
            // The far templates state the subject standing a long way off, so that is the only truthful class.
            PoseClass = LoraCoveragePoseClass.Standing,
            ExpressionKey = LoraCellWorkflowKeys.VocabularyExpressionNeutral,
            LightingKey = LoraCellWorkflowKeys.VocabularyLightingIndoorDim,
            BackgroundKey = LoraCellWorkflowKeys.VocabularyBackgroundPlainWall,
            OutfitKey = LoraCellWorkflowKeys.VocabularyOutfitCasual,
            Aspect = "1536x1024",
            Seed = 41003,
            Split = CharacterLoraDatasetSplit.Train
        });

        plan.Validate();
        return plan;
    }
}
