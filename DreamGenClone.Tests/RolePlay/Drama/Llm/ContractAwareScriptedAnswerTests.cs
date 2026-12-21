using DreamGenClone.Tests.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// THE SCRIPTED ANSWER OBEYS THE PROMPT (2026-11-28). The double returned one fixed string regardless of what was asked, so
/// any beat whose contract wanted more words or a hidden action could never pass a sweep — three times a measurement failed
/// on the FIXTURE rather than the engine (`publicfacade.*` in rounds 1 and 6, `display.pretends` in round 16), each time as
/// <c>wordBandMissed: 250 words is below the tolerated band 510-1472</c> plus <c>covertActionMissing</c>.
/// <para>
/// These proofs pin the two behaviours that retire that class: pad to the printed band's floor, and emit exactly the planned
/// covert action ids. They also pin the two things that must NOT change — an answer already inside its band, and a prompt
/// that plans no covert action (a segment there would be `unknownCovertAction`).
/// </para>
/// </summary>
public sealed class ContractAwareScriptedAnswerTests
{
    private static readonly string BandedPrompt = "## STYLE\nWords: 40-80 - the length of the scene you write.\n";

    [Fact]
    public void ASceneUnderItsPrintedFloor_IsPaddedIntoTheBand()
    {
        var padded = ContractAware.PadToBand("<public>She waits.</public>", BandedPrompt);

        var body = padded["<public>".Length..padded.IndexOf("</public>", StringComparison.Ordinal)];
        var words = body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

        Assert.InRange(words, 40, 80);
        Assert.StartsWith("<public>She waits.", padded, StringComparison.Ordinal);
        Assert.EndsWith("</public>", padded, StringComparison.Ordinal);
    }

    [Fact]
    public void ASceneAlreadyInsideItsBand_IsReturnedUntouched()
    {
        var text = "<public>" + string.Join(' ', Enumerable.Repeat("word", 50)) + "</public>";

        Assert.Equal(text, ContractAware.PadToBand(text, BandedPrompt));
    }

    [Fact]
    public void APromptWithNoBand_LeavesTheAnswerAlone()
        => Assert.Equal("<public>She waits.</public>", ContractAware.PadToBand("<public>She waits.</public>", "no band here"));

    [Fact]
    public void ThePlannedCovertActions_AreEmitted()
    {
        const string prompt = "Allowed covert action ids: watch, listen\n  one segment per hidden action";
        var text = "<public>He looks.</public><private>He notices.</private>";

        var extended = ContractAware.EmitPlannedCovert(text, prompt);

        Assert.Contains("<covert id=\"watch\">", extended, StringComparison.Ordinal);
        Assert.Contains("<covert id=\"listen\">", extended, StringComparison.Ordinal);
        Assert.StartsWith(text, extended, StringComparison.Ordinal);
    }

    [Fact]
    public void APromptWithNoHiddenAction_GetsNoCovertSegment()
    {
        // The prompt's own words: "emit NO covert segment at all". A segment here would be unknownCovertAction.
        const string prompt = "This beat gives this character NO hidden action: emit NO covert segment at all.";

        Assert.DoesNotContain(
            "<covert",
            ContractAware.EmitPlannedCovert("<public>He looks.</public>", prompt),
            StringComparison.Ordinal);
    }

    [Fact]
    public void AnAnswerThatAlreadyHasACovertSegment_IsNotDoubled()
    {
        const string prompt = "Allowed covert action ids: watch";
        const string text = "<public>He looks.</public><covert id=\"watch\">He watches.</covert>";

        Assert.Equal(text, ContractAware.EmitPlannedCovert(text, prompt));
    }

    [Fact]
    public void APositionPrivateOverItsFloor_IsPaddedInsideItsOwnSegment()
    {
        const string prompt = "Private words: 20-80 - what this character thinks.";
        var padded = ContractAware.PadPrivate(
            "<public>He looks.</public><private>He notices.</private>",
            prompt);

        var start = padded.IndexOf("<private>", StringComparison.Ordinal) + "<private>".Length;
        var body = padded[start..padded.IndexOf("</private>", StringComparison.Ordinal)];
        Assert.InRange(body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length, 20, 80);
    }
}
