using DreamGenClone.Application.StoryAnalysis.Models;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Resolves the B-196 wardrobe text element for one prompt build: every scenario character's KNOWN wardrobe, composed
/// from the character's linked items (name, RP prose, hint labels, context note) plus the stat-driven lean line when
/// the character's current state matches a configured rule.
/// </summary>
/// <remarks>
/// One resolution path: the character→links resolution is <see cref="ICharacterWardrobeReadinessResolver"/>'s (B-127's
/// owner resolution beneath it), and the lean evaluation is <see cref="WardrobeLeanRuleEvaluator"/>'s — the same rules
/// and runtime snapshot the Studio pre-fill reads. Nothing here is a second mechanism.
///
/// <para>
/// The three documented absences, none of which is a fallback:
/// a character with NO LINKS contributes no block (the prompt is byte-identical to the pre-B-196 output for them);
/// a character whose owner cannot resolve contributes no block with a debug log (no identity, no wardrobe — the same
/// treatment the canonical-appearance resolution gives a character with no body card);
/// no matching lean rule contributes no lean line (the block is the base output).
/// A BROKEN LINK is none of those: it fails the prompt build by name, because a link pointing at a missing or
/// non-wardrobe asset is a data fault the operator must fix, not a gap to paper over.
/// </para>
/// </remarks>
public interface ICharacterWardrobeTextResolver
{
    /// <summary>
    /// The wardrobe text per character id, or null when NO character in the list has a block — in which case the
    /// prompt keeps its previous output rather than gaining an empty section.
    /// </summary>
    Task<IReadOnlyDictionary<string, string>?> ResolveAsync(
        IReadOnlyList<ScenarioCharacter> characters,
        RolePlaySession session,
        CancellationToken cancellationToken = default);
}

public sealed class CharacterWardrobeTextResolver : ICharacterWardrobeTextResolver
{
    private readonly ICharacterWardrobeReadinessResolver _readiness;
    private readonly IWardrobeLeanRuleService _leanRules;
    private readonly ILogger<CharacterWardrobeTextResolver> _logger;

    public CharacterWardrobeTextResolver(
        ICharacterWardrobeReadinessResolver readiness,
        IWardrobeLeanRuleService leanRules,
        ILogger<CharacterWardrobeTextResolver> logger)
    {
        _readiness = readiness;
        _leanRules = leanRules;
        _logger = logger;
    }

    public async Task<IReadOnlyDictionary<string, string>?> ResolveAsync(
        IReadOnlyList<ScenarioCharacter> characters,
        RolePlaySession session,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(characters);
        ArgumentNullException.ThrowIfNull(session);
        if (characters.Count == 0)
        {
            return null;
        }

        var rules = await _leanRules.ListAsync(cancellationToken);
        var blocks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var character in characters)
        {
            if (string.IsNullOrWhiteSpace(character.Id))
            {
                continue;
            }

            IReadOnlyList<CharacterWardrobeReadinessItem>? items;
            try
            {
                items = await _readiness.TryResolveForOwnerAsync(character.Id, cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                // A broken link is a data fault: the prompt build fails by name instead of writing a scene around a
                // garment that does not exist.
                throw new InvalidOperationException(
                    $"Wardrobe text for character '{character.Name}' could not be resolved: "
                    + exception.Message, exception);
            }

            if (items is null)
            {
                _logger.LogDebug(
                    "No wardrobe text for character {CharacterId}: the character has no identity owner, so it has "
                    + "no known wardrobe.",
                    character.Id);
                continue;
            }

            if (items.Count == 0)
            {
                continue;
            }

            var lean = EvaluateLean(rules, character.Id, session);
            var block = ComposeBlock(character, items, lean);
            if (!string.IsNullOrWhiteSpace(block))
            {
                blocks[character.Id] = block;
            }
        }

        return blocks.Count == 0 ? null : blocks;
    }

    /// <summary>
    /// The character's current lean, from the SAME rules and the SAME runtime snapshot the Studio pre-fill reads. A
    /// character with no runtime snapshot has no lean — the documented absence, never a guessed neutral.
    /// </summary>
    private WardrobeLeanMatch EvaluateLean(
        IReadOnlyList<WardrobeLeanRule> rules,
        string characterId,
        RolePlaySession session)
    {
        var snapshot = session.AdaptiveState.CharacterSnapshots.FirstOrDefault(candidate =>
            string.Equals(candidate.CharacterId, characterId, StringComparison.OrdinalIgnoreCase));
        if (snapshot is null)
        {
            return WardrobeLeanMatch.None;
        }

        var state = new WardrobeLeanCharacterState(
            snapshot.CharacterRole,
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Desire"] = snapshot.Desire,
                ["Restraint"] = snapshot.Restraint,
                ["Dominance"] = snapshot.Dominance,
                ["Loyalty"] = snapshot.Loyalty,
                ["SelfRespect"] = snapshot.SelfRespect
            },
            snapshot.RuntimeEncounterStats);
        return WardrobeLeanRuleEvaluator.EvaluateDetailed(rules, state);
    }

    private static string? ComposeBlock(
        ScenarioCharacter character,
        IReadOnlyList<CharacterWardrobeReadinessItem> items,
        WardrobeLeanMatch lean)
    {
        var name = string.IsNullOrWhiteSpace(character.Name) ? "This character" : character.Name.Trim();
        var lines = new List<string>(items.Count + 2)
        {
            "  Known wardrobe (prefer these when the scene calls for clothing; the scene may still dress them in "
            + "something else when it demands it):"
        };

        foreach (var item in items)
        {
            lines.Add(ComposeItemLine(item));
        }

        if (lean.PreferredHints != WardrobeGarmentHint.None)
        {
            lines.Add(ComposeLeanLine(name, items, lean));
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// One garment: name, then its hint labels, then its prose, then the operator's context note. An item with no
    /// hints renders name + prose only; one with neither renders the name alone — it is still a known garment.
    /// </summary>
    private static string ComposeItemLine(CharacterWardrobeReadinessItem item)
    {
        var parts = new List<string>(3);
        var hints = WardrobeGarmentHintCatalog.ToList(item.Asset.WardrobeHints);
        if (hints.Count > 0)
        {
            parts.Add(string.Join(", ", hints.Select(hint => LowercaseFirst(WardrobeGarmentHintCatalog.LabelOf(hint)))));
        }

        if (!string.IsNullOrWhiteSpace(item.Asset.NarrativeDescription))
        {
            parts.Add(item.Asset.NarrativeDescription!.Trim());
        }

        var line = $"    - {item.Asset.Name}";
        if (parts.Count > 0)
        {
            line += $" — {string.Join(". ", parts)}";
        }

        if (!string.IsNullOrWhiteSpace(item.Link.ContextNote))
        {
            line += $" ({item.Link.ContextNote!.Trim()})";
        }

        return line;
    }

    /// <summary>
    /// The lean line: the character's REAL stat values for the rules that matched, the preferred hints in prose, and
    /// the garments the lean names — preferred first, then the out-of-lean ones it is weighed against. The lean NAMES,
    /// it never removes: every garment stays listed above.
    /// </summary>
    private static string ComposeLeanLine(
        string characterName,
        IReadOnlyList<CharacterWardrobeReadinessItem> items,
        WardrobeLeanMatch lean)
    {
        var stats = string.Join(", ", lean.MatchedStats.Select(stat => $"{stat.StatName} {stat.Value}"));
        var hintLabels = WardrobeGarmentHintCatalog
            .ToList(lean.PreferredHints)
            .Select(hint => LowercaseFirst(WardrobeGarmentHintCatalog.LabelOf(hint)))
            .ToList();
        var hintsText = hintLabels.Count == 1
            ? hintLabels[0]
            : string.Join(" or ", hintLabels);

        var preferred = items
            .Where(item => item.Asset.WardrobeHints is { } hints && (hints & lean.PreferredHints) != 0)
            .Select(item => $"the {item.Asset.Name}")
            .ToList();
        var others = items
            .Where(item => item.Asset.WardrobeHints is not { } hints || (hints & lean.PreferredHints) == 0)
            .Select(item => $"the {item.Asset.Name}")
            .ToList();

        var naming = preferred.Count switch
        {
            0 => string.Empty,
            1 when others.Count == 0 => preferred[0],
            1 => $"{preferred[0]} rather than {string.Join(" or ", others)}",
            _ => $"{string.Join(", ", preferred)} rather than {string.Join(" or ", others)}"
        };

        var line = $"  Right now ({stats}) {characterName} leans towards {hintsText} garments";
        if (naming.Length > 0)
        {
            line += $" — {naming}";
        }

        return line + ".";
    }

    private static string LowercaseFirst(string text) =>
        text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text[1..];
}
