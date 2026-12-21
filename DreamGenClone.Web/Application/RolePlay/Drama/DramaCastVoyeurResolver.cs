using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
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

            // D-123 (2026-11-28): the character's body, in words, from the profile's own strings - the same
            // identity.ref -> LegacyCharacterTemplate.PayloadJson the character definition mirrors. Snapshotted with the rest of
            // the resolved cast so the prompt's BODIES IN THIS SCENE block is fixed for the session, and left null (no line, no
            // invention) for a character who authored nothing.
            var body = byAgent.TryGetValue(member.AgentId, out var bodySource)
                && bodySource.PhysicalAttributes is { } attributes
                ? CharacterBodyProjection.Line(ProfileWordsFrom(attributes), bandValues: null)
                : null;

            cast.Add(member with
            {
                Voyeur = LocationNodePromptComposer.IsVoyeurPath(profile),
                Body = body,
            });
        }

        return setup with { Cast = cast };
    }

    /// <summary>
    /// D-123 (2026-11-28): the profile's own body words, keyed by the scale dimension they belong to. The legacy template is the
    /// authored source (<c>Templates.PayloadJson</c>); a blank field stays absent, so the projection can fall back to the seeded
    /// band or print nothing - never invent.
    /// </summary>
    private static IReadOnlyDictionary<string, string?> ProfileWordsFrom(
        DreamGenClone.Domain.Templates.PhysicalAttributes attributes)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        return new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["sex.endowmentLength"] = attributes.EndowmentLength,
            ["sex.endowmentGirth"] = attributes.EndowmentGirth,
            ["sex.stamina"] = attributes.Stamina,
            ["sex.recovery"] = attributes.Recovery,
            ["sex.ejaculationIntensity"] = attributes.EjaculationIntensity,
            ["sex.vaginalTightness"] = attributes.VaginalTightness,
            ["sex.lubrication"] = attributes.Lubrication,
            ["sex.sensitivity"] = attributes.Sensitivity,
        };
    }
}
