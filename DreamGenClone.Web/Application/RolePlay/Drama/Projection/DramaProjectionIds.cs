namespace DreamGenClone.Web.Application.RolePlay.Drama.Projection;

/// <summary>
/// T-S2-41: the stable ids the compatibility projector writes into the legacy transcript. Keying every projected row by
/// the committed <c>StepId</c> is what makes a re-projection an upsert instead of a duplicate (DATA-MODEL 9.4), and it
/// lets the image-explicitness port (DATA-MODEL 9.3) recover the committed step from the interaction the operator picked.
/// </summary>
public static class DramaProjectionIds
{
    private const string Prefix = "drama:";
    private const string PositionMarker = ":position:";
    private const string CloseMarker = ":close";

    /// <summary>The reader interaction of one rendered position: <c>drama:&lt;stepId&gt;:position:&lt;agentId&gt;</c>.</summary>
    public static string PositionInteractionId(string stepId, string agentId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stepId);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        return Prefix + stepId + PositionMarker + agentId;
    }

    /// <summary>The reader close of one step: <c>drama:&lt;stepId&gt;:close</c>.</summary>
    public static string CloseInteractionId(string stepId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stepId);

        return Prefix + stepId + CloseMarker;
    }

    /// <summary>Recovers the committed step id from a projected interaction id.</summary>
    public static bool TryGetStepId(string interactionId, out string stepId)
    {
        stepId = string.Empty;
        if (string.IsNullOrWhiteSpace(interactionId) || !interactionId.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var rest = interactionId[Prefix.Length..];
        var position = rest.LastIndexOf(PositionMarker, StringComparison.Ordinal);
        if (position > 0)
        {
            stepId = rest[..position];
            return stepId.Length > 0;
        }

        if (rest.EndsWith(CloseMarker, StringComparison.Ordinal))
        {
            stepId = rest[..^CloseMarker.Length];
            return stepId.Length > 0;
        }

        return false;
    }

    /// <summary>True when the interaction belongs to the given committed step (a retry replaces only its own rows).</summary>
    public static bool IsForStep(string interactionId, string stepId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stepId);

        return TryGetStepId(interactionId, out var projectedStepId)
            && string.Equals(projectedStepId, stepId, StringComparison.Ordinal);
    }
}
