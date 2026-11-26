using DreamGenClone.Components.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// The shared collapsible block behind the genesis review. It is native &lt;details&gt;/&lt;summary&gt; (no JS, no server
/// state), starts closed, and a block with nothing to collapse renders as a plain div instead of growing a disclosure
/// arrow — that is what keeps a single-item section like the starting arrangement expanded.
/// </summary>
public sealed class CollapsibleBlockTests
{
    [Fact]
    public async Task ExpandableBlock_RendersClosedDetails_WithTheSummaryActionAndTheBody()
    {
        var html = await RenderAsync(new Dictionary<string, object?>
        {
            ["Expandable"] = true,
            ["CssClass"] = "card mb-3",
            ["SummaryClass"] = "card-header",
            ["BodyClass"] = "card-body",
            ["SummaryText"] = "Agents",
            ["SummaryExtra"] = Fragment("<button type=\"button\">Re-roll</button>"),
            ["ChildContent"] = Fragment("<p>agent body</p>"),
        });

        Assert.Contains("<details", html, StringComparison.Ordinal);
        Assert.Contains("<summary", html, StringComparison.Ordinal);
        Assert.Contains("Agents", html, StringComparison.Ordinal);
        Assert.Contains("<button", html, StringComparison.Ordinal);
        Assert.Contains("<p>agent body</p>", html, StringComparison.Ordinal);

        // The block starts closed: the page must never render the open attribute.
        Assert.DoesNotContain(" open", html, StringComparison.Ordinal);

        // The section title and its action are inside the summary; the body is not.
        var summary = Between(html, "<summary", "</summary>");
        Assert.Contains("Agents", summary, StringComparison.Ordinal);
        Assert.Contains("<button", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("agent body", summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SingleItemBlock_IsAPlainDiv_WithoutADisclosureArrow()
    {
        var html = await RenderAsync(new Dictionary<string, object?>
        {
            ["Expandable"] = false,
            ["CssClass"] = "card mb-3",
            ["SummaryClass"] = "card-header",
            ["BodyClass"] = "card-body",
            ["SummaryText"] = "Arrangement",
            ["ChildContent"] = Fragment("<p>one value</p>"),
        });

        Assert.DoesNotContain("<details", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<summary", html, StringComparison.Ordinal);
        Assert.Contains("card mb-3", html, StringComparison.Ordinal);
        Assert.Contains("card-header", html, StringComparison.Ordinal);
        Assert.Contains("Arrangement", html, StringComparison.Ordinal);
        Assert.Contains("one value", html, StringComparison.Ordinal);
    }

    private static RenderFragment Fragment(string markup) => builder => builder.AddMarkupContent(0, markup);

    private static async Task<string> RenderAsync(IDictionary<string, object?> values)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<CollapsibleBlock>(ParameterView.FromDictionary(values));
            return output.ToHtmlString();
        });
    }

    private static string Between(string text, string start, string end)
    {
        var from = text.IndexOf(start, StringComparison.Ordinal);
        Assert.True(from >= 0, $"Expected '{start}' in:\n{text}");
        var to = text.IndexOf(end, from, StringComparison.Ordinal);
        Assert.True(to > from, $"Expected '{end}' after '{start}' in:\n{text}");
        return text[from..(to + end.Length)];
    }
}
