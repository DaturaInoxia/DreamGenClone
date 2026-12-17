using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// D-239 (2026-12-08, session deabdb94 step 15), superseding D-192's removal half: the operator's D-228 rule is the
/// contract's - a removal of a Worn or Adjusted garment is NOT a regression unless the contract's staging line says the
/// garment stays on; the page may undress further than the staging needs and the extractor records the removal. D-192's
/// filter kept a completed removal as a real regression, which contradicted the prompt and failed the step-15
/// wife.seek-attention beat (no staging line) on three attempts. The filter now drops the removal claim unless the
/// evidence quotes a stays-on staging; the Removed-shown-worn regression (D-228) is untouched.
/// </summary>
public sealed class WardrobeContinuityPromptTests
{
    [Fact]
    public void TheVerifier_AllowsARemovalTheStagingDidNotForbid()
    {
        var prompt = VerifierPromptTemplate.SystemPrompt;

        Assert.Contains("A removal of a Worn or Adjusted garment is otherwise NOT a regression", prompt, StringComparison.Ordinal);
        Assert.Contains("explicitly says the garment stays on", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("The list records the garment as Adjusted (D-192", prompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-382 (2026-12-15, session 1e56d413 step 3): the operator — the recorded wardrobe list is a BASELINE, not an
    /// allow-list; an actor may introduce clothing (swim trunks at the tub) and the new garment is recorded, not
    /// rejected. The only continuity rule is an unexplained change/replacement of the recorded wear.
    /// </summary>
    [Fact]
    public void TheVerifier_AllowsANewGarment_AndFlagsOnlyAnUnexplainedReplacement()
    {
        var prompt = VerifierPromptTemplate.SystemPrompt;

        Assert.DoesNotContain(
            "namedNotWorn: the SCENE shows a character WEARING a garment that is not in the",
            prompt,
            StringComparison.Ordinal);
        Assert.Contains("baseline, not a permission list", prompt, StringComparison.Ordinal);
        Assert.Contains("new garment the actor", prompt, StringComparison.Ordinal);
        Assert.Contains("REPLACED by a different garment", prompt, StringComparison.Ordinal);
        Assert.Contains("with no shown change and no logical explanation", prompt, StringComparison.Ordinal);
        Assert.Contains("swim trunks in one beat and random clothes in the next", prompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-382: a recorded wear replaced by different clothes with no explanation is the continuity regression the list
    /// protects; the D-239 removal filter must not drop it as an undressing removal.
    /// </summary>
    [Fact]
    public void AReplacementOfARecordedWear_IsNotDroppedByTheRemovalFilter()
    {
        var replacement = new VerificationViolation(
            "scene",
            VerificationClass.WardrobeContinuity,
            VerificationKinds.Evidence(
                VerificationKinds.WardrobeStateRegression,
                "the dark trunks are recorded Worn and the scene shows him in a suit with no explanation — the recorded "
                + "wear is replaced by different clothes"));

        Assert.False(WardrobeContinuityFilter.IsRemovalOfWornOrAdjustedNote(replacement));
        Assert.Single(WardrobeContinuityFilter.DropAdjustmentNotes([replacement]));
    }

    [Fact]
    public void AConsistentAdjustmentNote_IsNotAViolation()
    {
        // The measured false positive (session abb4649d step 33): the model's own evidence says the scene only moved the
        // lace aside and did not complete a removal, yet it put the note in the violations array.
        var note = new VerificationViolation(
            "scene",
            VerificationClass.WardrobeContinuity,
            VerificationKinds.Evidence(
                VerificationKinds.WardrobeStateRegression,
                "\"hooked her thumb into the lace and drew it to one side\" - the lace is recorded Worn; the scene moves it "
                + "aside but does not complete removal, so this is consistent; reported only if removal completed - see note"));

        Assert.True(WardrobeContinuityFilter.IsAdjustmentOnlyNote(note));
        Assert.Empty(WardrobeContinuityFilter.DropAdjustmentNotes([note]));
    }

    [Fact]
    public void ARemovalOfAWornGarment_IsNotARegression()
    {
        // The measured false positive (session deabdb94 step 15): the wife.seek-attention beat has no staging line, the
        // page removes the dress, and the model reported "the dress is recorded Adjusted (worn) and is fully removed
        // with no re-dress" on all three attempts.
        var regression = new VerificationViolation(
            "scene",
            VerificationClass.WardrobeContinuity,
            VerificationKinds.Evidence(
                VerificationKinds.WardrobeStateRegression,
                "\"she worked the dress down off her hips and stepped out of the crumple of it\" - the dress is recorded "
                + "Adjusted (worn) and is fully removed with no re-dress"));

        Assert.True(WardrobeContinuityFilter.IsRemovalOfWornOrAdjustedNote(regression));
        Assert.Empty(WardrobeContinuityFilter.DropAdjustmentNotes([regression]));
    }

    [Fact]
    public void ARemovalTheContractStagedAsClothed_IsStillARegression()
    {
        // The one removal the D-228 rule keeps: the contract's staging line explicitly said the garment stays on.
        var regression = new VerificationViolation(
            "scene",
            VerificationClass.WardrobeContinuity,
            VerificationKinds.Evidence(
                VerificationKinds.WardrobeStateRegression,
                "the contract's staging line says the dress stays on for the clothed act, and she removed it anyway - "
                + "the dress is recorded Worn"));

        Assert.False(WardrobeContinuityFilter.IsRemovalOfWornOrAdjustedNote(regression));
        Assert.Single(WardrobeContinuityFilter.DropAdjustmentNotes([regression]));
    }

    [Fact]
    public void AReDressAfterRemoval_IsATransitionNotARegression()
    {
        // D-208 (session 09608e39 step 15): the wife returns from the private room and takes her coat down and puts it
        // on. The verifier called it a regression and failed the return after three repairs; the operator: "she should
        // be allowed to put it on."
        var regression = new VerificationViolation(
            "scene",
            VerificationClass.WardrobeContinuity,
            VerificationKinds.Evidence(
                VerificationKinds.WardrobeStateRegression,
                "\"she took down the heavy coat and put it on over her shoulders\" - the coat is recorded as Removed and "
                + "the scene shows it worn again"));

        Assert.True(WardrobeContinuityFilter.IsValidReDressNote(regression));
        Assert.Empty(WardrobeContinuityFilter.DropAdjustmentNotes([regression]));

        var named = new VerificationViolation(
            "scene",
            VerificationClass.WardrobeContinuity,
            VerificationKinds.Evidence(
                VerificationKinds.NamedNotWorn,
                "\"the wool coat gone back on the hook at the door\" / \"took down the heavy coat and put it on\" - the "
                + "coat is recorded Removed"));

        Assert.True(WardrobeContinuityFilter.IsValidReDressNote(named));
        Assert.Empty(WardrobeContinuityFilter.DropAdjustmentNotes([named]));
    }

    [Fact]
    public void AWornGarmentWithNoDressing_IsStillARegression()
    {
        var regression = new VerificationViolation(
            "scene",
            VerificationClass.WardrobeContinuity,
            VerificationKinds.Evidence(
                VerificationKinds.WardrobeStateRegression,
                "\"the coat was on her shoulders\" - the coat is recorded as Removed and the scene shows it worn with no "
                + "dressing that explains it"));

        Assert.False(WardrobeContinuityFilter.IsValidReDressNote(regression));
        Assert.Single(WardrobeContinuityFilter.DropAdjustmentNotes([regression]));
    }

    [Fact]
    public void ARemovedShownWornClaim_TheProseDoesNotCorroborate_IsDropped()
    {
        // The measured false positive (session 52b3225c step 24): the dress was recorded Removed; the page said "in her
        // lace and nothing else" (the lace is the underwear), and the model still wrote "dress recorded Removed, shown
        // worn". The prose does not name the dress, so the claim is uncorroborated.
        var falsePositive = new VerificationViolation(
            "scene",
            VerificationClass.WardrobeContinuity,
            VerificationKinds.Evidence(
                VerificationKinds.WardrobeStateRegression,
                "Becky stood alone at the fountain's rim in her lace and nothing else — dress recorded Removed, shown "
                + "worn with no dressing act"));

        Assert.True(WardrobeContinuityFilter.IsUncorroboratedRemovedShownWorn(falsePositive));
        Assert.Empty(WardrobeContinuityFilter.DropAdjustmentNotes([falsePositive]));

        // The real one: the prose names the dress that is recorded Removed.
        var real = new VerificationViolation(
            "scene",
            VerificationClass.WardrobeContinuity,
            VerificationKinds.Evidence(
                VerificationKinds.WardrobeStateRegression,
                "Becky stood alone at the fountain's rim with her dress smoothed down — dress recorded Removed, shown "
                + "worn with no dressing act"));

        Assert.False(WardrobeContinuityFilter.IsUncorroboratedRemovedShownWorn(real));
        Assert.Single(WardrobeContinuityFilter.DropAdjustmentNotes([real]));
    }
}
