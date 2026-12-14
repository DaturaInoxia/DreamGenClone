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

    /// <summary>The authored description plus the physical attributes, in prose order, skipping every unauthored field.</summary>
    public static string Text(CharacterDefinition definition)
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
        AppendJoin(body, "Look: ", look);

        var hair = Join(attributes.HairColour, attributes.HairStyle);
        AppendPart(body, "hair", hair);
        AppendPart(body, "eyes", attributes.EyeColour);
        AppendPart(body, "skin", Join(attributes.SkinTone, attributes.SkinTexture));
        var build = Join(attributes.Adiposity, attributes.FatDistribution, attributes.MuscleDefinition, attributes.BodyBuild);
        AppendPart(body, "build", build);
        var figure = Join(
            attributes.BustSize is null ? null : $"bust {attributes.BustSize}",
            attributes.WaistSize is null ? null : $"waist {attributes.WaistSize}",
            attributes.HipSize is null ? null : $"hips {attributes.HipSize}",
            attributes.ButtSize is null ? null : $"rear {attributes.ButtSize}");
        AppendPart(body, "figure", figure);
        AppendPart(body, "tattoos", attributes.Tattoos);
        AppendPart(body, "piercings", attributes.Piercings);
        AppendPart(body, "scent", attributes.Scent);

        var sexual = new List<string>();
        if (attributes.EndowmentLength is not null || attributes.EndowmentGirth is not null)
        {
            var length = attributes.EndowmentLength?.ToLowerInvariant();
            var girth = attributes.EndowmentGirth?.ToLowerInvariant();
            var cock = (length, girth) switch
            {
                (not null, not null) => $"a {length}, {girth} cock",
                (not null, null) => $"a {length} cock",
                (null, not null) => $"a {girth} cock",
                _ => "a cock",
            };
            sexual.Add(cock);
        }

        AppendPart(sexual, "skill", attributes.SexualSkill);
        AppendPart(sexual, "drive", attributes.SexualDrive);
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
