using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// 2026-12-02 (THE STAGING IS DATA): an act is a KIND of act; the position and the state of dress are staging. These
/// proofs pin the reading the act contract takes from data — the frame's position table filtered by the place's
/// surfaces, and the exposure between them capped by the place's undress limit — so the act's own mechanics never have
/// to carry a picture again.
/// </summary>
public sealed class ActStagingTests
{
    private static readonly string[] BedAndFloor = ["bed", "floor"];
    private static readonly string[] FloorOnly = ["floor"];

    [Fact]
    public void ClothedGrind_KeepsTheClothAtTheContact_AndMayFreeHim()
    {
        var staging = Select("act.grind.through-cloth", FloorOnly, "partial");

        Assert.NotNull(staging);
        Assert.Equal("cloth", staging!.Exposure);
        // The one escalation the clothed rung may show: the trousers come open, her cloth stays at the contact.
        Assert.Contains("free his cock", staging.Step, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("inside", staging.Step, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BareGrind_IsSkinAtTheContact_AndNeverThePenetrationThatFollows()
    {
        var staging = Select("act.grind.bare", BedAndFloor, "partial");

        Assert.NotNull(staging);
        Assert.Equal("bare", staging!.Exposure);
        Assert.Contains("neither of them gets inside the other", staging.Step, StringComparison.OrdinalIgnoreCase);
        // Bare is not "both naked": the clothes can stay on everywhere else.
        Assert.Contains("stays on", staging.Step, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BareGrind_IsBareEvenWhereFullNudityIsAllowed()
    {
        // The bare rung is skin at the contact, not an undressing act: a room that allows full nudity does not turn 2e
        // into an undressed act.
        var staging = Select("act.grind.bare", BedAndFloor, "full");

        Assert.NotNull(staging);
        Assert.Equal("bare", staging!.Exposure);
    }

    /// <summary>
    /// D-179 (2026-12-04, session <c>c8bc01b4</c> step 18): the bare clause listed "a drag, a seam or a length of him"
    /// and the writer echoed the last one back ("the length of him") on every attempt. The instruction is positive only —
    /// name the bodies — with no quotable anti-example.
    /// </summary>
    [Fact]
    public void TheBareClause_NamesTheBodies_WithoutAQuotableAntiExample()
    {
        var clause = ActStaging.Clause(
            new StagingChoice("on-her-back", "either", "on her back beneath him", "bare", Step: null));

        Assert.Contains("his cock", clause, StringComparison.Ordinal);
        Assert.Contains("her pussy", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("length of him", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("a drag", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("a seam", clause, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Penetration_NeedsSkinAtTheContact_NotFullNudity()
    {
        // Penetration requires skin at the contact, not that they took everything off: "pants down, dress hiked up" is
        // the operator's own reading of the room's undress rule.
        var staging = Select("act.penetrative.missionary", BedAndFloor, "full");

        Assert.NotNull(staging);
        Assert.Equal("bare", staging!.Exposure);
    }

    [Fact]
    public void TheRegisterChoosesThePosition_NotANewAct()
    {
        // Two registers of the same bare grind, same room: the picture differs, the act does not.
        var performative = Select("act.grind.bare", BedAndFloor, "partial", "performative");
        var hesitant = Select("act.grind.bare", BedAndFloor, "partial", "hesitant");
        var hungry = Select("act.grind.bare", BedAndFloor, "partial", "hungry");

        Assert.NotNull(performative);
        Assert.NotNull(hesitant);
        Assert.NotNull(hungry);
        Assert.Equal("Cowgirl", performative!.Position);
        Assert.Equal("her", performative.Control);
        Assert.Equal("Missionary", hesitant!.Position);
        Assert.Equal("either", hesitant.Control);
        // Chair Straddle and Seated Lap need a seat, which this room does not have: the hungry register takes the
        // closest contact the room can host rather than a position it cannot.
        Assert.Equal("Cowgirl", hungry!.Position);
        Assert.NotEqual(performative.Position, hesitant.Position);
    }

    [Fact]
    public void ThePositionIsOneTheRoomCanActuallyHost()
    {
        // A wall-only place cannot host a bed or a floor position: every candidate must name a surface the room has.
        var staging = Select("act.grind.bare", ["wall"], "partial");

        Assert.NotNull(staging);
        var rule = FrameBands.Positions.Single(position => position.Key == staging!.Position);
        Assert.Contains("wall", rule.Surfaces);
    }

    [Fact]
    public void WarmUpRungs_GetNoStaging()
    {
        // 1c (a kiss) belongs to no finish-bearing family by design; staging is not invented for it.
        Assert.Null(ActStaging.Select(Payload("act.kiss"), BedAndFloor, "partial", registerKind: null));
    }

    [Fact]
    public void WithoutSurfaces_NoStagingIsInvented()
    {
        Assert.Null(ActStaging.Select(Payload("act.grind.bare"), placeSurfaces: null, "partial", registerKind: null));
        Assert.Null(ActStaging.Select(Payload("act.grind.bare"), placeSurfaces: [], "partial", registerKind: null));
        Assert.Null(ActStaging.Select(Payload("act.grind.bare"), brief: null, registerKind: null));
    }

    [Fact]
    public void TheClause_NamesTheStagingAndKeepsTheBeatInIt()
    {
        var staging = ActStaging.Select(Payload("act.grind.bare"), BedAndFloor, "partial", "performative");
        var clause = ActStaging.Clause(staging!);

        Assert.StartsWith("Staged: astride him, facing him.", clause, StringComparison.Ordinal);
        Assert.Contains("She sets the rhythm.", clause, StringComparison.Ordinal);
        Assert.Contains("bare skin at the point of contact", clause, StringComparison.Ordinal);
        Assert.EndsWith("Stay in that staging for the beat.", clause, StringComparison.Ordinal);
    }

    /// <summary>
    /// 2026-12-08 (session a68df937 step 16): the verifier promotes a missed clause that quotes "Staged:" to the HARD
    /// Staging class. The staging must therefore be several clauses — the position is the one the hard class judges, and
    /// the transition / control / body naming / stay are ordinary repairable must-includes — so a model that finds only
    /// the body naming missing cannot refuse an act whose position was staged.
    /// </summary>
    [Fact]
    public void TheStagingClauses_SeparateThePositionFromTheOtherInstructions()
    {
        var staging = ActStaging.Select(
            Payload("act.penetrative.lap"),
            ["bed", "floor", "wall", "bench"],
            "full",
            "hesitant",
            entryId: "act.penetrative.lap");

        Assert.NotNull(staging);
        var clauses = ActStaging.Clauses(staging!);
        var position = Assert.Single(clauses, clause => clause.StartsWith("Staged:", StringComparison.Ordinal));
        Assert.StartsWith("Staged: ", position, StringComparison.Ordinal);
        Assert.DoesNotContain("Name what is touching what", position, StringComparison.Ordinal);
        Assert.Contains(clauses, clause => clause.Contains("Get them into it", StringComparison.Ordinal));
        Assert.Contains(clauses, clause => clause.Contains("Name what is touching what", StringComparison.Ordinal));
        Assert.Contains(clauses, clause => clause == "Stay in that staging for the beat.");
        // The joined form still reads exactly as the one-line clause the model used to see.
        Assert.Equal(string.Join(' ', clauses), ActStaging.Clause(staging));
    }

    [Fact]
    public void TheStagingClauses_ARepeatedActInTheSameStaging_ContinuesInsteadOfAskingForTheMove()
    {
        var staging = ActStaging.Select(
            Payload("act.penetrative.lap"),
            ["bed", "floor", "wall", "bench"],
            "full",
            "hesitant",
            entryId: "act.penetrative.lap");

        Assert.NotNull(staging);
        var clauses = ActStaging.Clauses(staging!, continuesInStaging: true);
        Assert.Contains(ActStaging.StagingContinuationClause, clauses);
        Assert.DoesNotContain(clauses, clause => clause.Contains("Get them into it", StringComparison.Ordinal));
        Assert.Equal(string.Join(' ', clauses), ActStaging.Clause(staging!, continuesInStaging: true));
    }

    [Fact]
    public void TheBareGrind_DeclaresTheExposureCap_NotAStrippingOrder()
    {
        var him = Wardrobe("him", ("trousers", GarmentWearState.Worn), ("boxers", GarmentWearState.Worn));
        var her = Wardrobe("her", ("dress", GarmentWearState.Worn), ("panties", GarmentWearState.Worn));

        var staging = ActStaging.Select(Payload("act.grind.bare"), BedAndFloor, "partial", "hungry", him, her);

        Assert.NotNull(staging);
        Assert.Equal("bare", staging!.Exposure);
        Assert.Contains(staging.Garments!, a => a.FactType == "garment-adjusted" && a.Article == "trousers");
        Assert.Contains(staging.Garments!, a => a.FactType == "garment-adjusted" && a.Article == "panties");
        // D-192 (operator, 2026-12-05): the wardrobe line is the exposure CAP ("open"), not a removal. The dress is
        // moved aside; the prose may not take it off while the staging records it adjusted.
        Assert.Contains(staging.Garments!, a => a.FactType == "garment-adjusted" && a.Article == "dress");
        Assert.DoesNotContain(staging.Garments!, a => a.FactType == "garment-removed" && a.Article == "dress");
        var clause = ActStaging.Clause(staging);
        Assert.Contains("bare skin at the point of contact", clause, StringComparison.Ordinal);
        Assert.Contains(StagingGarments.ClausePrefix, clause, StringComparison.Ordinal);
        Assert.Contains("dress is moved to open and is not removed", clause, StringComparison.Ordinal);
        Assert.Contains("panties are moved to pulled aside and are not removed", clause, StringComparison.Ordinal);
    }

    [Fact]
    public void TheLapAct_IsStagedInALap_NotOnHerBack()
    {
        // D-192 (session abb4649d step 25): the act's own id names the position. The lap act must be a lap even when the
        // register would otherwise prefer another arrangement.
        var staging = ActStaging.Select(
            Payload("act.penetrative.lap"),
            ["seat"],
            "full",
            "hesitant",
            him: null,
            her: null,
            entryId: "act.penetrative.lap");

        Assert.NotNull(staging);
        Assert.Equal("Seated Lap", staging!.Position);
        Assert.Equal("her", staging.Control);
        Assert.DoesNotContain("back", staging.Hint, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheProneAct_IsStagedProne_NotMissionary()
    {
        // D-427 (session 8adaf99c step 9): the act's id carried "prone" but ChooseForAct had no mapping, so it fell to
        // Missionary ("on her back") while the act contract said "On her front, lying face down". The hot tub has a
        // floor; Prone Bone is allowed there. The staging must not tell the writer to put her on her back.
        var staging = ActStaging.Select(
            Payload("act.penetrative.prone"),
            ["water", "ledge", "floor"],
            "full",
            registerKind: null,
            entryId: "act.penetrative.prone");

        Assert.NotNull(staging);
        Assert.Equal("Prone Bone", staging!.Position);
        Assert.Contains("front", staging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("on her back", staging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("his cock, her pussy", ActStaging.Clause(staging), StringComparison.Ordinal);
    }

    [Fact]
    public void TheBentOverAct_IsStagedBentOver_NotAstrideOrOnHerBack()
    {
        // D-492 (app session 933d9c50 step 27, 2026-12-19): the base act fell to Missionary ("on her back") and the
        // performative register to Cowgirl ("astride him, facing him", "She sets the rhythm"), while the act's own
        // body says she is on her feet, bent over, him behind her. The writer followed the act and the verifier failed
        // the contradictory Staged clause for three attempts.
        var surfaces = new[] { "water", "ledge", "floor" };

        var baseStaging = ActStaging.Select(
            Payload("act.penetrative.bent-over"),
            surfaces,
            "full",
            registerKind: null,
            entryId: "act.penetrative.bent-over");

        Assert.NotNull(baseStaging);
        Assert.Equal("Standing Rear Entry", baseStaging!.Position);
        Assert.Equal("him", baseStaging.Control);
        Assert.Contains("bent forward", baseStaging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("on her back", ActStaging.Clause(baseStaging), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("his cock, her pussy/cunt", ActStaging.Clause(baseStaging), StringComparison.Ordinal);

        var performative = ActStaging.Select(
            Payload("act.penetrative.bent-over.performative"),
            surfaces,
            "full",
            registerKind: "performative",
            entryId: "act.penetrative.bent-over.performative");

        Assert.NotNull(performative);
        Assert.Equal("Standing Rear Entry", performative!.Position);
        Assert.Equal("him", performative.Control);
        Assert.Contains("He sets the rhythm.", ActStaging.Clause(performative), StringComparison.Ordinal);
        Assert.DoesNotContain("astride", performative.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("She sets the rhythm", ActStaging.Clause(performative), StringComparison.Ordinal);
    }

    [Fact]
    public void TheStandingAct_IsStagedLifted_NotAstrideOrOnHerBack()
    {
        // D-493 (app session 933d9c50 step 39, 2026-12-19): act.penetrative.standing.performative staged Cowgirl
        // ("Staged: astride him, facing him.", "She sets the rhythm.") while the act's own body says she is lifted
        // against the wall, her feet off the floor. The writer followed the act and the verifier failed the Staged clause.
        var surfaces = new[] { "bed", "wall", "floor", "seat" };

        var baseStaging = ActStaging.Select(
            Payload("act.penetrative.standing"),
            surfaces,
            "full",
            registerKind: null,
            entryId: "act.penetrative.standing");

        Assert.NotNull(baseStaging);
        Assert.Equal("Suspended (Lifted)", baseStaging!.Position);
        Assert.Equal("him", baseStaging.Control);
        Assert.Contains("lifted off her feet", baseStaging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("astride", ActStaging.Clause(baseStaging), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("on her back", ActStaging.Clause(baseStaging), StringComparison.OrdinalIgnoreCase);

        var performative = ActStaging.Select(
            Payload("act.penetrative.standing.performative"),
            surfaces,
            "full",
            registerKind: "performative",
            entryId: "act.penetrative.standing.performative");

        Assert.NotNull(performative);
        Assert.Equal("Suspended (Lifted)", performative!.Position);
        Assert.Equal("him", performative.Control);
        Assert.Contains("He sets the rhythm.", ActStaging.Clause(performative), StringComparison.Ordinal);
        Assert.DoesNotContain("She sets the rhythm", ActStaging.Clause(performative), StringComparison.Ordinal);
    }

    [Fact]
    public void TheRideAct_IsStagedOnTop_InEveryRegister()
    {
        // D-493: the ride act is "her on top, astride him"; its id had no mapping, so the non-performative registers
        // fell to Missionary ("on her back") and told the writer a position the act contradicts.
        var surfaces = new[] { "bed", "wall", "floor", "seat" };
        foreach (var register in new[] { "hesitant", "hungry", "performative" })
        {
            var entryId = register == "hesitant"
                ? "act.penetrative.ride.hesitant"
                : "act.penetrative.ride." + register;
            var staging = ActStaging.Select(
                Payload(entryId),
                surfaces,
                "full",
                registerKind: register,
                entryId: entryId);

            Assert.NotNull(staging);
            Assert.Equal("Cowgirl", staging!.Position);
            Assert.Equal("her", staging.Control);
            Assert.Contains("astride him", staging.Hint, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("She sets the rhythm.", ActStaging.Clause(staging), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheLegsUpAct_IsStagedLegsRaised_NotFlatOnHerBack()
    {
        // D-493: "lying on her back, her legs up and back, him deep" must not fall to Missionary/Cowgirl.
        var surfaces = new[] { "bed", "wall", "floor", "seat" };
        foreach (var register in new[] { "hesitant", "performative" })
        {
            var entryId = "act.penetrative.legs-up." + register;
            var staging = ActStaging.Select(
                Payload(entryId),
                surfaces,
                "full",
                registerKind: register,
                entryId: entryId);

            Assert.NotNull(staging);
            Assert.Equal("Butterfly (Legs Raised)", staging!.Position);
            Assert.Equal("him", staging.Control);
            Assert.Contains("legs up", staging.Hint, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("astride", ActStaging.Clause(staging), StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void ThePoundingAct_IsNeverStagedWithHerOnTop()
    {
        // D-493: act.penetrative.pounding is a PACE ("in any position except her on top, he is the one driving into
        // her"); the performative register used to fall to Cowgirl ("She sets the rhythm"), the one position the act
        // forbids. Every register now stages a him-controlled position.
        var surfaces = new[] { "bed", "wall", "floor", "seat" };
        foreach (var register in new[] { "hesitant", "hungry", "performative" })
        {
            var entryId = "act.penetrative.pounding." + register;
            var staging = ActStaging.Select(
                Payload(entryId),
                surfaces,
                "full",
                registerKind: register,
                entryId: entryId);

            Assert.NotNull(staging);
            Assert.Equal("him", staging!.Control);
            Assert.NotEqual("Cowgirl", staging.Position);
            Assert.NotEqual("Reverse Cowgirl", staging.Position);
            Assert.NotEqual("Amazon", staging.Position);
            Assert.DoesNotContain("astride", staging.Hint, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("She sets the rhythm", ActStaging.Clause(staging), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheBareGrind_WithTheWardrobeAlreadyBare_DeclaresNothing()
    {
        var him = Wardrobe("him", ("trousers", GarmentWearState.Removed), ("boxers", GarmentWearState.Removed));
        var her = Wardrobe("her", ("dress", GarmentWearState.Adjusted), ("panties", GarmentWearState.Adjusted));

        var staging = ActStaging.Select(Payload("act.grind.bare"), BedAndFloor, "partial", "hungry", him, her);

        Assert.NotNull(staging);
        Assert.Equal("bare", staging!.Exposure);
        Assert.Empty(staging.Garments!);
        Assert.DoesNotContain(StagingGarments.ClausePrefix, ActStaging.Clause(staging), StringComparison.Ordinal);
    }

    [Fact]
    public void TheBareGrind_WithNoGarmentRecorded_DeclaresNothingAndNeverInventsClothing()
    {
        var staging = ActStaging.Select(Payload("act.grind.bare"), BedAndFloor, "partial", "hungry");

        Assert.NotNull(staging);
        Assert.Equal("bare", staging!.Exposure);
        Assert.Empty(staging.Garments!);
        Assert.Null(staging.GarmentClause);
    }

    [Fact]
    public void ARemovedGarmentClause_SaysItComesOffAndMustBeShownOnThePage()
    {
        var him = Wardrobe("him", ("trousers", GarmentWearState.Worn));
        var her = Wardrobe("her", ("dress", GarmentWearState.Worn));
        var staging = ActStaging.Select(Payload("act.grind.bare"), BedAndFloor, "partial", "hungry", him, her);

        Assert.NotNull(staging);
        // The bare act only moves the articles aside; the removal wording is the undress act's declared transition.
        var undress = ActStaging.Select(Payload("act.undress"), BedAndFloor, "full", "hungry", him, her);
        Assert.NotNull(undress);
        var clause = ActStaging.Clause(undress!);
        Assert.Contains(StagingGarments.ClausePrefix, clause, StringComparison.Ordinal);
        Assert.Contains("dress is taken off this beat - show it coming off on the page", clause, StringComparison.Ordinal);
        Assert.Contains("trousers are taken off this beat - show them coming off on the page", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("not removed", clause, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWardrobeClause_IsIndependentOfTheBaselineAndHasNoClauseAtTheTargetState()
    {
        var him = Wardrobe("him", ("trousers", GarmentWearState.Adjusted));
        var her = Wardrobe("her", ("dress", GarmentWearState.Adjusted), ("panties", GarmentWearState.Adjusted));
        var staging = ActStaging.Select(Payload("act.grind.bare"), BedAndFloor, "partial", "hungry", him, her);

        Assert.NotNull(staging);
        Assert.Empty(staging!.Garments!);
        Assert.Null(staging.GarmentClause);
        Assert.DoesNotContain(StagingGarments.ClausePrefix, ActStaging.Clause(staging), StringComparison.Ordinal);
    }

    private static CharacterWardrobe Wardrobe(string agent, params (string Article, GarmentWearState State)[] articles)
        => new(
            agent,
            articles.Select(article => new WornGarment(
                agent,
                article.Article,
                article.Article,
                AssetId: null,
                article.State,
                Detail: null,
                SinceStep: 0,
                EvidenceSpan: null)).ToList());

    [Fact]
    public void TheHerGrind_IsStagedOverHim_NotOnHerBack()
    {
        // D-243 (2026-12-08, session 2f921cd8 step 10): the act's own body says "keeping her over him; she is over him",
        // and the register fallback staged it "on her back beneath him" - the writer followed the act and the verifier
        // failed the staging for three attempts. The act's mechanics now name the position the way its id does.
        var payload = Payload("act.grind.her");
        var staging = ActStaging.Select(payload, BedAndFloor, "full", registerKind: null, entryId: "act.grind.her");

        Assert.NotNull(staging);
        Assert.Equal("Cowgirl", staging!.Position);
        Assert.Equal("her", staging.Control);
        Assert.DoesNotContain("back", staging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("bare", staging.Exposure);
        // The act's own mechanics must not say "naked": the bare exposure is underwear aside, not undressed.
        Assert.DoesNotContain("naked", payload.Mechanics!.Body!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheClothedGrind_IsStagedStanding_NotOnTheBed()
    {
        // D-250 (2026-12-08, session 090d789d step 10): the through-cloth's own body says "her hips pushed into his" -
        // a standing clothed grind - but the fallback staged it "on her back beneath him ... the fall onto the bed" in a
        // facade scene whose mustNot forbids leaving the shared space. The writer resolved the contradiction by moving
        // the pair to the potting shed. The standing staging needs no bed, so the shared-space clause is satisfiable.
        var payload = Payload("act.grind.through-cloth");
        var staging = ActStaging.Select(
            payload,
            ["floor", "wall", "seat"],
            "partial",
            registerKind: null,
            entryId: "act.grind.through-cloth");

        Assert.NotNull(staging);
        Assert.Equal("Standing", staging!.Position);
        Assert.DoesNotContain("back", staging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("cloth", staging.Exposure);
        Assert.DoesNotContain("bed", ActStaging.Clause(staging), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// D-285 (2026-12-09, session a3290526 step 9): `act.manual.her`'s body says "on her back OR braced against him";
    /// on a bench the braced version is the act's own position. The staging used to offer only the bed version, and the
    /// writer's bench staging failed the hard Staged: clause for three attempts.
    /// </summary>
    [Fact]
    public void TheManualAct_OnABench_StagesTheBracedVariantTheActNames()
    {
        var staging = Select("act.manual.her", ["bench", "tree", "floor", "wall"], "full");

        Assert.NotNull(staging);
        Assert.Equal("Seated Braced", staging!.Position);
        Assert.Contains("bench", staging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("in front of her", staging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("on her back", staging.Hint, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheManualAct_OnABed_KeepsTheOnHerBackVariant()
    {
        var staging = Select("act.manual.her", ["bed", "floor", "wall"], "full");

        Assert.NotNull(staging);
        Assert.Equal("Missionary", staging!.Position);
        Assert.Contains("on her back", staging.Hint, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("act.manual.him", null)]
    [InlineData("act.manual.him.hesitant", "hesitant")]
    [InlineData("act.manual.him.hungry", "hungry")]
    [InlineData("act.manual.him.performative", "performative")]
    public void ManualOnHim_UsesItsOwnPosition_ForEveryRegisterAndSupportedSurface(string id, string? register)
    {
        var payload = Payload(id);
        Assert.Contains("sits or kneels at his hip", payload.Mechanics!.Body!, StringComparison.OrdinalIgnoreCase);

        foreach (var surface in new[] { "floor", "seat", "bench", "bed" })
        {
            var staging = ActStaging.Select(payload, [surface], "full", register, entryId: id);
            Assert.NotNull(staging);
            Assert.Equal("At His Hip", staging!.Position);
            Assert.Contains("sits or kneels at his hip", staging.Hint, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("on her back", staging.Hint, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void ManualOnHim_WithoutASupportedSurface_DoesNotStageAContradictoryPosition()
    {
        var staging = ActStaging.Select(Payload("act.manual.him"), ["wall"], "full", "hesitant",
            entryId: "act.manual.him");

        Assert.Null(staging);
    }

    /// <summary>
    /// D-293 (2026-12-10, session `b7ed8b7b` step 18): `act.oral.mutual`'s body says "one over the other, or both of them
    /// on their sides, mouths busy at once"; the family-level table chose "Seated Braced" (him in front of her between her
    /// knees) because it merely hosted "oral". The writer followed the act, the hard `Staged:` clause refused it for three
    /// attempts and the step failed. Mutual oral has one honest position and it is the mutual one.
    /// </summary>
    [Fact]
    public void TheMutualOralAct_IsStagedMutual_NotInAOneWayPosition()
    {
        var staging = Select("act.oral.mutual", ["bench", "tree", "floor", "wall"], "full");

        Assert.NotNull(staging);
        Assert.Equal("69 (Mutual Oral)", staging!.Position);
        Assert.Equal("either", staging.Control);
        Assert.DoesNotContain("between her knees", staging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("mouth", staging.Hint, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("his mouth and her mouth", ActStaging.Clause(staging), StringComparison.Ordinal);
    }

    /// <summary>
    /// D-293: the mirror of the same defect. "Face-Sitting"/"Seated Braced" are positions where HE gives and SHE receives;
    /// neither is honest for `act.oral.him`. The table has no position for her on her knees, so the engine emits no staging
    /// line rather than one that contradicts the act ("no staging line is better than a lie").
    /// </summary>
    [Fact]
    public void TheOralOnHim_IsNotStagedInAReceivingPosition()
    {
        var staging = Select("act.oral.him", ["bench", "tree", "floor", "wall"], "full");

        Assert.Null(staging);
    }

    /// <summary>
    /// D-285: the body-words clause names THIS act's contact. The generic list (his cock, her pussy, the hand, the mouth)
    /// named organs that are not in a manual act, and the writer answered "his fingers found her" - refused on the body's
    /// word three times.
    /// </summary>
    [Fact]
    public void TheBodyWords_NameTheActsOwnContact_NotAGenericOrganList()
    {
        var manual = Select("act.manual.her", ["bench", "floor", "wall"], "full");
        Assert.NotNull(manual);
        var manualClause = ActStaging.Clause(manual!);
        Assert.Contains("her pussy", manualClause, StringComparison.Ordinal);
        Assert.Contains("her clit", manualClause, StringComparison.Ordinal);
        Assert.DoesNotContain("his cock", manualClause, StringComparison.Ordinal);

        var penetrative = Select("act.penetrative.missionary", ["bed", "floor", "wall"], "full");
        Assert.NotNull(penetrative);
        Assert.Contains("his cock, her pussy", ActStaging.Clause(penetrative!), StringComparison.Ordinal);

        var oral = Select("act.oral.her", ["bed", "floor", "wall"], "full");
        Assert.NotNull(oral);
        Assert.Equal("On Her Back (Oral)", oral!.Position);
        var oralClause = ActStaging.Clause(oral);
        Assert.Contains("on her back", oralClause, StringComparison.Ordinal);
        Assert.Contains("his mouth and his tongue", oralClause, StringComparison.Ordinal);

        // D-380 (2026-12-14, session b1ed44a5 step 13): the undress (2b) has a staging line and must name its own
        // contact, not the generic organ list. The bare-skin/breast acts (2a/2d) publish no staging/naming clause at all
        // (ActStaging.Select returns null), so they are not made worse or better by the switch entry.
        var undress = Select("act.undress", ["bench", "floor", "wall"], "full");
        Assert.NotNull(undress);
        var undressClause = ActStaging.Clause(undress!);
        Assert.Contains("her hand, his cock, her breasts, her bare skin", undressClause, StringComparison.Ordinal);
        Assert.DoesNotContain("her pussy", undressClause, StringComparison.Ordinal);
    }

    [Fact]
    public void OtherInitiatedGrind_IsHisRhythm_TheBaseGrindIsHers()
    {
        var other = Select("act.grind.her.other.hungry", ["bench", "floor", "wall"], "full");
        Assert.NotNull(other);
        var otherClause = ActStaging.Clause(other!);
        Assert.Contains("He sets the rhythm.", otherClause, StringComparison.Ordinal);
        Assert.DoesNotContain("She sets the rhythm.", otherClause, StringComparison.Ordinal);

        var wife = Select("act.grind.her", ["bench", "floor", "wall"], "full");
        Assert.NotNull(wife);
        Assert.Contains("She sets the rhythm.", ActStaging.Clause(wife!), StringComparison.Ordinal);
    }

    private static StagingChoice? Select(
        string id,
        IReadOnlyList<string> surfaces,
        string undressLimit,
        string? registerKind = null)
        => ActStaging.Select(Payload(id), surfaces, undressLimit, registerKind);

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
