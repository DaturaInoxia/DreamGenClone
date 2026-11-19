using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.ImageStep;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The factory is the single place host knowledge lives, so these tests are the contract that the seven surfaces
/// really are one component: every blueprint is valid, and every slot can be filled by a source the picker offers.
/// </summary>
public sealed class ImageStepBlueprintFactoryTests
{
    private static readonly ImageStepActor Becky = new("p-becky", "Becky");
    private static readonly ImageStepActor Dean = new("p-dean", "Dean");
    private static readonly ImageStepActor[] Cast = [Becky, Dean];

    /// <summary>
    /// The LoRA cell is shot for a character whose identity lives in an APPROVED PACK, and its face and body come
    /// from that pack. Declaring only <c>ApprovedSceneAsset</c> meant the pack picker never rendered, so the operator
    /// had no control at all to add either reference (reported live 2026-09-26: "How do I add the Face Reference?").
    /// </summary>
    [Theory]
    [InlineData(ImageStepSlotKind.Face)]
    [InlineData(ImageStepSlotKind.Body)]
    public void LoraCell_CanBindItsFaceAndBodyFromTheCharacterPack(ImageStepSlotKind slotKind)
    {
        var slot = ImageStepBlueprintFactory.ForLoraCell(Becky).Slots
            .Single(candidate => candidate.SlotKind == slotKind);

        Assert.Contains(ImageStepReferenceSourceKind.IdentityPackAsset, slot.AllowedSources);
    }

    /// <summary>A pack holds faces and bodies and nothing else, so the wardrobe slot must not offer it.</summary>
    [Fact]
    public void LoraCell_DoesNotOfferThePackForWardrobe()
    {
        var slot = ImageStepBlueprintFactory.ForLoraCell(Becky).Slots
            .Single(candidate => candidate.SlotKind == ImageStepSlotKind.Wardrobe);

        Assert.DoesNotContain(ImageStepReferenceSourceKind.IdentityPackAsset, slot.AllowedSources);
    }

    /// <summary>
    /// An element's current text travels on the blueprint, so the step can show what the element says and show it
    /// replaced once a reference image supplies it.
    /// </summary>
    /// <summary>
    /// Requiredness is the HOST's answer, expressed once as data: mandatory for a LoRA training cell (neither the face
    /// nor the build may come from text alone) and optional wherever prose is enough. It is data rather than component
    /// behaviour precisely because that answer differs per host.
    /// </summary>
    [Fact]
    public void LoraCell_RequiresItsBuildAndItsFaceOnlyWhenTheCellShowsOne()
    {
        var showsFace = ImageStepBlueprintFactory.ForLoraCell(Becky);
        Assert.True(showsFace.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Face).Required);
        Assert.True(showsFace.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Body).Required);
        // The render does not demand wardrobe, so the step must not either.
        Assert.False(showsFace.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Wardrobe).Required);

        // A back view shows no face, so it is not asked for one - the same rule the render applies.
        var backView = ImageStepBlueprintFactory.ForLoraCell(Becky, faceIsRequired: false);
        Assert.False(backView.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Face).Required);
        Assert.True(backView.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Body).Required);
    }

    [Fact]
    public void LoraCell_CarriesTheElementTextTheHostDeclares()
    {
        var blueprint = ImageStepBlueprintFactory.ForLoraCell(Becky, new Dictionary<ImageStepSlotKind, string>
        {
            [ImageStepSlotKind.Face] = "dark hair in a Bun, Blue eyes, oval face",
            [ImageStepSlotKind.Body] = "curvy, full bust, fair smooth skin"
        });

        // Face and Body state DIFFERENT text. Showing the build line under the face is what made a face reference
        // look like it had replaced the body, so the two elements must not share one line.
        Assert.Equal(
            "dark hair in a Bun, Blue eyes, oval face",
            blueprint.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Face).ElementText);
        Assert.Equal(
            "curvy, full bust, fair smooth skin",
            blueprint.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Body).ElementText);

        // A slot the host declares no text for stays null rather than gaining an invented one.
        Assert.Null(blueprint.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Wardrobe).ElementText);
    }

    /// <summary>
    /// The pose-library step RE-FORMS by whether a character is picked (2026-09-27): with one it declares the
    /// character's own elements as well as the pose, because a character HAS a face and a build and the test now
    /// conditions on them; with none it declares only the pose, because a face slot with no character behind it is a
    /// control the operator cannot satisfy.
    /// </summary>
    [Fact]
    public void PoseLibraryTest_DeclaresTheCharactersElementsOnlyWhenACharacterIsPicked()
    {
        var poseOnly = ImageStepBlueprintFactory.ForPoseLibraryTest();
        Assert.Equal([ImageStepSlotKind.Pose], poseOnly.Slots.Select(slot => slot.SlotKind));
        Assert.True(poseOnly.Slots.Single().Required);

        var withCharacter = ImageStepBlueprintFactory.ForPoseLibraryTest(Becky);
        Assert.Equal(
            [ImageStepSlotKind.Face, ImageStepSlotKind.Body, ImageStepSlotKind.Wardrobe, ImageStepSlotKind.Pose],
            withCharacter.Slots.Select(slot => slot.SlotKind));

        // The face and build come from the character's APPROVED PACK - the same source the identity renders use - and
        // are addressed to that character, because both are per-character slots.
        foreach (var slotKind in new[] { ImageStepSlotKind.Face, ImageStepSlotKind.Body })
        {
            var slot = withCharacter.Slots.Single(candidate => candidate.SlotKind == slotKind);
            Assert.Contains(ImageStepReferenceSourceKind.IdentityPackAsset, slot.AllowedSources);
            Assert.Equal(Becky.ActorKey, slot.ActorKey);
        }

        // Only the pose is required: a character's face and build are the test's context, not its subject.
        Assert.All(
            withCharacter.Slots.Where(slot => slot.SlotKind != ImageStepSlotKind.Pose),
            slot => Assert.False(slot.Required));
    }

    /// <summary>Declaring no element text at all is valid: the step simply shows none.</summary>
    [Fact]
    public void LoraCell_WithoutElementText_DeclaresNone()
    {
        var blueprint = ImageStepBlueprintFactory.ForLoraCell(Becky);

        Assert.All(blueprint.Slots, slot => Assert.Null(slot.ElementText));
    }

    /// <summary>
    /// The cell's wardrobe is TEXT, not a reference (changed 2026-11-13). The plan names a specific outfit per cell
    /// and the operator reported that those phrases never reached the prompt: the body reference was declared as
    /// supplying the wardrobe, so every cell silently wore the reference's one garment and the five-outfit rotation
    /// was inert. The slot now carries the plan's phrase and no cross-slot supply is declared.
    /// </summary>
    [Fact]
    public void LoraCell_DescribesItsWardrobeInThePrompt()
    {
        var blueprint = ImageStepBlueprintFactory.ForLoraCell(Becky, new Dictionary<ImageStepSlotKind, string>
        {
            [ImageStepSlotKind.Wardrobe] = "wearing a plain t-shirt and jeans"
        });

        var wardrobe = blueprint.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Wardrobe);
        Assert.Null(wardrobe.SuppliedBySlotKind);
        Assert.Equal("wearing a plain t-shirt and jeans", wardrobe.ElementText);
        Assert.False(wardrobe.Required);

        // Nothing in the step claims to be carried by another element's reference.
        Assert.All(blueprint.Slots, slot => Assert.Null(slot.SuppliedBySlotKind));
    }

    /// <summary>
    /// A bound BODY reference supplies the build — and nothing else. The outfit must survive it, because the body
    /// reference is the only clothed image and treating it as the outfit is exactly how the plan's clothing vanished.
    /// A wardrobe image the operator binds directly still supplies the slot, by its own binding.
    /// </summary>
    [Fact]
    public void LoraCell_BodyReferenceDoesNotSupplyTheWardrobe()
    {
        var blueprint = ImageStepBlueprintFactory.ForLoraCell(Becky);

        Assert.DoesNotContain(
            ImageStepPromptOmission.BoundSlotsFor(blueprint, []),
            entry => entry.SlotKind == ImageStepSlotKind.Wardrobe);

        var bodyBound = new ReferenceApplicationSelection
        {
            Kind = ImageStepSlotKind.Body.ToString(),
            ActorKey = Becky.ActorKey,
            Source = ImageStepReferenceSourceKind.IdentityPackAsset.ToString(),
            ReferenceAssetId = "pack-body-front",
            IdentityPackId = "pack-1"
        };

        var supplied = ImageStepPromptOmission.BoundSlotsFor(blueprint, [bodyBound]);
        Assert.Contains(supplied, entry => entry.SlotKind == ImageStepSlotKind.Body);
        Assert.DoesNotContain(supplied, entry => entry.SlotKind == ImageStepSlotKind.Wardrobe);

        // A wardrobe image bound directly is still an override: the operator can pick an exact garment.
        var wardrobeBound = new ReferenceApplicationSelection
        {
            Kind = ImageStepSlotKind.Wardrobe.ToString(),
            ActorKey = Becky.ActorKey,
            Source = ImageStepReferenceSourceKind.ApprovedSceneAsset.ToString(),
            SceneAssetId = "wardrobe-asset",
            SceneAssetImageId = "wardrobe-image"
        };

        var withWardrobeImage = ImageStepPromptOmission.BoundSlotsFor(blueprint, [bodyBound, wardrobeBound]);
        Assert.Contains(withWardrobeImage, entry => entry.SlotKind == ImageStepSlotKind.Wardrobe);
    }

    public static TheoryData<ImageStepBlueprint> AllBlueprints()
    {
        var data = new TheoryData<ImageStepBlueprint>();
        data.Add(ImageStepBlueprintFactory.ForProductionStudio(Cast));
        data.Add(ImageStepBlueprintFactory.ForProductionStudio([Becky]));
        data.Add(ImageStepBlueprintFactory.ForLoraCell(Becky));
        data.Add(ImageStepBlueprintFactory.ForPoseLibraryTest());
        data.Add(ImageStepBlueprintFactory.ForAssetCreate());
        data.Add(ImageStepBlueprintFactory.ForEdit(Cast));
        data.Add(ImageStepBlueprintFactory.ForCharacterPoseLibrary(Becky));
        return data;
    }

    [Theory]
    [MemberData(nameof(AllBlueprints))]
    public void EveryBlueprint_IsValid(ImageStepBlueprint blueprint)
    {
        // The factory validates on build, so a malformed blueprint would already have thrown. Asserting again here
        // pins that the guarantee is the factory's, not a caller's.
        blueprint.Validate();
        Assert.False(string.IsNullOrWhiteSpace(blueprint.Title));
    }

    [Theory]
    [MemberData(nameof(AllBlueprints))]
    public void EverySlot_OffersAtLeastOneSource(ImageStepBlueprint blueprint)
    {
        // A slot with no source is a control the operator can never satisfy, which is worse than no control.
        Assert.All(blueprint.Slots, slot => Assert.NotEmpty(slot.AllowedSources));
    }

    [Theory]
    [MemberData(nameof(AllBlueprints))]
    public void EveryPerCharacterSlot_NamesItsActor(ImageStepBlueprint blueprint)
    {
        // A per-character slot must name its character. The prompt plan writes character:{key}.appearance, so a slot
        // with no actor key would remove the wrong character's prose or none at all - which is exactly why the factory
        // takes the cast instead of resolving it per render.
        Assert.All(blueprint.Slots, slot =>
        {
            var requirement = ImageStepSlotBlueprint.ActorKeyRequirementFor(slot.SlotKind);
            if (requirement == ImageStepActorKeyRequirement.Required)
            {
                Assert.False(
                    string.IsNullOrWhiteSpace(slot.ActorKey),
                    $"Slot '{slot.SlotKind}' is per-character but names no actor.");
            }

            if (requirement == ImageStepActorKeyRequirement.Forbidden)
            {
                Assert.True(
                    string.IsNullOrWhiteSpace(slot.ActorKey),
                    $"Scene-level slot '{slot.SlotKind}' names actor '{slot.ActorKey}'.");
            }
        });
    }

    /// <summary>A two-character Moment gets a slot PER character, so each one binds its own face.</summary>
    [Fact]
    public void ProductionStudio_TwoActors_DeclareAFaceSlotEach()
    {
        var blueprint = ImageStepBlueprintFactory.ForProductionStudio(Cast);
        var faceSlots = blueprint.Slots.Where(slot => slot.SlotKind == ImageStepSlotKind.Face).ToArray();

        Assert.Equal(2, faceSlots.Length);
        Assert.Equal(["p-becky", "p-dean"], faceSlots.Select(slot => slot.ActorKey));
    }

    /// <summary>
    /// A cast member without a profile key cannot be addressed, so the blueprint is refused at its source rather than
    /// producing slots whose prompt elements would silently go nowhere.
    /// </summary>
    [Fact]
    public void ActorWithoutAProfileKey_IsRefused()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            ImageStepBlueprintFactory.ForLoraCell(new ImageStepActor(string.Empty, "Becky")));

        Assert.Contains("profile key", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyCast_IsRefused()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            ImageStepBlueprintFactory.ForProductionStudio([]));

        Assert.Contains("cast", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The two batching surfaces are opposites on purpose, and the flag is data precisely because of that.
    /// </summary>
    [Fact]
    public void LoraCell_DoesNotBatch_ButThePoseLibraryDoes()
    {
        Assert.False(ImageStepBlueprintFactory.ForLoraCell(Becky).AllowsBatch);
        Assert.True(ImageStepBlueprintFactory.ForCharacterPoseLibrary(Becky).AllowsBatch);
    }

    /// <summary>
    /// The pose library's batch render needs a face, a body AND a pose; anything less produces an asset that is not
    /// the character, which is what makes those three required rather than pre-filled.
    /// </summary>
    [Fact]
    public void PoseLibrary_RequiresFaceBodyAndPose()
    {
        var blueprint = ImageStepBlueprintFactory.ForCharacterPoseLibrary(Becky);

        Assert.Equal(3, blueprint.Slots.Count);
        Assert.All(blueprint.Slots, slot => Assert.True(slot.Required));
        Assert.Equal(
            [ImageStepSlotKind.Face, ImageStepSlotKind.Body, ImageStepSlotKind.Pose],
            blueprint.Slots.Select(slot => slot.SlotKind));
        Assert.Equal("p-becky", blueprint.Slots[0].ActorKey);
    }

    /// <summary>
    /// The pose-library test render keeps nothing today, which is why a render made there could never become a
    /// reference for a later step. Pinned so that is a visible decision rather than an accident.
    /// </summary>
    [Fact]
    public void PoseLibraryTest_PersistsNothing()
    {
        Assert.Equal(ImageStepPersistenceKind.Throwaway, ImageStepBlueprintFactory.ForPoseLibraryTest().PersistenceKind);
    }

    /// <summary>
    /// The asset creator's face and build come from the character's APPROVED PACK as well as from an approved scene
    /// asset, because the pack is where a character's curated references actually live.
    ///
    /// Declaring only <c>ApprovedSceneAsset</c> - as this did - meant the pack picker never rendered and the Face and
    /// Build tabs were left with a single dropdown that lists nothing: the operator picked a character, the tabs
    /// appeared, and every control in them was empty (reported live 2026-09-30). Measured on the dev store at that
    /// moment: two characters held approved packs carrying 5 faces and up to 12 bodies, while ZERO character-owned
    /// face/body scene assets carried an approved usable image. Same defect the LoRA cell had.
    /// </summary>
    [Theory]
    [InlineData(ImageStepSlotKind.Face)]
    [InlineData(ImageStepSlotKind.Body)]
    public void AssetCreate_CanBindItsFaceAndBodyFromTheCharacterPack(ImageStepSlotKind slotKind)
    {
        var slot = ImageStepBlueprintFactory.ForAssetCreate(Becky).Slots
            .Single(candidate => candidate.SlotKind == slotKind);

        Assert.Contains(ImageStepReferenceSourceKind.IdentityPackAsset, slot.AllowedSources);
        Assert.Equal(Becky.ActorKey, slot.ActorKey);
    }

    /// <summary>
    /// The BODY tab offers the app-image search — the same search the Location tab offers — while the face does not
    /// (operator request 2026-11-17). The search is what lets an image from the character's POSES container stand as
    /// the body reference beside the pack builds, and it is also what makes the card's "use as reference" land in the
    /// Body slot: the step's own first app-image slot is the body, so a character asset's image routes there while a
    /// location container's (no per-character slots) still routes to the location.
    /// </summary>
    [Fact]
    public void AssetCreate_BodySlotOffersTheAppImageSearch_AndTheFaceDoesNot()
    {
        var blueprint = ImageStepBlueprintFactory.ForAssetCreate(Becky);

        var body = blueprint.Slots.Single(candidate => candidate.SlotKind == ImageStepSlotKind.Body);
        Assert.Contains(ImageStepReferenceSourceKind.AppImage, body.AllowedSources);

        var face = blueprint.Slots.Single(candidate => candidate.SlotKind == ImageStepSlotKind.Face);
        Assert.DoesNotContain(ImageStepReferenceSourceKind.AppImage, face.AllowedSources);

        // The body slot is the FIRST slot that offers the search, so the card's "use as reference" lands there.
        Assert.Equal(ImageStepSlotKind.Body, blueprint.Slots.First(OffersAppImageSearch).SlotKind);
    }

    /// <summary>A location container's step has no per-character slots, so its "use as reference" still routes to the
    /// location slot — the B-160 flow is unchanged by the body search.</summary>
    [Fact]
    public void AssetCreate_WithoutASubject_TheFirstAppImageSlotIsTheLocation()
    {
        var blueprint = ImageStepBlueprintFactory.ForAssetCreate();

        Assert.Equal(ImageStepSlotKind.Location, blueprint.Slots.First(OffersAppImageSearch).SlotKind);
    }

    /// <summary>The pack-identity composition's Body tab offers the same search; its host states the Location target
    /// for its own "use as reference", so the step's order cannot re-route that command.</summary>
    [Fact]
    public void PackIdentityComposition_BodySlotOffersTheAppImageSearch()
    {
        var blueprint = ImageStepBlueprintFactory.ForPackIdentityComposition(Cast);

        // One Body slot per cast member, and every one of them offers the search.
        var bodies = blueprint.Slots.Where(candidate => candidate.SlotKind == ImageStepSlotKind.Body).ToList();
        Assert.NotEmpty(bodies);
        Assert.All(bodies, body => Assert.Contains(ImageStepReferenceSourceKind.AppImage, body.AllowedSources));
    }

    private static bool OffersAppImageSearch(ImageStepSlotBlueprint slot) =>
        slot.AllowedSources.Contains(ImageStepReferenceSourceKind.AppImage);

    /// <summary>
    /// A pack carries faces and bodies and nothing else, so the wardrobe and location slots must not offer it: an
    /// option the source cannot satisfy is a control the operator can never use.
    /// </summary>
    [Theory]
    [InlineData(ImageStepSlotKind.Wardrobe)]
    [InlineData(ImageStepSlotKind.Location)]
    public void AssetCreate_DoesNotOfferThePackForWardrobeOrLocation(ImageStepSlotKind slotKind)
    {
        var slot = ImageStepBlueprintFactory.ForAssetCreate(Becky).Slots
            .Single(candidate => candidate.SlotKind == slotKind);

        Assert.DoesNotContain(ImageStepReferenceSourceKind.IdentityPackAsset, slot.AllowedSources);
    }

    /// <summary>
    /// The edit workspace's STEP declares the SAME element set as the composition: per character a FACE and a BUILD,
    /// both able to come from that character's approved identity pack, plus a wardrobe, and frame-wide a location and a
    /// POSE.
    ///
    /// <para>
    /// The face slot was deliberately absent before 2026-10-15 (B-147 D5) because the workspace's own Identity tab
    /// binds detected people to pack faces. That tab is a SEPARATE run, and the operator asked for the edit's
    /// reference set to match the composition's — so the slot is declared, and this test now holds the parity rather
    /// than the absence. The build acceptance is the part of the earlier fix that stays.
    /// </para>
    /// </summary>
    [Fact]
    public void EditElements_DeclaresTheSameElementsAsTheComposition()
    {
        var blueprint = ImageStepBlueprintFactory.ForEditElements(Cast);
        var composition = ImageStepBlueprintFactory.ForPackIdentityComposition(Cast);

        Assert.Equal(
            composition.Slots.Select(slot => slot.SlotKind),
            blueprint.Slots.Select(slot => slot.SlotKind));

        // The FACE is declared FIRST for every character: the ordinal is request data and the first reference anchors
        // the frame, so identity is placed before the build that follows it.
        Assert.Equal(ImageStepSlotKind.Face, blueprint.Slots[0].SlotKind);
        Assert.All(
            blueprint.Slots.Where(slot => slot.SlotKind == ImageStepSlotKind.Face),
            face =>
            {
                Assert.Contains(ImageStepReferenceSourceKind.IdentityPackAsset, face.AllowedSources);
                Assert.Contains(ImageStepReferenceSourceKind.ApprovedSceneAsset, face.AllowedSources);
                Assert.Contains(ImageStepReferenceSourceKind.ScratchImage, face.AllowedSources);
            });

        var bodies = blueprint.Slots.Where(slot => slot.SlotKind == ImageStepSlotKind.Body).ToList();
        Assert.NotEmpty(bodies);
        Assert.All(bodies, body => Assert.Contains(ImageStepReferenceSourceKind.IdentityPackAsset, body.AllowedSources));

        // The pose is frame-wide and comes from the library's own skeletons, exactly as the composition declares it.
        var pose = blueprint.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Pose);
        Assert.Equal([ImageStepReferenceSourceKind.PoseLibrarySkeleton], pose.AllowedSources);
        Assert.Null(pose.ActorKey);

        // …and the pack is NOT offered where it cannot supply anything: a pack carries faces and builds only.
        Assert.All(
            blueprint.Slots.Where(slot => slot.SlotKind == ImageStepSlotKind.Wardrobe),
            wardrobe => Assert.DoesNotContain(ImageStepReferenceSourceKind.IdentityPackAsset, wardrobe.AllowedSources));
    }

    /// <summary>
    /// A location is a container of accepted views (four elevations, an interior), so its slot carries a LIST: binding
    /// Front and Left together is how one building stays the same building across angles. EVERY blueprint that declares
    /// a location slot opts in — a host that offered one view while another offered several would be the drift this
    /// factory exists to prevent.
    /// </summary>
    [Fact]
    public void EveryBlueprintWithALocationSlot_AcceptsMoreThanOneView()
    {
        var blueprints = new (string Name, ImageStepBlueprint Blueprint)[]
        {
            ("ProductionStudio", ImageStepBlueprintFactory.ForProductionStudio(Cast)),
            ("AssetCreate", ImageStepBlueprintFactory.ForAssetCreate(Becky)),
            ("PackIdentityComposition", ImageStepBlueprintFactory.ForPackIdentityComposition(Cast)),
            ("EditElements", ImageStepBlueprintFactory.ForEditElements(Cast))
        };

        foreach (var (name, blueprint) in blueprints)
        {
            var slot = blueprint.Slots.Single(candidate => candidate.SlotKind == ImageStepSlotKind.Location);

            Assert.True(slot.AllowsMultiple, $"{name} declares a single-valued location slot.");
        }
    }

    /// <summary>
    /// With no character picked there is nobody to take a face or build from, so the asset creator declares only the
    /// frame-wide elements. Picking a character is what DECLARES the per-character tabs, which is why the selector sits
    /// above them rather than beside them.
    /// </summary>
    [Fact]
    public void AssetCreate_DeclaresNoPerCharacterSlotsWithoutASubject()
    {
        var blueprint = ImageStepBlueprintFactory.ForAssetCreate();

        Assert.Equal(
            [ImageStepSlotKind.Location, ImageStepSlotKind.Pose],
            blueprint.Slots.Select(slot => slot.SlotKind));
    }

    /// <summary>
    /// Every slot kind a blueprint can declare must be fillable by the composer, so the picker's asset-type mapping
    /// has to cover it. A slot kind with no mapping would render an unfillable control.
    /// </summary>
    [Fact]
    public void EverySlotKindUsedByAFactory_HasAPickerAssetType()
    {
        foreach (var blueprint in AllBlueprints())
        {
            foreach (var slot in blueprint.Slots.Where(slot =>
                slot.AllowedSources.Contains(ImageStepReferenceSourceKind.ApprovedSceneAsset)))
            {
                var assetType = slot.SlotKind switch
                {
                    ImageStepSlotKind.Face => SceneAssetType.CharacterFace,
                    ImageStepSlotKind.Body => SceneAssetType.CharacterBody,
                    ImageStepSlotKind.Wardrobe => SceneAssetType.Wardrobe,
                    ImageStepSlotKind.Location => SceneAssetType.Location,
                    ImageStepSlotKind.CharacterPose => SceneAssetType.CharacterPose,
                    _ => (SceneAssetType?)null
                };

                Assert.True(assetType.HasValue, $"Slot kind '{slot.SlotKind}' offers an approved asset but has no picker type.");
            }
        }
    }

    /// <summary>A pose asset is a SceneAsset, so the new type must be APPENDED - existing rows persist the name.</summary>
    [Fact]
    public void CharacterPoseAssetType_IsAppended()
    {
        Assert.Equal(9, (int)SceneAssetType.CharacterPose);
        Assert.Equal(8, (int)SceneAssetType.Character);
    }

    /// <summary>
    /// The Composition step binds each character's face and build from that character's APPROVED identity PACK, which
    /// is where those references actually live: measured in the dev store 2026-10-02, Becky holds an approved
    /// BodyComplete pack with 5 faces and 12 builds, while ZERO character-owned face/body scene assets carry an
    /// approved usable image. Declaring only <c>ApprovedSceneAsset</c> left the Body tab with a dropdown that lists
    /// nothing, and no Face tab at all (reported live 2026-10-02: "2.1 should allow for picking becky face and body
    /// but it says no approved build reference exists for this character yet"). Same defect the LoRA cell and the asset
    /// creator were fixed for; this is the host that was still missing it.
    /// </summary>
    [Theory]
    [InlineData(ImageStepSlotKind.Face)]
    [InlineData(ImageStepSlotKind.Body)]
    public void PackIdentityComposition_CanBindItsFaceAndBodyFromTheCharacterPack(ImageStepSlotKind slotKind)
    {
        var slot = ImageStepBlueprintFactory.ForPackIdentityComposition(Cast).Slots
            .Single(candidate => candidate.SlotKind == slotKind && candidate.ActorKey == Becky.ActorKey);

        Assert.Contains(ImageStepReferenceSourceKind.IdentityPackAsset, slot.AllowedSources);
        Assert.Equal(Becky.ActorKey, slot.ActorKey);
    }

    /// <summary>
    /// The face is declared before the build for every character: the ordinal is request data and the first reference
    /// anchors the frame, so the identity is what the model places before the build that follows it.
    /// </summary>
    [Fact]
    public void PackIdentityComposition_DeclaresTheFaceBeforeTheBuild()
    {
        var slots = ImageStepBlueprintFactory.ForPackIdentityComposition(Cast).Slots;

        Assert.Equal(
            [
                ImageStepSlotKind.Face, ImageStepSlotKind.Body, ImageStepSlotKind.Wardrobe,
                ImageStepSlotKind.Face, ImageStepSlotKind.Body, ImageStepSlotKind.Wardrobe,
                ImageStepSlotKind.Location, ImageStepSlotKind.Prop, ImageStepSlotKind.Pose
            ],
            slots.Select(slot => slot.SlotKind));
    }

    /// <summary>
    /// A prop is an object the operator ADDS to the frame: scene-level, several allowed, and never required — a
    /// composition with no props must not be blocked, and a prop belongs to nobody in particular.
    /// </summary>
    [Fact]
    public void PropSlot_IsSceneLevelMultiValuedAndNeverRequired_OnBothSurfaces()
    {
        var blueprints = new (string Name, ImageStepBlueprint Blueprint)[]
        {
            ("Composition", ImageStepBlueprintFactory.ForPackIdentityComposition(Cast)),
            ("Edit", ImageStepBlueprintFactory.ForEditElements(Cast))
        };

        foreach (var (name, blueprint) in blueprints)
        {
            var props = blueprint.Slots.Where(slot => slot.SlotKind == ImageStepSlotKind.Prop).ToList();

            Assert.Single(props);
            var prop = props[0];
            Assert.Null(prop.ActorKey);
            Assert.True(prop.AllowsMultiple, $"{name} declares a single-valued prop slot.");
            Assert.False(prop.Required, $"{name} makes the prop slot required, so a frame with no props could not render.");

            // A prop is picked from approved props, and from the app's own rendered images — the same pair a location
            // offers, because a prop the operator made in the app is a legitimate reference for an object.
            Assert.Contains(ImageStepReferenceSourceKind.ApprovedSceneAsset, prop.AllowedSources);
            Assert.Contains(ImageStepReferenceSourceKind.AppImage, prop.AllowedSources);
            Assert.DoesNotContain(ImageStepReferenceSourceKind.IdentityPackAsset, prop.AllowedSources);
        }
    }

    /// <summary>A prop names a character only when the operator says whose it is, so the slot kind must allow both.</summary>
    [Fact]
    public void PropSlot_MayOrMayNotNameACharacter()
    {
        Assert.Equal(
            ImageStepActorKeyRequirement.Optional,
            ImageStepSlotBlueprint.ActorKeyRequirementFor(ImageStepSlotKind.Prop));

        // Both shapes are accepted: scene-level, and addressed to a character (an object someone is holding).
        var sceneLevel = new ImageStepSlotBlueprint(
            ImageStepSlotKind.Prop, ImageStepSlotPrefill.None, [ImageStepReferenceSourceKind.ApprovedSceneAsset]);
        var owned = new ImageStepSlotBlueprint(
            ImageStepSlotKind.Prop, ImageStepSlotPrefill.None, [ImageStepReferenceSourceKind.ApprovedSceneAsset],
            ActorKey: "p0");

        sceneLevel.Validate();
        owned.Validate();
    }

    /// <summary>A pack carries faces and builds and nothing else, so the shared elements must not offer it.</summary>
    [Theory]
    [InlineData(ImageStepSlotKind.Wardrobe)]
    [InlineData(ImageStepSlotKind.Location)]
    [InlineData(ImageStepSlotKind.Pose)]
    [InlineData(ImageStepSlotKind.Prop)]
    public void PackIdentityComposition_DoesNotOfferThePackForSharedElements(ImageStepSlotKind slotKind)
    {
        var slot = ImageStepBlueprintFactory.ForPackIdentityComposition(Cast).Slots
            .First(candidate => candidate.SlotKind == slotKind);

        Assert.DoesNotContain(ImageStepReferenceSourceKind.IdentityPackAsset, slot.AllowedSources);
    }

    /// <summary>
    /// A body view is composed through the SAME step as every other surface, so it declares the elements the asset
    /// manager's image composition offers — Face, Body, Wardrobe and Pose. The face and body read from the character's
    /// approved pack, the same store the body render conditions identity and build from; the wardrobe is a reference
    /// image the render wears, from the pack or from an image the app already holds.
    /// </summary>
    [Fact]
    public void BodyView_DeclaresTheFaceBodyAndPoseSlotsFromThePack()
    {
        var blueprint = ImageStepBlueprintFactory.ForBodyView(Becky);

        Assert.Equal(ImageStepKind.BodyView, blueprint.StepKind);
        Assert.Equal(
            [ImageStepSlotKind.Face, ImageStepSlotKind.Body, ImageStepSlotKind.Wardrobe, ImageStepSlotKind.Pose],
            blueprint.Slots.Select(slot => slot.SlotKind));

        foreach (var slotKind in new[] { ImageStepSlotKind.Face, ImageStepSlotKind.Body })
        {
            var slot = blueprint.Slots.Single(candidate => candidate.SlotKind == slotKind);
            Assert.Equal([ImageStepReferenceSourceKind.IdentityPackAsset], slot.AllowedSources);
            Assert.Equal(Becky.ActorKey, slot.ActorKey);
            Assert.False(slot.Required);
        }

        // The wardrobe tab the operator asked for, with the sources the render can actually resolve: a pack wardrobe
        // asset, an APPROVED wardrobe asset of the library, or an image the app holds.
        var wardrobe = blueprint.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Wardrobe);
        Assert.Equal(
            [
                ImageStepReferenceSourceKind.IdentityPackAsset,
                ImageStepReferenceSourceKind.ApprovedSceneAsset,
                ImageStepReferenceSourceKind.AppImage
            ],
            wardrobe.AllowedSources);
        Assert.Equal(Becky.ActorKey, wardrobe.ActorKey);
        Assert.False(wardrobe.Required);

        var pose = blueprint.Slots.Single(slot => slot.SlotKind == ImageStepSlotKind.Pose);
        Assert.Equal([ImageStepReferenceSourceKind.PoseLibrarySkeleton], pose.AllowedSources);
        Assert.False(pose.Required);
    }
}
