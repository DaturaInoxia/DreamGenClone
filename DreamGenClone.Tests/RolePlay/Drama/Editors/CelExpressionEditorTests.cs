using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// B-170 T-S2-47 / EDITORS-S2 section 2: the live validation the CEL editor shows. Every invalid expression must surface
/// the type checker's own rule message (V-001..V-010) and, where the source contains the quoted fragment, the position
/// of the offending term. The component contract is pinned in source, as the other guided-editor components are.
/// </summary>
public sealed class CelExpressionEditorTests
{
    private static readonly string DramaComponents = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama");

    private static readonly string EditorsFolder = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Application", "RolePlay", "Drama", "Editors");

    [Fact]
    public void ValidExpression_IsValidInItsContext()
    {
        var result = CelEditorValidator.Validate("agent(wife).need.attention > 60", DramaCelContext.Storylet, ["wife"]);

        Assert.True(result.IsValid);
        Assert.Equal("The expression is valid in this context.", result.Display);
    }

    [Theory]
    [InlineData("agent(wife).need.unknown > 1", "V-001", "unknown path")]
    [InlineData("sum(1, 2)", "V-001", "unknown function 'sum'")]
    [InlineData("agent(wife).need.attention and true", "V-002", "requires Bool operands")]
    [InlineData("agent(wife).disposition.unknown > 1", "V-001", "unknown path")]
    public void InvalidExpression_ShowsTheCheckerMessage(string source, string rule, string fragment)
    {
        var result = CelEditorValidator.Validate(source, DramaCelContext.Storylet, ["wife"]);

        Assert.False(result.IsValid);
        Assert.Equal("DRAMA-CEL-002", result.Code);
        Assert.Contains(rule, result.Message, StringComparison.Ordinal);
        Assert.Contains(fragment, result.Display, StringComparison.Ordinal);
        Assert.Contains("DRAMA-CEL-002", result.Display, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownPath_NamesThePositionOfTheOffendingMember()
    {
        var result = CelEditorValidator.Validate("agent(wife).need.unknown > 1", DramaCelContext.Storylet, ["wife"]);

        Assert.False(result.IsValid);
        Assert.Equal(1, result.Line);
        Assert.Equal(13, result.Column);
        Assert.Contains("(at line 1, column 13)", result.Display, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownMember_OnALaterLine_NamesThatLine()
    {
        var result = CelEditorValidator.Validate(
            "agent(wife).need.attention > 60\nand agent(wife).need.unknown > 1",
            DramaCelContext.Storylet,
            ["wife"]);

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Line);
        Assert.Contains("line 2", result.Display, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseError_NamesTheParserPosition()
    {
        var result = CelEditorValidator.Validate("agent(wife).need.attention >", DramaCelContext.Storylet, ["wife"]);

        Assert.False(result.IsValid);
        Assert.Equal("DRAMA-CEL-001", result.Code);
        Assert.Equal(1, result.Line);
        Assert.NotNull(result.Column);
        Assert.Contains("expected an expression", result.Display, StringComparison.Ordinal);
        Assert.Contains("(at line 1, column", result.Display, StringComparison.Ordinal);
    }

    [Fact]
    public void RecentPath_IsAllowedOnlyWhereTheRuleAllowsIt()
    {
        var storylet = CelEditorValidator.Validate("recent.tension > 0.4", DramaCelContext.Storylet, ["wife"]);
        var recognizer = CelEditorValidator.Validate("recent.tension > 0.4", DramaCelContext.ArcRecognizer, ["wife"]);

        Assert.True(storylet.IsValid, storylet.Display);
        Assert.False(recognizer.IsValid);
        Assert.Contains("V-003", recognizer.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ArcPath_IsAllowedOnlyInsideARecognizer()
    {
        var storylet = CelEditorValidator.Validate(
            "arc(wife).milestone('engaged').achieved",
            DramaCelContext.Storylet,
            ["wife"]);
        var recognizer = CelEditorValidator.Validate(
            "arc(wife).milestone('engaged').achieved",
            DramaCelContext.ArcRecognizer,
            ["wife"]);

        Assert.False(storylet.IsValid);
        Assert.Contains("V-003", storylet.Message, StringComparison.Ordinal);
        Assert.True(recognizer.IsValid, recognizer.Display);
    }

    [Fact]
    public void ArcPath_OutsideARecognizer_IsAV003()
    {
        var result = CelEditorValidator.Validate(
            "arc(wife).milestone('engaged').achieved",
            DramaCelContext.Reason,
            ["self"]);

        Assert.False(result.IsValid);
        Assert.Contains("V-003", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptySource_IsInvalidAndNamesTheReason()
    {
        var result = CelEditorValidator.Validate("  ", DramaCelContext.Storylet, []);

        Assert.False(result.IsValid);
        Assert.Contains("empty", result.Display, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryEditorContext_MapsToADomainContext()
    {
        foreach (var context in Enum.GetValues<DramaCelContext>())
        {
            var kind = CelEditorValidator.ToContextKind(context);
            Assert.Equal(context.ToString(), kind.ToString());
        }
    }

    [Fact]
    public void CelExpressionEditor_InjectsThePlainLanguageServiceAndShowsThePreview()
    {
        var source = File.ReadAllText(Path.Combine(DramaComponents, "CelExpressionEditor.razor"));

        Assert.Contains("@inject CelPlainLanguage PlainLanguage", source, StringComparison.Ordinal);
        Assert.Contains("PlainLanguage.Render(Value)", source, StringComparison.Ordinal);
        Assert.Contains("_plain.Text", source, StringComparison.Ordinal);
        Assert.Contains("CelEditorValidator.Validate(Value, Context, Bindings)", source, StringComparison.Ordinal);
        Assert.Contains("<textarea", source, StringComparison.Ordinal);
        Assert.Contains("@oninput", source, StringComparison.Ordinal);
        Assert.DoesNotContain("<input", source, StringComparison.Ordinal);
        Assert.DoesNotContain("EditForm", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CelEditorValidator_UsesTheDomainParserAndTypeChecker()
    {
        var source = File.ReadAllText(Path.Combine(EditorsFolder, "CelEditorValidator.cs"));

        Assert.Contains("CelParser.Parse", source, StringComparison.Ordinal);
        Assert.Contains("CelTypeChecker.Check", source, StringComparison.Ordinal);
        Assert.Contains("CelContext", source, StringComparison.Ordinal);
        Assert.Contains("DramaCelContext", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CelPlainLanguage_IsRegisteredForTheEditorToInject()
    {
        var source = File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Web",
            "Application",
            "RolePlay",
            "Drama",
            "DramaServiceCollectionExtensions.cs"));

        Assert.Contains("AddScoped<CelPlainLanguage>()", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CelFieldComponents_RenderThroughTheCelEditor()
    {
        Assert.Contains(
            "<CelExpressionEditor",
            File.ReadAllText(Path.Combine(DramaComponents, "DramaFieldCel.razor")),
            StringComparison.Ordinal);
        Assert.Contains(
            "<CelExpressionEditor",
            File.ReadAllText(Path.Combine(DramaComponents, "DramaFieldCelList.razor")),
            StringComparison.Ordinal);
    }
}
