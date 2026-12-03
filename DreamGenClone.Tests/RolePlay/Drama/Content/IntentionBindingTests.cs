using System.Text.Json;
using System.Text.RegularExpressions;
using DreamGenClone.Tests.RolePlay.Drama.Content;
using Xunit;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// DRAMA-CEL-003 GUARD (2026-12-02, session 6fd64272): the intention of a storylet is computed PER ACTOR, so its CEL may
/// only bind the role that initiates it. A variant with a wife initiator and an <c>agent(other)</c> intention threw
/// "unknown binding 'other'" on EVERY step of every session - including the prologue's drift stage, before any beat was
/// selected - because intentions are computed for every agent from every storylet. This test is the cheap tripwire: it
/// scans the built pack and fails on any storylet whose intention binds a role other than its initiator.
/// </summary>
public sealed class IntentionBindingTests
{
    private static readonly Regex RoleBinding = new(
        @"\b(?:agent|present|together|dyad|location)\(\s*(wife|husband|other2?|host|guest-\d+|self)\b",
        RegexOptions.Compiled);

    /// <summary>The pack lives at the repository root; walk up from the test binary until content/drama is found.</summary>
    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "content", "drama")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("repository root (content/drama) not found from " + AppContext.BaseDirectory);
    }

    [Fact]
    public void EveryStorylet_IntentionBindsOnlyItsInitiatorRole()
    {
        var root = FindRepositoryRoot();
        var offenders = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "content", "drama", "Storylet"), "*.md"))
        {
            var text = File.ReadAllText(file);
            var match = Regex.Match(text, @"```json\s*(.*?)\s*```", RegexOptions.Singleline);
            if (!match.Success)
            {
                continue;
            }

            using var document = JsonDocument.Parse(match.Groups[1].Value);
            var payload = document.RootElement;
            if (!payload.TryGetProperty("intention", out var intention))
            {
                continue;
            }

            var role = payload.TryGetProperty("initiator", out var initiator)
                && initiator.TryGetProperty("role", out var roleElement)
                ? roleElement.GetString()
                : null;
            if (role is null)
            {
                continue;
            }

            var cel = (intention.TryGetProperty("predicate", out var predicate) ? predicate.GetString() : null)
                + " "
                + (intention.TryGetProperty("strength", out var strength) ? strength.GetString() : null);
            foreach (Match binding in RoleBinding.Matches(cel ?? string.Empty))
            {
                var bound = binding.Groups[1].Value;
                if (bound == "self")
                {
                    continue;
                }

                if (!string.Equals(bound, role, StringComparison.Ordinal))
                {
                    offenders.Add($"{Path.GetFileNameWithoutExtension(file)}: initiator '{role}' but intention binds '{bound}'");
                }
            }
        }

        Assert.True(offenders.Count == 0, "intention binds a role that is not its initiator:\n  " + string.Join("\n  ", offenders));
    }
}
