using DreamGenClone.Domain.RolePlay.Drama.Rendering;

namespace DreamGenClone.Tests.RolePlay.Drama.Rendering;

public sealed class ChannelParserTests
{
    private static readonly ChannelFormat Format = new("public", "covert", "private");

    private static ChannelParseResult Parse(string raw) => ChannelParser.Parse(raw, Format);

    [Fact]
    public void EmptyPublicWithRichPrivate_IsAccepted()
    {
        // The scene render is the public channel; a position's own material is private. The parser must accept a
        // structural public that carries no text at all, as long as it is present exactly once.
        var result = Assert.IsType<ChannelParseResult.Ok>(Parse(
            "<public></public><private>She is thinking about the promise; she wants him to notice.</private>"));

        Assert.Equal(string.Empty, result.Channels.Public);
        Assert.Empty(result.Channels.Covert);
        Assert.Equal("She is thinking about the promise; she wants him to notice.", result.Channels.Private);
    }

    [Fact]
    public void MinimalPublicWithRichPrivateAndCovert_IsAccepted()
    {
        var result = Assert.IsType<ChannelParseResult.Ok>(Parse(
            "<public>The room.</public>\n"
            + "<covert id=\"touch\">His hand brushes hers.</covert>\n"
            + "<private>She feels the touch and does not pull away.</private>"));

        Assert.Equal("The room.", result.Channels.Public);
        Assert.Equal("She feels the touch and does not pull away.", result.Channels.Private);
        Assert.Equal("touch", Assert.Single(result.Channels.Covert).ActionId);
    }

    [Fact]
    public void ValidMinimal_PublicOnly()
    {
        var result = Assert.IsType<ChannelParseResult.Ok>(Parse("<public>Hello world</public>"));

        Assert.Equal("Hello world", result.Channels.Public);
        Assert.Empty(result.Channels.Covert);
        Assert.Equal(string.Empty, result.Channels.Private);
    }

    [Fact]
    public void ValidFull_AllChannels()
    {
        var result = Assert.IsType<ChannelParseResult.Ok>(Parse(
            "<public>Public text</public>\n" +
            "<covert id=\"touch\">He squeezes her knee.</covert>\n" +
            "<private>His pulse quickens.</private>"));

        Assert.Equal("Public text", result.Channels.Public);
        var covert = Assert.Single(result.Channels.Covert);
        Assert.Equal("touch", covert.ActionId);
        Assert.Equal("He squeezes her knee.", covert.Text);
        Assert.Equal("His pulse quickens.", result.Channels.Private);
    }

    [Fact]
    public void MultipleCovertSegments_AreCollectedInOrder()
    {
        var result = Assert.IsType<ChannelParseResult.Ok>(Parse(
            "<public>P</public><covert id=\"a\">One</covert><covert id=\"b\">Two</covert>"));

        Assert.Equal(2, result.Channels.Covert.Count);
        Assert.Equal("a", result.Channels.Covert[0].ActionId);
        Assert.Equal("b", result.Channels.Covert[1].ActionId);
    }

    [Fact]
    public void TrimsSegmentWhitespace()
    {
        var result = Assert.IsType<ChannelParseResult.Ok>(Parse(
            "<public>\n  spaced text  \n</public>"));

        Assert.Equal("spaced text", result.Channels.Public);
    }

    [Fact]
    public void CrlfInput_IsAccepted()
    {
        var result = Assert.IsType<ChannelParseResult.Ok>(Parse(
            "<public>line one\r\nline two</public>"));

        Assert.Equal("line one\r\nline two", result.Channels.Public);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<covert id=\"a\">c</covert>")]
    [InlineData("<private>p</private>")]
    public void MissingPublic_FailsWithCh001(string raw)
    {
        var result = Assert.IsType<ChannelParseResult.Fail>(Parse(raw));

        Assert.Contains(result.Errors, e => e.Code == "CH-001");
    }

    [Fact]
    public void MultiplePublic_FailsWithCh001()
    {
        var result = Assert.IsType<ChannelParseResult.Fail>(Parse(
            "<public>a</public><public>b</public>"));

        Assert.Contains(result.Errors, e => e.Code == "CH-001");
    }

    [Fact]
    public void UnknownTag_FailsWithCh002()
    {
        var result = Assert.IsType<ChannelParseResult.Fail>(Parse(
            "<public>a</public><mystery>b</mystery>"));

        Assert.Contains(result.Errors, e => e.Code == "CH-002");
    }

    [Fact]
    public void UnclosedTag_FailsWithCh003()
    {
        var result = Assert.IsType<ChannelParseResult.Fail>(Parse("<public>a"));

        Assert.Contains(result.Errors, e => e.Code == "CH-003");
    }

    [Fact]
    public void MismatchedClose_FailsWithCh003()
    {
        var result = Assert.IsType<ChannelParseResult.Fail>(Parse(
            "<public>a</private>"));

        Assert.Contains(result.Errors, e => e.Code == "CH-003");
    }

    [Fact]
    public void NestedTag_FailsWithCh003()
    {
        var result = Assert.IsType<ChannelParseResult.Fail>(Parse(
            "<public>a<private>b</private>c</public>"));

        Assert.Contains(result.Errors, e => e.Code == "CH-003");
    }

    [Fact]
    public void TextOutsideTags_FailsWithCh004()
    {
        var result = Assert.IsType<ChannelParseResult.Fail>(Parse(
            "stray<public>a</public>"));

        Assert.Contains(result.Errors, e => e.Code == "CH-004");
    }

    [Fact]
    public void TextOutsideTags_ReportsOneErrorAndKeepsOtherFailures()
    {
        var result = Assert.IsType<ChannelParseResult.Fail>(Parse(
            new string('x', 1817) + "<public>a</public>more<covert>missing id</covert>"));

        Assert.Single(result.Errors, e => e.Code == "CH-004");
        Assert.Contains(result.Errors, e => e.Code == "CH-005");
    }

    [Fact]
    public void CovertWithoutId_FailsWithCh005()
    {
        var result = Assert.IsType<ChannelParseResult.Fail>(Parse(
            "<public>a</public><covert>b</covert>"));

        Assert.Contains(result.Errors, e => e.Code == "CH-005");
    }

    [Theory]
    [InlineData("<covert id=\"a\">c</covert>")]
    [InlineData("<covert id='a'>c</covert>")]
    [InlineData("<covert   id = \"a\" >c</covert>")]
    public void CovertId_AcceptsEitherQuoteStyleAndWhitespace(string covert)
    {
        var result = Assert.IsType<ChannelParseResult.Ok>(Parse($"<public>p</public>{covert}"));

        Assert.Equal("a", Assert.Single(result.Channels.Covert).ActionId);
    }
}
