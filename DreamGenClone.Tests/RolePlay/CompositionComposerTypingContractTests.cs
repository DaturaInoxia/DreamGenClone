namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Typing in the Composition Composer's prompt boxes must not be interrupted by the page's own refresh.
///
/// <para>
/// The page polls while a prompt or a Composition is in flight (<c>PollAsync</c>, every 2 seconds) and re-renders on
/// every tick. A box bound <c>value="@field" @oninput="…"</c> (or <c>@bind:event="oninput"</c>) hands each of those
/// renders the server's copy of the text to write back into the DOM — and the server's copy is whatever the last
/// PROCESSED keystroke said, which is older than what is on screen whenever the round trip is slower than the operator's
/// typing. The box is truncated at that point and the caret is thrown to its end, so the next characters land after the
/// insertion point instead of at it.
/// </para>
///
/// <para>
/// Operator report, verbatim (2026-11-19): "the cursor will jump to the end of the prompt text box while I am in the
/// middle of typing, there is something running on a timer that must be refreshing or refocusing". The timer is the
/// poll; the binding was the cause. The rule lives in <c>CommittedTextInput</c>: the box draws only what the operator
/// COMMITTED (blur or Enter) while the host value still moves on every keystroke, so a render cannot write a stale value
/// into a box someone is typing in. These contracts pin that every prompt box on this page draws through it.
/// </para>
/// </summary>
public sealed class CompositionComposerTypingContractTests
{
    private static readonly string Root = FindRepositoryRoot();
    private static readonly string ComposerSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "CompositionComposer.razor"));

    /// <summary>
    /// No prompt box may be bound the way that lost the caret. The page has three: the compiled prompt, the operator's
    /// User Intent, and the final "Prompt sent to the model" — the last two move their host value on EVERY keystroke,
    /// which is exactly the binding a 2-second poll can turn into a truncated box.
    /// </summary>
    [Fact]
    public void NoPromptBoxIsBoundSoARenderCanWriteAnOlderValueBackIntoIt()
    {
        Assert.DoesNotContain("<textarea", ComposerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("@bind:event=\"oninput\"", ComposerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("@bind=\"PromptText\"", ComposerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("@bind=\"_userIntentText\"", ComposerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("value=\"@FinalPromptBoxText\"", ComposerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("value=\"@PromptText\"", ComposerSource, StringComparison.Ordinal);

        // All three draw committed text, and each reports its keystrokes to the host so what is previewed, counted and
        // sent still follows the operator instead of waiting for a blur.
        Assert.Contains("Live=\"@PromptText\" LiveChanged=\"OnCompiledPromptChanged\"", ComposerSource, StringComparison.Ordinal);
        Assert.Contains("Live=\"@_userIntentText\" LiveChanged=\"OnUserIntentChanged\"", ComposerSource, StringComparison.Ordinal);
        Assert.Contains("Live=\"@FinalPromptBoxText\" LiveChanged=\"OnFinalPromptChanged\"", ComposerSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// Committed text must not mean stale text: the host still learns every keystroke, which is what keeps the word
    /// count, the frame preview, the final "what is sent" text, Generate Image and the reload-survives draft save
    /// reading the operator's current sentence.
    /// </summary>
    [Fact]
    public void EveryKeystrokeStillReachesTheHostSoWhatIsSentStaysLive()
    {
        Assert.Contains("private void OnUserIntentChanged(string? text)", ComposerSource, StringComparison.Ordinal);
        Assert.Contains("_userIntentText = text ?? string.Empty;", ComposerSource, StringComparison.Ordinal);
        Assert.Contains("QueuePromptDraftSave();", ComposerSource, StringComparison.Ordinal);

        Assert.Contains("private void OnCompiledPromptChanged(string? text) => PromptText = text ?? string.Empty;", ComposerSource, StringComparison.Ordinal);

        Assert.Contains("private void OnFinalPromptChanged(string? text)", ComposerSource, StringComparison.Ordinal);
        Assert.Contains("_finalPromptText = text ?? string.Empty;", ComposerSource, StringComparison.Ordinal);

        // The counters read the host value, not the drawn text, so they move while the operator types.
        Assert.Contains("WordCount(_userIntentText)", ComposerSource, StringComparison.Ordinal);
        Assert.Contains("WordCount(PromptText)", ComposerSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The poll is what makes the failure routine, so it is worth pinning that it is still the page's only timer: if a
    /// second one is ever added it must be reasoned about the same way (a tick that re-renders is harmless only when no
    /// box can be written back to).
    /// </summary>
    [Fact]
    public void ThePageStillPollsAndTheBoxesAreTheReasonThatIsSafe()
    {
        Assert.Contains("using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));", ComposerSource, StringComparison.Ordinal);
        Assert.Contains("await InvokeAsync(async () =>", ComposerSource, StringComparison.Ordinal);
        Assert.Contains("await LoadAsync();", ComposerSource, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        for (var current = new DirectoryInfo(AppContext.BaseDirectory); current is not null; current = current.Parent)
        {
            if (File.Exists(Path.Combine(current.FullName, "DreamGenClone.sln")))
                return current.FullName;
        }
        throw new DirectoryNotFoundException("Could not find the DreamGenClone repository root.");
    }
}
