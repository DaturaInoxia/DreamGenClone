using System.Globalization;
using System.Text.Json.Nodes;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// B-170 T-S2-51/52: the composite controls the purpose-built editors need and the generic form cannot express. Every
/// helper reads and writes the same descriptor paths the framework uses, so the screen, the read-only JSON, and the
/// validator always agree, and a write that would address something the payload cannot hold is a named diagnostic.
/// </summary>
public static class PurposeBuiltEditorControls
{
    /// <summary>The role binding names of a storylet or recognizer, in row order, without blanks or duplicates.</summary>
    public static IReadOnlyList<string> RoleNames(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var index in model.GetRowIndexes("roles"))
        {
            var name = model.GetText(DramaFieldPath.Child("roles", index, "name"));
            if (name.Length > 0 && seen.Add(name))
            {
                names.Add(name);
            }
        }

        return names;
    }

    /// <summary>Every check outcome id of the storylet, in row order (the milestone "on outcome" options).</summary>
    public static IReadOnlyList<string> OutcomeIds(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var ids = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var checkIndex in model.GetRowIndexes("checks"))
        {
            var check = DramaFieldPath.Row("checks", checkIndex);
            foreach (var outcomeIndex in model.GetRowIndexes(check + ".outcomes"))
            {
                var id = model.GetText(DramaFieldPath.Child(check + ".outcomes", outcomeIndex, "id"));
                if (id.Length > 0 && seen.Add(id))
                {
                    ids.Add(id);
                }
            }
        }

        return ids;
    }

    /// <summary>The initiator selector's value: <see cref="PurposeBuiltEditors.WorldInitiator"/>, a role name, or empty.</summary>
    public static string InitiatorValue(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.GetBool("initiator.world"))
        {
            return PurposeBuiltEditors.WorldInitiator;
        }

        return model.GetText("initiator.role");
    }

    /// <summary>
    /// Writes the initiator selection. A world storylet has no intention (A-39), so choosing the world removes any
    /// intention rather than leaving a predicate the world can never want; choosing a role leaves the intention blank for
    /// the operator to author.
    /// </summary>
    public static void SetInitiator(DramaEditorModel model, string value)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(value);

        if (value.Length == 0)
        {
            model.Clear("initiator");
            model.Clear("intention");
            return;
        }

        if (string.Equals(value, PurposeBuiltEditors.WorldInitiator, StringComparison.Ordinal))
        {
            model.Clear("initiator.role");
            model.SetBool("initiator.world", true);
            model.Clear("intention");
            return;
        }

        var roles = RoleNames(model);
        if (!roles.Contains(value, StringComparer.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{model.Kind}', Field='initiator.role': '{value}' is not a role this entry declares.");
        }

        model.Clear("initiator.world");
        model.SetText("initiator.role", value);
    }

    /// <summary>The cooldown scope discriminator: <c>Storylet</c>, <c>Binding</c>, <c>Tag</c>, or empty when unset.</summary>
    public static string CooldownScopeKind(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (!model.TryGetNode("cooldown.scope", out var node) || node is null)
        {
            return string.Empty;
        }

        if (node is JsonValue value && value.TryGetValue<string>(out var text) && text is not null)
        {
            if (string.Equals(text, "Storylet", StringComparison.Ordinal) || string.Equals(text, "Binding", StringComparison.Ordinal))
            {
                return text;
            }

            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{model.Kind}', Field='cooldown.scope': '{text}' is not Storylet, Binding, or a tag scope.");
        }

        if (node is JsonObject)
        {
            return "Tag";
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{model.Kind}', Field='cooldown.scope': the value is not a scope name or a tag scope object.");
    }

    /// <summary>The tag of a tag-scoped cooldown, or empty when the scope is not tag-scoped.</summary>
    public static string CooldownScopeTag(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (!model.TryGetNode("cooldown.scope", out var node) || node is not JsonObject obj)
        {
            return string.Empty;
        }

        if (!obj.TryGetPropertyValue("tag", out var tag) || tag is null)
        {
            return string.Empty;
        }

        if (tag is JsonValue value && value.TryGetValue<string>(out var text) && text is not null)
        {
            return text;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{model.Kind}', Field='cooldown.scope.tag': the tag is not a string.");
    }

    /// <summary>
    /// Writes the cooldown scope discriminator. Choosing the tag scope keeps any tag already stored, so switching to
    /// Storylet and back does not discard it; an empty tag stays written and validation names it.
    /// </summary>
    public static void SetCooldownScopeKind(DramaEditorModel model, string kind, string existingTag)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(existingTag);

        switch (kind)
        {
            case "Storylet":
            case "Binding":
                model.SetText("cooldown.scope", kind);
                return;

            case "Tag":
                model.SetJson("cooldown.scope", "{\"tag\":" + JsonString(existingTag) + "}");
                return;

            case "":
                model.Clear("cooldown.scope");
                return;

            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{model.Kind}', Field='cooldown.scope': '{kind}' is not Storylet, Binding, or Tag.");
        }
    }

    /// <summary>Writes a tag-scoped cooldown's tag (an empty tag is written, so validation names it).</summary>
    public static void SetCooldownScopeTag(DramaEditorModel model, string tag)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(tag);
        model.SetJson("cooldown.scope", "{\"tag\":" + JsonString(tag) + "}");
    }

    /// <summary>The milestone "achieved once" toggle: the inverse of the payload's <c>repeatable</c> flag.</summary>
    public static bool AchievedOnce(DramaEditorModel model, string milestoneRow)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(milestoneRow);
        return !model.GetBool(milestoneRow + ".repeatable");
    }

    /// <summary>Writes the milestone "achieved once" toggle as the payload's <c>repeatable</c> flag.</summary>
    public static void SetAchievedOnce(DramaEditorModel model, string milestoneRow, bool achievedOnce)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(milestoneRow);
        model.SetBool(milestoneRow + ".repeatable", !achievedOnce);
    }

    /// <summary>One stated fact's argument value, read through the fact's <c>args</c> object.</summary>
    public static string ArgumentText(DramaEditorModel model, string factRow, FactArgumentChoice argument)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(factRow);
        ArgumentNullException.ThrowIfNull(argument);
        return model.GetText(ArgumentPath(factRow, argument.Name));
    }

    /// <summary>
    /// Writes one stated fact's argument. A number argument is stored as a number (CEL fact arguments are typed); an empty
    /// value removes the argument so validation and genesis can see it is missing rather than accept a blank string.
    /// </summary>
    public static void SetArgument(DramaEditorModel model, string factRow, FactArgumentChoice argument, string text)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(factRow);
        ArgumentNullException.ThrowIfNull(argument);
        ArgumentNullException.ThrowIfNull(text);

        var path = ArgumentPath(factRow, argument.Name);
        if (text.Length == 0)
        {
            model.Clear(path);
            return;
        }

        if (argument.Type == FactArgType.Number)
        {
            if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{model.Kind}', Field='{path}': '{text}' is not a number.");
            }

            model.SetNumber(path, number);
            return;
        }

        model.SetText(path, text);
    }

    /// <summary>An intensity rung's label (<c>Rung 3 — Heated</c>), or its number when the catalog has no such rung.</summary>
    public static string IntensityRungLabel(IReadOnlyList<RungChoice> rungs, decimal rung)
    {
        ArgumentNullException.ThrowIfNull(rungs);
        foreach (var candidate in rungs)
        {
            if (candidate.Rung == rung)
            {
                return "Rung " + Formatted(rung) + " — " + candidate.Label;
            }
        }

        return "Rung " + Formatted(rung);
    }

    /// <summary>True when the payload has an <c>episode</c> object (a re-entrant arc).</summary>
    public static bool HasEpisode(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.TryGetNode("episode", out var node) && node is JsonObject;
    }

    /// <summary>Creates the empty episode object; the start and end fields then render and validation names what is missing.</summary>
    public static void CreateEpisode(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.SetJson("episode", "{}");
    }

    /// <summary>Removes the optional episode object.</summary>
    public static void RemoveEpisode(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.Clear("episode");
    }

    /// <summary>True when the preset payload has the marriage <c>couple</c> object.</summary>
    public static bool HasCouple(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.TryGetNode("couple", out var node) && node is JsonObject;
    }

    /// <summary>Creates the empty couple object; its fields then render and validation names what is missing.</summary>
    public static void CreateCouple(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.SetJson("couple", "{}");
    }

    /// <summary>Removes the optional couple object (a non-marriage preset carries none).</summary>
    public static void RemoveCouple(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.Clear("couple");
    }

    private static string ArgumentPath(string factRow, string name)
    {
        if (name.IndexOf('.') >= 0 || name.IndexOf('[') >= 0 || name.IndexOf(']') >= 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='{factRow}.args': the declared argument name '{name}' cannot be addressed as a payload path.");
        }

        return factRow + ".args." + name;
    }

    private static string JsonString(string value)
    {
        var node = JsonValue.Create(value)
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='cooldown.scope.tag': a string value produced no JSON node.");
        return node.ToJsonString(DramaJson.Options);
    }

    private static string Formatted(decimal value) => value.ToString(CultureInfo.InvariantCulture);
}
