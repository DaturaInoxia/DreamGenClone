using DreamGenClone.SessionHarness.Legacy;

namespace DreamGenClone.Tests.Harness;

public sealed class LegacyRecipeTests
{
    private const string FullRecipe = """
        {
          "scenarioName": "The Party",
          "title": "The Party",
          "scenarioId": "scenario-1",
          "personaCharacterId": "char-husband",
          "personaName": "Dean",
          "themeSelections": [ { "themeId": "theme-affair", "tier": 2 } ],
          "characterStatOverrides": { "char-becky": { "Desire": 60 } },
          "characterEncounterProfileIds": { "char-becky": "enc-profile-1" },
          "maxMilestonesToInject": 5
        }
        """;

    [Fact]
    public void Load_CompleteRecipe_ParsesAllFields()
    {
        var recipe = LegacyRecipeLoader.Load(FullRecipe);

        Assert.Equal("The Party", recipe.ScenarioName);
        Assert.Equal("The Party", recipe.Title);
        Assert.Equal("scenario-1", recipe.ScenarioId);
        Assert.Equal("char-husband", recipe.PersonaCharacterId);
        Assert.Equal("Dean", recipe.PersonaName);
        Assert.Single(recipe.ThemeSelections);
        Assert.Equal("theme-affair", recipe.ThemeSelections[0].ThemeId);
        Assert.Equal(2, recipe.ThemeSelections[0].Tier);
        Assert.Equal(60, recipe.CharacterStatOverrides["char-becky"]["Desire"]);
        Assert.Equal("enc-profile-1", recipe.CharacterEncounterProfileIds["char-becky"]);
        Assert.Equal(5, recipe.MaxMilestonesToInject);
    }

    [Theory]
    [InlineData("scenarioName")]
    [InlineData("title")]
    [InlineData("scenarioId")]
    public void Load_MissingRequiredField_FailsNamingIt(string field)
    {
        var json = RemoveField(FullRecipe, field);

        var ex = Assert.ThrowsAny<Exception>(() => LegacyRecipeLoader.Load(json));
        Assert.Contains(field, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_OptionalFieldsOmitted_ParseAsEmpty()
    {
        const string json = """
            { "scenarioName": "The Party", "title": "x", "scenarioId": "s-1" }
            """;

        var recipe = LegacyRecipeLoader.Load(json);

        Assert.Null(recipe.PersonaCharacterId);
        Assert.Equal(string.Empty, recipe.PersonaName);
        Assert.Empty(recipe.ThemeSelections);
        Assert.Empty(recipe.CharacterStatOverrides);
        Assert.Empty(recipe.CharacterEncounterProfileIds);
        Assert.Null(recipe.MaxMilestonesToInject);
    }

    [Fact]
    public void ToRequest_MapsFields()
    {
        var recipe = LegacyRecipeLoader.Load(FullRecipe);
        var request = recipe.ToRequest();

        Assert.Equal("The Party", request.Title);
        Assert.Equal("scenario-1", request.ScenarioId);
        Assert.Equal("char-husband", request.PersonaCharacterId);
        Assert.Equal("Dean", request.PersonaName);
        Assert.Single(request.ThemeSelections);
        Assert.Equal("theme-affair", request.ThemeSelections[0].ThemeId);
        Assert.Equal(DreamGenClone.Domain.RolePlay.RPThemeTier.NiceToHave, request.ThemeSelections[0].Tier);
        Assert.Equal(5, request.MaxMilestonesToInject);
    }

    private static string RemoveField(string json, string field)
    {
        // Remove a top-level field by matching `"field": value` (value is a string, object or array).
        var start = json.IndexOf($"\"{field}\"", StringComparison.Ordinal);
        if (start < 0)
        {
            return json;
        }

        var colon = json.IndexOf(':', start);
        var brace = json.IndexOfAny(['{', '[', '"'], colon + 1);
        var end = brace switch
        {
            >= 0 when json[brace] == '{' => json.IndexOf('}', brace),
            >= 0 when json[brace] == '[' => json.IndexOf(']', brace),
            _ => json.IndexOf('"', colon + 2),
        };
        var comma = json.IndexOf(',', end);
        var removeEnd = comma >= 0 ? comma : end;
        return json[..start] + json[(removeEnd + 1)..];
    }
}
