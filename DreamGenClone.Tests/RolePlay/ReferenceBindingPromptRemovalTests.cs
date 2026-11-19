using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.ImageStep;
using DreamGenClone.Web.Application.RolePlay.Models;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The join between a step's reference bindings and the generated prompt. The whole point is that an element
/// supplied as an image is not ALSO described in prose, and that the operator's own edits are never overruled by
/// that default.
/// </summary>
public sealed class ReferenceBindingPromptRemovalTests
{
    private static ReferenceApplicationSelection Binding(
        string elementKey,
        string strategy = "NativeMultiReference",
        string? kind = null,
        string? actorKey = null,
        bool withReference = true) => new()
    {
        ElementKey = elementKey,
        Kind = kind,
        ActorKey = actorKey,
        SemanticRole = "role",
        Strategy = strategy,
        SceneAssetId = withReference ? "asset-1" : null,
        SceneAssetImageId = withReference ? "image-1" : null,
        SceneAssetVersion = withReference ? 1 : null,
        SceneAssetSha256 = withReference ? "SHA" : null
    };

    /// <summary>
    /// A bound location removes the room's objects and the frame rationale — and nothing else.
    ///
    /// <para>
    /// LIGHTING was once removed too, and stopped being removed on 2026-10-25 (operator decision): the pre-processor is
    /// REQUIRED to give lighting its own sentence, and a bound room image says where the people are, not how the light
    /// falls. ENVIRONMENT and LIGHTING are the operator's.
    /// </para>
    /// <para>
    /// The location's NAME stopped being removed on 2026-11-19. It is not the room's description — it is the fact that
    /// says WHICH place this is, and the caption has to state it. Removing it left the compiler with no place fact while
    /// the request still ordered it to name the setting's "kind", so it filled the slot from its own worked example's
    /// "shed" (production group 626fae66).
    /// </para>
    /// </summary>
    [Fact]
    public void Derive_LocationBinding_RemovesEveryRoomCarryingElement()
    {
        var fields = ReferenceBindingPromptRemoval.Derive([Binding("Location")]);

        // The room is repeated across the whole brief, so every place that restates it is removed. Leaving the
        // neighbours behind is how a bound location still produced a room-dominated prompt (2026-10-20).
        // B-167 D2: only leaves the image brief actually carries — the duplicate prose restatements and the beat
        // continuity blocks are not selected into a Still brief at all.
        Assert.Equal(
            [
                "frozenState.objects", "moment.compositionRationale"
            ],
            fields.Select(field => field.ElementKey));
        Assert.All(fields, field => Assert.True(field.Removed));
        // The place's NAME survives: it is what the caption names the setting with.
        Assert.DoesNotContain(fields, field => field.ElementKey == "frozenState.location");
        Assert.DoesNotContain(fields, field => field.ElementKey == "frozenState.timeOfDay");
        Assert.DoesNotContain(fields, field => field.ElementKey == "frozenState.mood");
        // ENVIRONMENT and LIGHTING are the operator's, not the reference's (operator decision 2026-10-25): a room image
        // says where the people are, not how the light falls.
        Assert.DoesNotContain(fields, field => field.ElementKey == "frozenState.environment");
        Assert.DoesNotContain(fields, field => field.ElementKey == "frozenState.lighting");
    }

    [Fact]
    public void Derive_TextOnlyBinding_ContributesNothing()
    {
        // It describes no image, so there is nothing for it to replace.
        Assert.Empty(ReferenceBindingPromptRemoval.Derive([Binding("Location", strategy: "TextOnly")]));
    }

    [Fact]
    public void Derive_BindingWithoutAReferenceImage_ContributesNothing()
    {
        Assert.Empty(ReferenceBindingPromptRemoval.Derive([Binding("Location", withReference: false)]));
    }

    [Fact]
    public void Derive_FaceBindingWithAnActorKey_RemovesThatCharactersFaceAppearance()
    {
        var fields = ReferenceBindingPromptRemoval.Derive([Binding("Identity", actorKey: "p-becky")]);

        var field = Assert.Single(fields);
        Assert.Equal("character:p-becky.appearance.face", field.ElementKey);
    }

    /// <summary>
    /// A per-character element can only be addressed when the binding names the character. This is a KNOWN GAP, not
    /// a design choice: the legacy reference panels do not populate an actor key yet, and B130-011 fills them from
    /// the Moment cast. Deriving nothing is the honest behaviour until then - guessing which character the operator
    /// meant would remove the WRONG prose, which is worse than removing none.
    /// </summary>
    [Fact]
    public void Derive_PerCharacterBindingWithoutAnActorKey_ContributesNothing()
    {
        Assert.Empty(ReferenceBindingPromptRemoval.Derive([Binding("Identity")]));
    }

    [Fact]
    public void Derive_ExplicitKindIsPreferredOverTheLegacyElementKey()
    {
        var fields = ReferenceBindingPromptRemoval.Derive(
            [Binding("Location", kind: nameof(ImageStepSlotKind.Wardrobe), actorKey: "p-dean")]);

        var field = Assert.Single(fields);
        Assert.Equal("character:p-dean.clothing", field.ElementKey);
    }

    [Fact]
    public void Derive_UnknownElementKey_ContributesNothing()
    {
        Assert.Empty(ReferenceBindingPromptRemoval.Derive([Binding("SomethingElse")]));
    }

    /// <summary>
    /// A body view is composed at the same angle as the face views, so the body image carries that angle's FACE as
    /// well as the build. B-166 D10 therefore removes BOTH elements for a body binding, and a face binding for the
    /// same character adds nothing that is not already removed — the list is de-duplicated, not duplicated.
    /// </summary>
    [Fact]
    public void Derive_DuplicateScopesAcrossBindings_AreEmittedOnce()
    {
        var fields = ReferenceBindingPromptRemoval.Derive(
        [
            Binding("Identity", kind: nameof(ImageStepSlotKind.Face), actorKey: "p-becky"),
            Binding("Body", kind: nameof(ImageStepSlotKind.Body), actorKey: "p-becky")
        ]);

        Assert.Equal(
            ["character:p-becky.appearance.face", "character:p-becky.appearance.build"],
            fields.Select(field => field.ElementKey));
    }

    [Fact]
    public void DeriveForCharacterLoras_RemovesTheWholeAppearanceForEachCharacter()
    {
        // B-166 D6: a character LoRA carries the whole character's identity (the dataset is body-complete), so the
        // prompt must stop stating the face AND the build — not the face alone, which left the body description
        // competing with the LoRA (reported live 2026-11-06).
        var fields = ReferenceBindingPromptRemoval.DeriveForCharacterLoras(
        [
            new ResolvedCharacterLora("a1", "p-becky", "Becky", "becky_token", "becky.safetensors", 0.8, "sha")
        ]);

        Assert.Equal(
            ["character:p-becky.appearance.face", "character:p-becky.appearance.build"],
            fields.Select(field => field.ElementKey));
        Assert.All(fields, field => Assert.True(field.Removed));
    }

    [Fact]
    public void DeriveForCharacterLoras_WithNoSelection_ContributesNothing()
    {
        Assert.Empty(ReferenceBindingPromptRemoval.DeriveForCharacterLoras(null));
        Assert.Empty(ReferenceBindingPromptRemoval.DeriveForCharacterLoras([]));
    }

    [Fact]
    public void DeriveForCharacterLoras_WithoutACharacter_FailsFast()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => ReferenceBindingPromptRemoval.DeriveForCharacterLoras(
            [
                new ResolvedCharacterLora("a1", "  ", "Becky", "becky_token", "becky.safetensors", 0.8, "sha")
            ]));

        Assert.Contains("a1", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The live id-space mismatch (2026-11-06): the artifact names its character by TEMPLATE id, while the compiled
    /// brief freezes the scenario INSTANCE. Becky's artifact carried <c>de351eb3…</c>, her brief entry <c>f58f959a…</c>
    /// and <c>p0</c>. Trusting the template id suppressed nothing; the render then carried the LoRA and the prompt still
    /// wrote her appearance out. The removal key must be resolved against the brief's cast.
    /// </summary>
    [Fact]
    public void DeriveForCharacterLoras_ResolvesTheTemplateIdToTheBriefsParticipantKey()
    {
        var fields = ReferenceBindingPromptRemoval.DeriveForCharacterLoras(
        [
            new ResolvedCharacterLora(
                "a1", "de351eb3-69d3-421a-a762-79ae8ee183ed", "Becky", "becky_token", "becky.safetensors", 0.8, "sha")
        ],
        Brief());

        Assert.Equal(
            ["character:p0.appearance.face", "character:p0.appearance.build"],
            fields.Select(field => field.ElementKey));
    }

    /// <summary>
    /// The live artifact's profile row was gone, so the resolver reported the template id as the character name. The
    /// trigger token still carries the person ("ohwx-becky"), and that is the only recorded word left to join on.
    /// </summary>
    [Fact]
    public void DeriveForCharacterLoras_FallsBackToTheTriggerTokenWhenTheTemplateIdNamesNobody()
    {
        var fields = ReferenceBindingPromptRemoval.DeriveForCharacterLoras(
        [
            new ResolvedCharacterLora(
                "a1",
                "de351eb3-69d3-421a-a762-79ae8ee183ed",
                "de351eb3-69d3-421a-a762-79ae8ee183ed",
                "ohwx-becky",
                "becky.safetensors",
                0.8,
                "sha")
        ],
        Brief());

        Assert.Equal(
            ["character:p0.appearance.face", "character:p0.appearance.build"],
            fields.Select(field => field.ElementKey));
    }

    /// <summary>
    /// The name anchor has to be the BRIEF's name, not the artifact's label: the live artifact's label was its template
    /// id, so anchoring on it would leave the caption's "Becky" unanchored and refuse the prompt for naming the person
    /// whose LoRA was applied.
    /// </summary>
    [Fact]
    public void ResolvedCharacterNames_UsesTheBriefsNameAndKeyForTheLoRasCharacter()
    {
        var names = ReferenceBindingPromptRemoval.ResolvedCharacterNames(
        [
            new ResolvedCharacterLora(
                "a1",
                "de351eb3-69d3-421a-a762-79ae8ee183ed",
                "de351eb3-69d3-421a-a762-79ae8ee183ed",
                "ohwx-becky",
                "becky.safetensors",
                0.8,
                "sha")
        ],
        Brief());

        Assert.Contains("Becky", names);
        Assert.Contains("p0", names);
        Assert.DoesNotContain("de351eb3-69d3-421a-a762-79ae8ee183ed", names);
    }

    [Fact]
    public void DeriveForCharacterLoras_WithACastThatDoesNotContainTheCharacter_FailsFastAndNamesTheCast()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => ReferenceBindingPromptRemoval.DeriveForCharacterLoras(
            [
                new ResolvedCharacterLora("a1", "someone-else", "Stranger", "x_token", "x.safetensors", 0.8, "sha")
            ],
            Brief()));

        Assert.Contains("does not contain", error.Message, StringComparison.Ordinal);
        Assert.Contains("p0 (Becky)", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ImpliesRemoval_AnswersForExactlyTheBindingsDeriveActsOn()
    {
        // The caller that refuses a reference the model cannot carry asks THIS, so it cannot refuse a binding this
        // class would never have removed anything for.
        Assert.True(ReferenceBindingPromptRemoval.ImpliesRemoval(Binding("Location")));
        Assert.False(ReferenceBindingPromptRemoval.ImpliesRemoval(Binding("Location", strategy: "TextOnly")));
        Assert.False(ReferenceBindingPromptRemoval.ImpliesRemoval(Binding("Location", withReference: false)));
        Assert.False(ReferenceBindingPromptRemoval.ImpliesRemoval(Binding("Identity")));
    }

    [Fact]
    public void Merge_NothingDerivable_ReturnsTheOperatorsOverridesUnchanged()
    {
        var userOverrides = new ScenePromptOverrides
        {
            Fields = [new ScenePromptFieldOverride { ElementKey = "moment.visibleAction", Value = "written by hand" }]
        };

        var merged = ReferenceBindingPromptRemoval.Merge(userOverrides, [Binding("Location", strategy: "TextOnly")]);

        Assert.Same(userOverrides, merged);
    }

    /// <summary>
    /// A binding supplies a DEFAULT. A deliberate operator edit outranks it, always - otherwise binding a location
    /// would silently discard prose the operator had written on purpose.
    /// </summary>
    [Fact]
    public void Merge_OperatorOverrideForTheSameElement_Wins()
    {
        var userOverrides = new ScenePromptOverrides
        {
            Fields = [new ScenePromptFieldOverride { ElementKey = "frozenState.location", Value = "a cathedral nave" }]
        };

        var merged = ReferenceBindingPromptRemoval.Merge(userOverrides, [Binding("Location")])!;

        var kept = Assert.Single(merged.Fields, field => field.ElementKey == "frozenState.location");
        Assert.Equal("a cathedral nave", kept.Value);
        Assert.False(kept.Removed);
        // ...while the element the operator said nothing about is still removed by the binding.
        Assert.Contains(merged.Fields, field => field.ElementKey == "frozenState.objects" && field.Removed);
        // ...and the ones a location reference does NOT supply are untouched, so their rows stay editable.
        Assert.DoesNotContain(merged.Fields, field => field.ElementKey == "frozenState.environment");
        Assert.DoesNotContain(merged.Fields, field => field.ElementKey == "frozenState.lighting");
    }

    [Fact]
    public void Merge_PreservesTheOperatorsRemovedCharacters()
    {
        var userOverrides = new ScenePromptOverrides { RemovedCharacters = ["p-dean"] };

        var merged = ReferenceBindingPromptRemoval.Merge(userOverrides, [Binding("Location")])!;

        Assert.Equal(["p-dean"], merged.RemovedCharacters);
    }

    [Fact]
    public void Merge_NoBindings_ReturnsTheOperatorsOverridesUnchanged()
    {
        var userOverrides = new ScenePromptOverrides();

        Assert.Same(userOverrides, ReferenceBindingPromptRemoval.Merge(userOverrides, null));
        Assert.Same(userOverrides, ReferenceBindingPromptRemoval.Merge(userOverrides, []));
    }

    /// <summary>
    /// The two id spaces the live defect crossed: the character's TEMPLATE id (what the LoRA artifact names) and the
    /// scenario INSTANCE the brief freezes, addressed as <c>p0</c>.
    /// </summary>
    private static CompiledMediaBrief Brief() => new(
        Id: "brief-lora-removal",
        MediaKind: MediaProductionKind.StillImage,
        TargetProfileId: "canonical-still",
        TargetProfileVersion: "3",
        FamilyKey: "canonical",
        CompilerKey: "deterministic",
        CompilerVersion: "1",
        ProviderRequestContractVersion: "canonical-request-v1",
        Lineage: new CompiledMediaLineage("cat1", "beat1", "plan1", 1, "momset1", 1, "m1", "enr1", 1),
        CanonicalSourceIds: ["src1"],
        SemanticInputSnapshotJson: """
            {"frozenState":{"characters":[
              {"profileKey":"p0","characterId":"f58f959a-8050-4388-a219-99d2df3446a1","name":"Becky","involvement":"active","clothing":"nude"},
              {"profileKey":"p1","characterId":"faee1ec0-1cf3-459e-97d2-ad59717c41ba","name":"Dean","involvement":"active","clothing":"nude"}]}}
            """,
        ProviderRequestSnapshotJson: """{"contract":"canonical-request-v1"}""",
        RequiredIntentCoverageJson: """{"entries":[]}""",
        Status: MediaCompilerStatus.Complete,
        ErrorCode: null,
        ErrorMessage: null,
        CreatedUtc: DateTime.UtcNow.AddMinutes(-1),
        CompletedUtc: DateTime.UtcNow);
}
