using System.Text;
using DreamGenClone.Application.StoryAnalysis.Models;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.StoryAnalysis;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Web.Application.RolePlay.Prompts.Slots;

/// <summary>
/// Slot 5, Zone B — Actor-aware character data. Full self + partners, comparison-only for non-present.
/// Merged appearance + behavioral text. Trimmable (priority 2).
/// FR-010, FR-011.
/// </summary>
public sealed class CharacterDataSlot : IPromptSlot
{
    private readonly ILogger<CharacterDataSlot> _logger;

    public PromptSlotId Id => PromptSlotId.CharacterData;
    public PromptZone Zone => PromptZone.B;
    public int Order => 5;
    public bool IsTrimEligible => true;

    public CharacterDataSlot(ILogger<CharacterDataSlot> logger)
    {
        _logger = logger;
    }

    public bool ShouldWrite(PromptBuildContext context) => true;

    public Task<string> WriteAsync(PromptBuildContext context, CancellationToken ct)
    {
        var profile = context.ActorProfile;
        var session = context.Session;
        var scenario = context.Scenario;
        var characters = scenario.Characters;
        var variant = context.Variant;

        var sb = new StringBuilder();

        // ── Narrative variant: all characters, lighter format ──
        if (variant == PromptVariant.Narrative || profile.Kind == ActorProfileKind.Narrative)
        {
            sb.AppendLine("Characters in this scene:");
            foreach (var character in characters)
            {
                if (string.IsNullOrWhiteSpace(character.Name)) continue;
                var roleText = string.IsNullOrWhiteSpace(character.Role)
                    ? string.Empty
                    : $" [Role: {character.Role.Trim()}]";
                sb.AppendLine($"  {character.Name}{roleText}");

                // Lighter format: use rich character data if available.
                if (context.CharacterDetails is not null &&
                    context.CharacterDetails.TryGetValue(character.Id, out var detail))
                {
                    if (!string.IsNullOrWhiteSpace(detail.Description))
                        sb.AppendLine($"    {detail.Description.Trim()}");
                    if (!string.IsNullOrWhiteSpace(detail.AppearanceText))
                        sb.AppendLine($"    {detail.AppearanceText}");
                    // B-196: the character's KNOWN wardrobe — linked garments plus the stat-driven lean line. A
                    // character with no links carries none, so the prompt is byte-identical to the pre-B-196 output.
                    if (!string.IsNullOrWhiteSpace(detail.WardrobeText))
                        sb.AppendLine(detail.WardrobeText);
                }
            }

            AppendCharacterRoleIntents(sb, characters);
            return Task.FromResult(sb.ToString().TrimEnd());
        }

        // ── Character variant: full self + partners, comparison-only for non-present ──
        var isPresent = new HashSet<string>(profile.PresentCharacterIds, StringComparer.OrdinalIgnoreCase);
        var actorName = profile.ActorName;

        // Persona (Player actor)
        if (profile.Kind == ActorProfileKind.Player)
        {
            // Full self
            if (!string.IsNullOrWhiteSpace(session.PersonaDescription))
            {
                sb.AppendLine($"POV Persona ({session.PersonaName}):");
                sb.AppendLine(session.PersonaDescription.Trim());
                var personaAppearance = PhysicalAttributesFormatter.FormatBlock(
                    session.PersonaPhysicalAttributes, session.PersonaGender);
                if (!string.IsNullOrEmpty(personaAppearance))
                    sb.AppendLine(personaAppearance);

                // Intimate behavioral self-awareness for persona
                if (session.PersonaPhysicalAttributes is not null)
                {
                    var awarenessLevel = ResolvePersonaAwarenessLevel(session);
                    var selfAwareness = IntimateBehavioralTextBuilder.BuildSelfAwarenessText(
                        session.PersonaPhysicalAttributes, session.PersonaGender,
                        awarenessLevel, session.PersonaName);
                    if (!string.IsNullOrEmpty(selfAwareness))
                        sb.AppendLine(selfAwareness);
                }

                // B-196: the persona's KNOWN wardrobe, resolved through the persona character's own detail. The
                // persona is an ordinary cast member for wardrobe purposes: linked garments render, unlinked do not.
                if (!string.IsNullOrWhiteSpace(session.PersonaCharacterId)
                    && context.CharacterDetails is not null
                    && context.CharacterDetails.TryGetValue(session.PersonaCharacterId, out var personaDetail)
                    && !string.IsNullOrWhiteSpace(personaDetail.WardrobeText))
                {
                    sb.AppendLine(personaDetail.WardrobeText);
                }
            }
            else if (session.PersonaName != "You")
            {
                sb.AppendLine($"POV Persona: {session.PersonaName}");
            }
        }
        else
        {
            // NPC actor: render self-description from character details.
            var selfChar = characters.FirstOrDefault(c =>
                string.Equals(c.Name, actorName, StringComparison.OrdinalIgnoreCase));
            if (selfChar is not null && context.CharacterDetails is not null &&
                context.CharacterDetails.TryGetValue(selfChar.Id, out var selfDetail))
            {
                sb.AppendLine($"POV Character: {actorName}");
                if (!string.IsNullOrWhiteSpace(selfDetail.Description))
                    sb.AppendLine($"  {selfDetail.Description.Trim()}");
                if (!string.IsNullOrWhiteSpace(selfDetail.AppearanceText))
                    sb.AppendLine($"  {selfDetail.AppearanceText}");
                if (!string.IsNullOrWhiteSpace(selfDetail.WardrobeText))
                    sb.AppendLine(selfDetail.WardrobeText);
            }
        }

        // Other characters
        sb.AppendLine("Characters in this scene:");
        foreach (var character in characters)
        {
            if (string.IsNullOrWhiteSpace(character.Name)) continue;

            // Skip persona - already rendered above.
            if (profile.Kind == ActorProfileKind.Player &&
                string.Equals(character.Name, session.PersonaName, StringComparison.OrdinalIgnoreCase))
                continue;

            // Skip self for NPC actors (already rendered as POV)
            if (profile.Kind != ActorProfileKind.Player &&
                string.Equals(character.Name, actorName, StringComparison.OrdinalIgnoreCase))
                continue;

            var isCharPresent = isPresent.Contains(character.Id);
            var roleText = string.IsNullOrWhiteSpace(character.Role)
                ? string.Empty
                : $" [Role: {character.Role.Trim()}]";

            if (!isCharPresent)
            {
                // Comparison-only: one line with endowment/stamina/skill reference.
                sb.AppendLine($"  {character.Name}{roleText} (comparison reference only)");
                if (context.CharacterDetails is not null &&
                    context.CharacterDetails.TryGetValue(character.Id, out var detail))
                {
                    if (!string.IsNullOrWhiteSpace(detail.ComparisonText))
                        sb.AppendLine($"    {detail.ComparisonText}");
                }
            }
            else
            {
                // Full detail for present characters.
                sb.AppendLine($"  {character.Name}{roleText}:");
                if (context.CharacterDetails is not null &&
                    context.CharacterDetails.TryGetValue(character.Id, out var detail))
                {
                    if (!string.IsNullOrWhiteSpace(detail.Description))
                        sb.AppendLine($"    {detail.Description.Trim()}");
                    if (!string.IsNullOrWhiteSpace(detail.AppearanceText))
                        sb.AppendLine($"    {detail.AppearanceText}");
                    // B-196: the character's KNOWN wardrobe — present characters carry it, comparison-only ones do
                    // not (the same full-data vs comparison split the description and appearance follow).
                    if (!string.IsNullOrWhiteSpace(detail.WardrobeText))
                        sb.AppendLine(detail.WardrobeText);
                }
            }
        }

        AppendCharacterRoleIntents(sb, characters);

        _logger.LogDebug(
            "CharacterDataSlot: SessionId={SessionId} Variant={Variant} Kind={Kind} Actor={Actor} CharCount={CharCount}",
            context.Session.Id, variant, profile.Kind, actorName, characters.Count);

        return Task.FromResult(sb.ToString().TrimEnd());
    }

    /// <summary>
    /// Appends the per-role narrative job (role intents) for each character whose
    /// role is recognized by <see cref="SteerRoleIntentCatalog"/>. Sourced from the
    /// single catalog — no fallback text; unknown/unassigned roles are omitted so the
    /// prompt stays state-neutral and non-prescriptive for scripts.
    /// For OtherMan characters with configured <see cref="ScenarioCharacter.SeductionArchetypes"/>,
    /// appends a "Seduction style:" line with guidance from <see cref="SeductionArchetypeCatalog"/>.
    /// </summary>
    private static void AppendCharacterRoleIntents(StringBuilder sb, IReadOnlyList<ScenarioCharacter> characters)
    {
        var roleIntents = new List<(string Name, string Role, string Intent)>();
        foreach (var character in characters)
        {
            if (string.IsNullOrWhiteSpace(character.Name) || string.IsNullOrWhiteSpace(character.Role))
                continue;

            var role = character.Role.Trim();
            var context = SteerRoleIntentCatalog.GetRoleContext(role);

            // Skip the generic fallback for unknown roles — only recognized roles carry a role intent.
            if (string.Equals(context, "No specific narrative role — steer based on recent scene context and character disposition.", StringComparison.OrdinalIgnoreCase))
                continue;

            roleIntents.Add((character.Name.Trim(), role, context));
        }

        if (roleIntents.Count == 0)
            return;

        sb.AppendLine();
        sb.AppendLine("Character Role Intents:");
        foreach (var (name, role, context) in roleIntents)
        {
            sb.AppendLine($"  {name} ({role}): {context}");

            // B-078: Append seduction archetype guidance for OtherMan characters with archetypes configured.
            var character = characters.FirstOrDefault(c =>
                string.Equals(c.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(c.Role?.Trim(), role, StringComparison.OrdinalIgnoreCase));
            if (character is not null
                && string.Equals(role, "OtherMan", StringComparison.OrdinalIgnoreCase)
                && character.SeductionArchetypes is { Count: > 0 })
            {
                var guidance = SeductionArchetypeCatalog.BuildGuidance(character.SeductionArchetypes);
                if (!string.IsNullOrWhiteSpace(guidance))
                {
                    sb.AppendLine($"  Seduction style: {guidance}");
                }
            }
        }
    }

    public string Trim(string text, int maxChars)
    {
        if (text.Length <= maxChars) return text;

        // B-196: the KNOWN-wardrobe block drops WHOLE before any truncation. It is one labelled section per
        // character; truncating mid-item would leave a garment named with no prose (or a lean line naming a garment
        // that is no longer listed), which is worse than dropping the section and letting the scene dress the cast
        // from the turn evidence alone.
        var withoutWardrobe = DropWardrobeBlocks(text);
        if (withoutWardrobe.Length <= maxChars) return withoutWardrobe;

        // Trim non-present character data first, then from end. At least one character survives a zero budget, the
        // same floor the previous clamp enforced.
        var keep = maxChars < 1 ? 1 : maxChars;
        return withoutWardrobe[..keep];
    }

    /// <summary>
    /// Removes every KNOWN-wardrobe block (the header line through the block's last line) from the slot's text. A
    /// block starts at a "  Known wardrobe (" line and runs until the next line that is not part of it — a garment
    /// bullet ("    - ") or the lean line ("  Right now (").
    /// </summary>
    private static string DropWardrobeBlocks(string text)
    {
        var lines = text.Split('\n');
        var kept = new List<string>(lines.Length);
        var inBlock = false;
        foreach (var line in lines)
        {
            var trimmed = line.TrimEnd('\r');
            if (trimmed.StartsWith("  Known wardrobe (", StringComparison.Ordinal))
            {
                inBlock = true;
                continue;
            }

            if (inBlock)
            {
                if (trimmed.StartsWith("    - ", StringComparison.Ordinal)
                    || trimmed.StartsWith("  Right now (", StringComparison.Ordinal))
                {
                    continue;
                }

                inBlock = false;
            }

            kept.Add(line);
        }

        return string.Join('\n', kept);
    }

    private static int? ResolvePersonaAwarenessLevel(RolePlaySession session)
    {
        // Default to moderate (level 2) for MVP; configurable in later phases.
        return 2;
    }
}
