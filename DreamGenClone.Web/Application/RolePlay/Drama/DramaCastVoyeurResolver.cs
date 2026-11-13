using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.RolePlay.Drama;

/// <summary>
/// Resolves the Drama cast's voyeur flag from the same source the RP prompt path uses: the scenario character's
/// encounter profile (<c>DefaultEncounterProfileId</c>), whose <c>Voyeurism</c> encounter stat above 45 — or an
/// explicit <c>HiddenVoyeur</c> flag — puts that character on the voyeur path.
///
/// <para>
/// The resolved flag is written into the session's <see cref="ScenarioSetup"/> snapshot, so it is deterministic for
/// the life of the session. A character with no profile is not on the voyeur path; there is no generated dimension
/// fallback and no name-based guess.
/// </para>
/// </summary>
public static class DramaCastVoyeurResolver
{
    public static async Task<ScenarioSetup> ResolveAsync(
        Scenario scenario,
        ScenarioSetup setup,
        ICharacterProfileService profiles,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(profiles);

        var byAgent = new Dictionary<string, Character>(StringComparer.Ordinal);
        foreach (var character in scenario.Characters)
        {
            if (!string.IsNullOrWhiteSpace(character.Id))
            {
                byAgent[character.Id] = character;
            }
        }

        var cast = new List<CastMember>(setup.Cast.Count);
        foreach (var member in setup.Cast)
        {
            string? profileId = null;
            if (byAgent.TryGetValue(member.AgentId, out var character))
            {
                profileId = character.DefaultEncounterProfileId;
            }

            var profile = string.IsNullOrWhiteSpace(profileId)
                ? null
                : await profiles.GetAsync(profileId, cancellationToken);

            cast.Add(member with { Voyeur = LocationNodePromptComposer.IsVoyeurPath(profile) });
        }

        return setup with { Cast = cast };
    }
}
