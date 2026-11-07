using System.Text.Json;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.SessionHarness.Legacy;

internal sealed record RecipeThemeSelection(string ThemeId, int Tier);

/// <summary>
/// B-177 (S1): the values the session-create wizard sends for one scenario, held as data. Mirrors every
/// <see cref="CreateRolePlaySessionRequest"/> field the page sets, plus the scenario's display name. Required fields
/// fail fast when missing; there are no defaults.
/// </summary>
internal sealed record LegacyRecipe
{
    public required string ScenarioName { get; init; }
    public required string Title { get; init; }
    public required string ScenarioId { get; init; }

    public string? PersonaCharacterId { get; init; }
    public string PersonaName { get; init; } = string.Empty;
    public IReadOnlyList<RecipeThemeSelection> ThemeSelections { get; init; } = [];
    public IReadOnlyDictionary<string, Dictionary<string, int>> CharacterStatOverrides { get; init; }
        = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyDictionary<string, string> CharacterEncounterProfileIds { get; init; }
        = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public int? MaxMilestonesToInject { get; init; }

    internal CreateRolePlaySessionRequest ToRequest() => new()
    {
        Title = Title,
        ScenarioId = ScenarioId,
        PersonaCharacterId = PersonaCharacterId,
        PersonaName = PersonaName,
        ThemeSelections = ThemeSelections
            .Select(t => new SessionThemeSelection { ThemeId = t.ThemeId, Tier = (RPThemeTier)t.Tier })
            .ToList(),
        CharacterStatOverrides = CharacterStatOverrides,
        CharacterEncounterProfileIds = CharacterEncounterProfileIds,
        MaxMilestonesToInject = MaxMilestonesToInject,
    };
}

internal static class LegacyRecipeLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    internal static LegacyRecipe Load(string json)
    {
        var recipe = JsonSerializer.Deserialize<LegacyRecipe>(json, Options)
            ?? throw new InvalidOperationException("The recipe JSON is null or empty.");

        if (string.IsNullOrWhiteSpace(recipe.ScenarioName))
        {
            throw new InvalidOperationException("Recipe field 'scenarioName' is missing or empty.");
        }

        if (string.IsNullOrWhiteSpace(recipe.Title))
        {
            throw new InvalidOperationException("Recipe field 'title' is missing or empty.");
        }

        if (string.IsNullOrWhiteSpace(recipe.ScenarioId))
        {
            throw new InvalidOperationException("Recipe field 'scenarioId' is missing or empty.");
        }

        return recipe;
    }
}
