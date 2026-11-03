using System.Text;
using DreamGenClone.Domain.RolePlay;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Web.Application.RolePlay.Prompts.Slots;

/// <summary>
/// Slot 7, Zone B — Current location: full detail for current scene, one-line for occupied,
/// others omitted. Trimmable (priority 5). FR-013.
/// </summary>
public sealed class CurrentLocationSlot : IPromptSlot
{
    private readonly ILogger<CurrentLocationSlot> _logger;

    public PromptSlotId Id => PromptSlotId.CurrentLocation;
    public PromptZone Zone => PromptZone.B;
    public int Order => 7;
    public bool IsTrimEligible => true;

    public CurrentLocationSlot(ILogger<CurrentLocationSlot> logger)
    {
        _logger = logger;
    }

    public bool ShouldWrite(PromptBuildContext context) => true;

    public Task<string> WriteAsync(PromptBuildContext context, CancellationToken ct)
    {
        // var currentScene = session.AdaptiveState?.CurrentSceneLocation;  // DEBUG: commented out
        var scenario = context.Scenario;

        var sb = new StringBuilder();
        sb.AppendLine("Current Location:");

        // B-168: the resolved location-node texts. The world is a SEPARATE ambient element (never a prefix of the
        // node's prose), and the hidden-vantage text is present only when this prompt's actor is on the voyeur path —
        // the resolver already gated it, so this slot never has to know which character it is writing for.
        if (context.LocationTexts is { } texts)
        {
            if (!string.IsNullOrWhiteSpace(texts.WorldAmbient))
            {
                sb.AppendLine($"  Setting: {texts.WorldAmbient}");
            }

            if (!string.IsNullOrWhiteSpace(texts.NodePlace))
            {
                sb.AppendLine($"  Scene: {texts.NodePlace}");
            }

            if (!string.IsNullOrWhiteSpace(texts.VoyeurText))
            {
                sb.AppendLine($"  Hidden vantage: {texts.VoyeurText}");
            }
        }

        // B-169 FR-4: the actor's vantage, a sibling of the location texts so it renders even when LocationTexts is null.
        if (context.ViewTexts is { } view && !string.IsNullOrWhiteSpace(view.ViewContext))
        {
            sb.AppendLine($"  View: {view.ViewContext}");
        }

        // DEBUG: Commented out — "Scene: X" with full layout description tells the model
        // which specific location it "is" at, overriding character-written location cues.
        // Characters should drive location through their own writing; the prompt should
        // provide world awareness without dictating position.
        //
        // var currentLocationName = !string.IsNullOrWhiteSpace(currentScene)
        //     ? currentScene.Trim()
        //     : context.Scenario.DefaultStartingLocationName;
        //
        // if (!string.IsNullOrWhiteSpace(currentLocationName))
        // {
        //     sb.AppendLine($"  Scene: {currentLocationName}");
        //     var currentLocationData = scenario.Locations
        //         .FirstOrDefault(l => string.Equals(l.Name, currentLocationName, StringComparison.OrdinalIgnoreCase));
        //     if (currentLocationData is not null && !string.IsNullOrWhiteSpace(currentLocationData.Description))
        //     {
        //         sb.AppendLine($"  {currentLocationData.Description!.Trim()}");
        //     }
        // }
        // else
        // {
        //     sb.AppendLine("  Scene: Unknown");
        // }

        // Keep other locations for world awareness (no current-scene designation).

        // ── All locations: full name + full description ──
        var otherLocations = scenario.Locations
            .Where(l => !string.IsNullOrWhiteSpace(l.Name))
            .ToList();

        if (otherLocations.Count > 0)
        {
            sb.AppendLine("  Other locations in this world:");
            foreach (var loc in otherLocations)
            {
                sb.AppendLine($"    - {loc.Name!.Trim()}");
                if (!string.IsNullOrWhiteSpace(loc.Description))
                {
                    sb.AppendLine($"      {loc.Description!.Trim()}");
                }
            }
        }

        return Task.FromResult(sb.ToString().TrimEnd());
    }

    /// <summary>
    /// Line-level trim order (B-169 Q16): <c>Setting</c> &gt; <c>Scene</c> &gt; <c>Hidden vantage</c> &gt; <c>View</c> &gt;
    /// <c>Other locations</c>. Pressure drops from the TAIL first, so the new view element can never push the gated
    /// voyeur text out before itself, and "Other locations" always goes before any current-scene element.
    /// </summary>
    public string Trim(string text, int maxChars)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxChars)
            return text;

        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        if (lines.Count == 0) return text;

        var otherStart = lines.FindIndex(line =>
            line.StartsWith("  Other locations", StringComparison.OrdinalIgnoreCase));
        var kept = (otherStart >= 0 ? lines.Take(otherStart) : lines).ToList();

        string Build(IEnumerable<string> candidate) => string.Join(Environment.NewLine, candidate).TrimEnd();

        // Drop the tail sections in order until the text fits.
        var candidates = new List<List<string>> { kept.ToList() };
        foreach (var prefix in new[] { "  View:", "  Hidden vantage:", "  Scene:" })
        {
            var without = candidates[^1]
                .Where(line => !line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .ToList();
            candidates.Add(without);
        }

        foreach (var candidate in candidates)
        {
            var built = Build(candidate);
            if (built.Length <= maxChars)
            {
                return built;
            }
        }

        // Even the header + Setting is over budget: truncate it, never return something longer than asked.
        var last = Build(candidates[^1]);
        return last[..Math.Min(maxChars, last.Length)].TrimEnd();
    }
}
