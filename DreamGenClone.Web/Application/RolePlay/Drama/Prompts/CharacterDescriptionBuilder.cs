using System.Text;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// D-171 (2026-12-04, operator: "we also need the character description, i mean what does dean look like?"): the scene
/// prompt's CHARACTERS block. Each present agent's appearance and observable body, composed from the pinned
/// <c>CharacterDefinition</c>'s physical attributes and the authored description. The private sensation stats keep
/// living in the position prompts' BODIES; this is what a room can see.
/// </summary>
public static class CharacterDescriptionBuilder
{
    /// <summary>
    /// One line per present agent whose definition carries a description or physical attributes; null when no present
    /// agent has a definition (a fixture, or a background cast), so the prompt renders no block rather than an
    /// invented one.
    /// </summary>
    public static IReadOnlyDictionary<string, string>? Build(
        DramaStepCatalog catalog,
        IReadOnlyList<PresentAgent> present,
        DramaState state)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(present);
        ArgumentNullException.ThrowIfNull(state);

        if (catalog.CharacterDefinitions is not { Count: > 0 } definitions)
        {
            return null;
        }

        var lines = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var person in present)
        {
            if (!state.Agents.TryGetValue(person.AgentId, out var runtime)
                || runtime.CharacterDefinitionId is not { Length: > 0 } definitionId
                || !definitions.TryGetValue(definitionId, out var definition))
            {
                continue;
            }

            var text = Text(definition);
            if (text.Length > 0)
            {
                lines[person.AgentId] = $"{person.DisplayName} ({person.Role}): {text}";
            }
        }

        return lines.Count > 0 ? lines : null;
    }

    /// <summary>
    /// The full authored description: appearance plus the sexual body. Every authored physical field is printed, so
    /// "all of the character's physical traits" reaches the prompt (the scene CHARACTERS block and the character's own
    /// SELF). D-494: the prompt previously dropped sexual confidence, oral skill, clothing style, attractiveness and the
    /// authored face/body fields even though the definition carried them.
    /// </summary>
    public static string Text(CharacterDefinition definition)
        => Compose(definition, includeSexualBody: true);

    /// <summary>
    /// The observable part only: the description plus the visible appearance, without the sexual Body list. Used where
    /// the speaker does not yet know the other person's body (the pre-crossing wife knowledge block): she knows what she
    /// can see of him, not his endowment or performance (D-494; D-475).
    /// </summary>
    public static string AppearanceText(CharacterDefinition definition)
        => Compose(definition, includeSexualBody: false);

    private static string Compose(CharacterDefinition definition, bool includeSexualBody)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var body = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(definition.Description))
        {
            body.Append(definition.Description.Trim()).Append(' ');
        }

        var attributes = definition.PhysicalAttributes;
        if (attributes is null)
        {
            return body.ToString().Trim();
        }

        var look = new List<string>();
        Add(look, attributes.Age);
        Add(look, attributes.Height);
        Add(look, attributes.Ethnicity);
        Add(look, attributes.FaceShape);
        Add(look, attributes.EyeShape);
        Add(look, attributes.Eyebrows);
        Add(look, attributes.NoseShape);
        Add(look, attributes.LipsShape);
        Add(look, attributes.Jawline);
        Add(look, attributes.FacialHair);
        Add(look, attributes.FacePiercings);
        AppendJoin(body, "Look: ", look);

        var hair = Join(attributes.HairColour, attributes.HairStyle);
        AppendPart(body, "hair", hair);
        AppendPart(body, "eyes", attributes.EyeColour);
        AppendPart(body, "skin", Join(attributes.SkinTone, attributes.SkinTexture));
        var build = Join(
            attributes.Adiposity,
            attributes.FatDistribution,
            attributes.MuscleMass,
            attributes.MuscleDefinition,
            attributes.BodyBuild);
        AppendPart(body, "build", build);
        AppendPart(body, "silhouette", attributes.Silhouette);
        AppendPart(body, "body hair", attributes.BodyHair);
        var figure = Join(
            attributes.BustSize is null ? null : $"bust {attributes.BustSize}",
            attributes.WaistSize is null ? null : $"waist {attributes.WaistSize}",
            attributes.HipSize is null ? null : $"hips {attributes.HipSize}",
            attributes.ButtSize is null ? null : $"rear {attributes.ButtSize}");
        AppendPart(body, "figure", figure);
        AppendPart(body, "clothing style", attributes.ClothingStyle);
        AppendPart(body, "default clothing", attributes.DefaultClothing);
        AppendPart(body, "distinguishing marks", attributes.DistinguishingMarks);
        AppendPart(body, "tattoos", attributes.Tattoos);
        AppendPart(body, "piercings", attributes.Piercings);
        AppendPart(body, "pubic hair", attributes.PubicHair);
        AppendPart(
            body,
            "attractiveness",
            attributes.AttractivenessRating?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        AppendPart(body, "scent", attributes.Scent);

        if (!includeSexualBody)
        {
            return body.ToString().Trim();
        }

        var sexual = new List<string>();
        if (SexualTraitGuide.EndowmentPhrase(attributes) is { } cock)
        {
            sexual.Add(cock);
        }

        AppendPart(sexual, "sexual skill", attributes.SexualSkill);
        AppendPart(sexual, "sexual drive", attributes.SexualDrive);
        AppendPart(sexual, "sexual confidence", attributes.SexualConfidence);
        AppendPart(sexual, "oral skill", attributes.OralSkill);
        AppendPart(sexual, "stamina", attributes.Stamina);
        AppendPart(sexual, "recovery", attributes.Recovery);
        AppendPart(sexual, "ejaculation", attributes.EjaculationIntensity);
        var genitalia = (attributes.FemaleGenitalia ?? attributes.VaginalTightness)?.ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(genitalia))
        {
            var article = genitalia[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "an" : "a";
            sexual.Add($"{article} {genitalia} cunt");
        }
        AppendPart(sexual, "sensitivity", attributes.Sensitivity);
        AppendPart(sexual, "lubrication", attributes.Lubrication);
        AppendPart(sexual, "orgasms", attributes.OrgasmicCapacity);
        AppendJoin(body, "Body: ", sexual);

        // D-496 (operator, 2026-12-19): the bands above are source labels; the guide says what each means and how it
        // must show in the prose, especially in sex. It rides with the full body (the scene CHARACTERS block, the wife's
        // post-crossing knowledge and the character's own SELF), not with the observable-only pre-crossing appearance.
        if (SexualTraitGuide.Summary(definition) is { Length: > 0 } guide)
        {
            body.Append(Environment.NewLine).Append(guide).Append(' ');
        }

        return body.ToString().Trim();
    }

    private static void AppendJoin(StringBuilder body, string prefix, IReadOnlyList<string> parts)
    {
        if (parts.Count == 0)
        {
            return;
        }

        body.Append(prefix).Append(string.Join("; ", parts)).Append(". ");
    }

    private static void AppendPart(StringBuilder body, string? label, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        body.Append(label is null ? char.ToUpperInvariant(value[0]) + value[1..] : $"{label}: {value}").Append(". ");
    }

    private static void AppendPart(List<string> parts, string? label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parts.Add(label is null ? value : $"{label} {value}");
        }
    }

    private static void Add(List<string> parts, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parts.Add(value.Trim());
        }
    }

    private static string? Join(params string?[] parts) =>
        parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()).Aggregate(
            (string?)null,
            (sum, part) => sum is null ? part : $"{sum} {part}");
}
