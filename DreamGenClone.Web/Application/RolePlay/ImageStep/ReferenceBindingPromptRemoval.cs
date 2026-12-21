using System.Text.Json;
using System.Text.Json.Nodes;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;

namespace DreamGenClone.Web.Application.RolePlay.ImageStep;

/// <summary>
/// Turns the reference bindings a step will render with into prompt REMOVALS, so the generated prompt does not
/// describe an element an image already supplies.
/// </summary>
/// <remarks>
/// This is the join between the composer and the prompt generator, and it deliberately reuses the machinery a
/// user-authored removal already travels through (<see cref="ScenePromptOverridesApplier"/> and its
/// <c>ScenePromptRemovalNotice</c>): the compiler sees exactly one value per element either way, and the removal
/// is stated to the model as authoritative rather than merely omitted. A second mechanism would be a second set
/// of semantics to keep in step.
///
/// Two rules:
/// <list type="bullet">
/// <item><description>
/// <b>A user override always wins.</b> If the operator has written a value or removed a field, a binding must not
/// change it - the bindings supply DEFAULT behaviour, never a correction to a deliberate edit.
/// </description></item>
/// <item><description>
/// <b>A text-only binding contributes nothing.</b> It describes no image, so there is nothing for it to replace.
/// </description></item>
/// </list>
/// </remarks>
public static class ReferenceBindingPromptRemoval
{
    /// <summary>
    /// The overrides to apply, with binding-derived removals merged in behind the operator's own.
    /// Returns the operator's overrides unchanged when there is nothing to derive, so the common case allocates
    /// nothing and cannot alter behaviour.
    /// </summary>
    public static ScenePromptOverrides? Merge(
        ScenePromptOverrides? userOverrides,
        IReadOnlyList<ReferenceApplicationSelection>? bindings,
        IReadOnlyList<ScenePromptFieldOverride>? additionalDerived = null)
    {
        var derived = Derive(bindings);
        if (additionalDerived is { Count: > 0 })
        {
            derived = [.. derived, .. additionalDerived];
        }

        if (derived.Count == 0)
        {
            return userOverrides;
        }

        var merged = new ScenePromptOverrides
        {
            Fields = [.. (userOverrides?.Fields ?? [])],
            RemovedCharacters = [.. (userOverrides?.RemovedCharacters ?? [])]
        };

        var claimed = new HashSet<string>(merged.Fields.Select(field => field.ElementKey), StringComparer.OrdinalIgnoreCase);
        foreach (var field in derived)
        {
            if (claimed.Add(field.ElementKey))
            {
                merged.Fields.Add(field);
            }
        }

        return merged;
    }

    /// <summary>
    /// The removals a set of bindings implies, in the order the bindings were given.
    /// </summary>
    public static IReadOnlyList<ScenePromptFieldOverride> Derive(
        IReadOnlyList<ReferenceApplicationSelection>? bindings)
    {
        if (bindings is null || bindings.Count == 0)
        {
            return [];
        }

        var fields = new List<ScenePromptFieldOverride>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var binding in bindings)
        {
            if (SlotKindFor(binding) is not { } slotKind)
            {
                continue;
            }

            foreach (var scope in StepPromptElementPlan.ScopesFor(slotKind, binding.ActorKey))
            {
                if (seen.Add(scope))
                {
                    fields.Add(new ScenePromptFieldOverride { ElementKey = scope, Removed = true });
                }
            }
        }

        return fields;
    }

    /// <summary>
    /// The removals a character LoRA implies (B-166 D6). A LoRA trained on a character carries that character's
    /// identity the way a body reference does, so the prompt must stop describing the appearance the model is already
    /// being conditioned on — otherwise the text competes with the LoRA and the render drifts between the two.
    ///
    /// <para>
    /// FACE and BUILD are both removed. The LoRA is trained on the whole character (B-122's dataset is body-complete),
    /// not on a face plate, so "the face is supplied, the build is text" would re-describe a body the LoRA already
    /// carries — and the operator sees the character's appearance written out beside a LoRA that is supposed to own it
    /// (reported live 2026-11-06). Clothing remains text-controlled until it is measured (D6).
    /// </para>
    /// <para>
    /// The LoRA names a character by its TEMPLATE profile id, which is not necessarily the scenario character id the
    /// compiled brief freezes (<c>characterId</c>) or the participant key the brief addresses it by (<c>p0</c>).
    /// Measured live 2026-11-06: Becky's artifact carried <c>de351eb3…</c>, while her brief entry carried
    /// <c>f58f959a…</c> and <c>p0</c>. So the removal key is resolved against the BRIEF — by profile id first, then by
    /// the artifact's character name, and finally by the trigger token's own name segment — and a LoRA that resolves to
    /// nobody in this brief is refused instead of silently suppressing nothing.
    /// </para>
    /// </summary>
    public static IReadOnlyList<ScenePromptFieldOverride> DeriveForCharacterLoras(
        IReadOnlyList<ResolvedCharacterLora>? loras,
        CompiledMediaBrief? brief = null)
    {
        if (loras is not { Count: > 0 })
        {
            return [];
        }

        var fields = new List<ScenePromptFieldOverride>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var lora in loras)
        {
            var key = brief is null
                ? lora.CharacterProfileId?.Trim()
                : ResolveCharacterKey(brief, lora);
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidOperationException(
                    $"Character LoRA artifact '{lora.ArtifactId}' resolves to no character, so the prompt cannot know "
                    + "whose appearance the LoRA supplies. Fix the artifact's character ownership.");
            }

            // A Body reference owns exactly the face and the build; a character LoRA owns the same pair.
            foreach (var scope in StepPromptElementPlan.ScopesFor(ImageStepSlotKind.Body, key))
            {
                if (seen.Add(scope))
                {
                    fields.Add(new ScenePromptFieldOverride { ElementKey = scope, Removed = true });
                }
            }
        }

        return fields;
    }

    /// <summary>
    /// The names and participant keys of the brief characters these LoRAs resolve to, for the prompt contract's NAME
    /// ANCHOR check (B-166 D9). A LoRA anchors a name exactly as a reference image does, but the artifact's own
    /// character label may be an unresolvable template id — so the anchor is the brief's own name for the person.
    /// </summary>
    public static IReadOnlySet<string> ResolvedCharacterNames(
        IReadOnlyList<ResolvedCharacterLora>? loras,
        CompiledMediaBrief brief)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (loras is not { Count: > 0 })
        {
            return names;
        }

        foreach (var lora in loras)
        {
            var member = ResolveCastMember(brief, lora);
            if (!string.IsNullOrWhiteSpace(member.Name)) names.Add(member.Name);
            if (!string.IsNullOrWhiteSpace(member.ProfileKey)) names.Add(member.ProfileKey);
        }

        return names;
    }

    /// <summary>
    /// The key the compiled brief addresses this LoRA's character by: its participant profile key (<c>p0</c>) when the
    /// brief carries one, then its recorded name. A LoRA names its character by a TEMPLATE id, and the scenario the
    /// brief freezes is an instance — the two are different id spaces, so matching the template id against the brief's
    /// <c>characterId</c> alone suppressed nothing (see <see cref="DeriveForCharacterLoras"/>).
    /// </summary>
    private static string ResolveCharacterKey(CompiledMediaBrief brief, ResolvedCharacterLora lora)
        => KeyOf(ResolveCastMember(brief, lora));

    /// <summary>The brief character a LoRA resolves to, or a refusal naming why the two could not be joined.</summary>
    private static FrozenCastMember ResolveCastMember(CompiledMediaBrief brief, ResolvedCharacterLora lora)
    {
        var cast = ReadFrozenCast(brief);
        var profileId = lora.CharacterProfileId?.Trim();
        var name = lora.CharacterName?.Trim();

        var byId = cast.FirstOrDefault(member =>
            !string.IsNullOrWhiteSpace(profileId)
            && string.Equals(member.CharacterId, profileId, StringComparison.OrdinalIgnoreCase));
        if (byId is not null)
        {
            return byId;
        }

        var byName = cast
            .Where(member => !string.IsNullOrWhiteSpace(name)
                && string.Equals(member.Name, name, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (byName.Count == 1)
        {
            return byName[0];
        }

        if (byName.Count > 1)
        {
            throw new InvalidOperationException(
                $"Character LoRA artifact '{lora.ArtifactId}' resolves to '{name}', which names {byName.Count} characters "
                + $"in the compiled brief ({DescribeCast(cast)}). The prompt cannot tell whose appearance the LoRA "
                + "supplies, so it will not suppress either one.");
        }

        // Last resort: the trigger token often carries the character's name ("ohwx-becky"). Live 2026-11-06, the
        // artifact's template id (de351eb3…) was not the scenario instance id the brief freezes (f58f959a…) and the
        // profile row that would have named it was gone, so neither the id nor the resolved name could join. The token
        // is the last recorded word that identifies the person; match a whole token SEGMENT against a cast name (never
        // a substring), and only when exactly one character answers to it.
        var tokenMatches = cast
            .Where(member => member.Name is { Length: > 0 } castName
                && TokenSegments(lora.TriggerToken).Any(segment =>
                    string.Equals(segment, castName, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        if (tokenMatches.Count == 1)
        {
            return tokenMatches[0];
        }

        throw new InvalidOperationException(
            $"Character LoRA artifact '{lora.ArtifactId}' resolves to character '{lora.CharacterName}' "
            + $"({lora.CharacterProfileId}), which the compiled Still brief does not contain; it contains "
            + $"{DescribeCast(cast)}. A removal that resolves to nobody suppresses nothing, and the prompt would go on "
            + "describing the appearance the LoRA supplies.");
    }

    /// <summary>The name-like segments of a trigger token — <c>ohwx-becky</c> yields <c>ohwx</c> and <c>becky</c>.</summary>
    private static IEnumerable<string> TokenSegments(string? triggerToken)
        => string.IsNullOrWhiteSpace(triggerToken)
            ? []
            : triggerToken
                .Split(['-', '_', ' ', '.', ':', '/', '\\'], StringSplitOptions.RemoveEmptyEntries)
                .Where(segment => segment.Length >= 3);

    private static string KeyOf(FrozenCastMember member)
        => member.ProfileKey ?? member.Name ?? member.CharacterId
            ?? throw new InvalidOperationException(
                "A frozen character in the compiled brief carries no profileKey, name or characterId, so a character "
                + "LoRA cannot address it.");

    private static string DescribeCast(IReadOnlyList<FrozenCastMember> cast)
    {
        if (cast.Count == 0)
        {
            return "no frozen characters at all";
        }

        return string.Join(
            ", ",
            cast.Select(member => member.ProfileKey is { Length: > 0 } key
                ? member.Name is { Length: > 0 } name ? $"{key} ({name})" : key
                : member.Name ?? member.CharacterId ?? "an unnamed character"));
    }

    private static IReadOnlyList<FrozenCastMember> ReadFrozenCast(CompiledMediaBrief brief)
    {
        try
        {
            if (JsonNode.Parse(brief.SemanticInputSnapshotJson) is JsonObject root
                && root["frozenState"] is JsonObject frozen
                && frozen["characters"] is JsonArray characters)
            {
                return characters
                    .OfType<JsonObject>()
                    .Select(character => new FrozenCastMember(
                        Text(character, "characterId"),
                        Text(character, "name"),
                        Text(character, "profileKey")))
                    .ToList();
            }
        }
        catch (JsonException)
        {
            // An unreadable snapshot is refused by the projection that owns it; a character LoRA cannot resolve
            // against it, and the message below names that condition rather than guessing a key.
        }

        return [];
    }

    private static string? Text(JsonObject node, string property)
        => node[property] is JsonValue value && value.TryGetValue<string>(out var text)
            && !string.IsNullOrWhiteSpace(text)
                ? text.Trim()
                : null;

    private sealed record FrozenCastMember(string? CharacterId, string? Name, string? ProfileKey);

    /// <summary>
    /// Whether this binding takes a prompt element over at all - the one filter <see cref="Derive"/> applies and the
    /// one the caller must apply before it may remove anything, so a caller cannot act on a binding this refuses.
    ///
    /// <para>
    /// Two rules decide it. A binding that supplies no image replaces nothing (a skeleton counts as supplying one: it
    /// is a reference image like any other, and it is what makes the stance prose redundant), and a binding whose
    /// strategy is <c>TextOnly</c> supplies nothing either however much it carries. Both are the SAME rules
    /// <see cref="ReferenceApplicationSelection.SuppliesImage"/> and the reference rules state elsewhere.
    /// </para>
    /// </summary>
    public static bool ImpliesRemoval(ReferenceApplicationSelection binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        return SlotKindFor(binding) is not null;
    }

    /// <summary>
    /// The slot a binding removes prose for, or null when it removes nothing: it supplies no image, its strategy means
    /// text rather than an image, it names no slot kind, or it is a per-character element with no character to address.
    /// </summary>
    /// <remarks>
    /// A per-character element can only be addressed when the binding names the character. Until the caller supplies
    /// an actor key there is nothing to point the removal at, and guessing which character the operator meant is
    /// exactly the kind of silent substitution the RP rules forbid - so this derives nothing rather than removing the
    /// wrong prose.
    /// </remarks>
    private static ImageStepSlotKind? SlotKindFor(ReferenceApplicationSelection binding)
    {
        if (!binding.SuppliesImage
            || string.Equals(binding.Strategy, "TextOnly", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (ReferenceBindingShape.SlotKindOf(binding) is not { } slotKind)
        {
            return null;
        }

        if (ImageStepSlotBlueprint.ActorKeyRequirementFor(slotKind) == ImageStepActorKeyRequirement.Required
            && string.IsNullOrWhiteSpace(binding.ActorKey))
        {
            return null;
        }

        return slotKind;
    }
}
