namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>
/// D-132 (2026-11-28): THE RETIRED LADDER RUNGS LIVE IN THE TEST FIXTURES. D-089 retired every <c>ladder.*</c> rung from
/// <c>content/drama/Storylet</c>, but three fixture classes still assert ladder-specific shape (a zero-step cooldown, exactly one
/// check, the escalation thread kind), which no current act has. Rather than put ladder rungs back into the pack - where they would
/// compete with the acts in a real night - the samples they need are kept under <c>DreamGenClone.Tests/Fixtures/retired-storylets</c>
/// and this helper resolves them before the pack.
/// </summary>
internal static class RetiredStorylets
{
    /// <summary>The retired sample for <paramref name="id"/> when one is kept, else the pack file.</summary>
    internal static string PathFor(string id, string? packDirectory = null)
    {
        var retired = Path.Combine(
            Architecture.TestRepositoryRoot.Find(), "DreamGenClone.Tests", "Fixtures", "retired-storylets", id + ".md");
        if (File.Exists(retired))
        {
            return retired;
        }

        return Path.Combine(
            packDirectory ?? Path.Combine(Architecture.TestRepositoryRoot.Find(), "content", "drama", "Storylet"),
            id + ".md");
    }
}
