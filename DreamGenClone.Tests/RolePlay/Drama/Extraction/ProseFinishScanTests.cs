using DreamGenClone.Domain.RolePlay.Drama.Extraction;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// 2026-12-10 (session 6b17084d step 12): the stop-at-act lap's scene said "He finished inside her" and the extraction
/// returned no finish, so the state never recorded the page's orgasm. The scan recovers that one prose finish as the
/// non-terminal fact ruling A requires; it never reads a position private, a hypothesis or a non-penetrative beat.
/// </summary>
public sealed class ProseFinishScanTests
{
    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["other"] = "dean",
        ["wife"] = "becky",
    };

    [Fact]
    public void ACompletedHisFinishInsideHer_IsRecoveredAsANonTerminalFinish()
    {
        var scene = "He finished inside her with her mouth on his and her whole weight down on him, and the garden "
            + "held them.";

        var fact = ProseFinishScan.Scan(scene, Bindings, actCode: "8f");

        Assert.NotNull(fact);
        Assert.Equal("finish", fact!.FactTypeId);
        Assert.Equal("dean", fact.Args["a"]);
        Assert.Equal("becky", fact.Args["b"]);
        Assert.Equal("penetrative", fact.Args["act"]);
        Assert.Equal("Inside Her", fact.Args["place"]);
        Assert.Contains("He finished inside her", fact.EvidenceSpan, StringComparison.Ordinal);
        Assert.Equal(FactProvenance.Prose, fact.Provenance);
        Assert.Equal("Public", fact.Channel);
    }

    [Fact]
    public void Hypotheticals_OtherPlaces_AndOtherFamilies_DoNotScan()
    {
        Assert.Null(ProseFinishScan.Scan("If he finished inside her, the room would know.", Bindings, "8f"));
        Assert.Null(ProseFinishScan.Scan("He finished on her thigh and lay back.", Bindings, "8f"));
        Assert.Null(ProseFinishScan.Scan("He finished inside her.", Bindings, "5a"));
        Assert.Null(ProseFinishScan.Scan("He finished inside her.", new SortedDictionary<string, string>(StringComparer.Ordinal), "8f"));
    }
}
