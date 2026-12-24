using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-527 / DQ-2: pure single owner of shared-encounter act budget accounting. The budget unit is one landed
/// intimate-act step at the storylet's authored <c>budgetCost</c> (1 for legacy storylets without
/// <see cref="StoryletParticipantSpec"/>), folded across every frame revision of the encounter and never multiplied
/// by participant count or reset on join/departure/material change.
/// </summary>
public static class EncounterBudgetAccountant
{
    public const string BudgetCostArg = "budgetCost";

    /// <summary>Returns the authored budget cost for a catalog storylet entry, naming its entry id on failure.</summary>
    public static int CostOf(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return CostOf(entry.Payload, entry.Id);
    }

    /// <summary>Returns the authored budget cost for a storylet payload.</summary>
    public static int CostOf(Storylet storylet)
        => CostOf(storylet, storyletId: null);

    /// <summary>Returns the authored budget cost for a storylet payload, naming <paramref name="storyletId"/> when supplied.</summary>
    public static int CostOf(Storylet storylet, string? storyletId)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        if (storylet.ParticipantSpec is { } spec)
        {
            if (spec.BudgetCost is { } cost && cost > 0)
            {
                return cost;
            }

            string subject;
            if (string.IsNullOrWhiteSpace(storyletId))
            {
                subject = "Storylet";
            }
            else
            {
                subject = $"Storylet '{storyletId}'";
            }

            string reported;
            if (spec.BudgetCost is { } invalidCost)
            {
                reported = invalidCost.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                reported = "(absent)";
            }

            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"{subject}: participantSpec.budgetCost must be a positive integer (found {reported}). "
                + "Authored budgetCost is required on participant-spec storylets; no fallback cost is substituted.");
        }

        return 1;
    }

    /// <summary>Reads and validates the stamped <see cref="BudgetCostArg"/> on an <c>intimacy-step</c> fact (1 when absent on historical facts).</summary>
    public static int StepCost(Fact intimacyStepFact)
    {
        ArgumentNullException.ThrowIfNull(intimacyStepFact);

        if (!intimacyStepFact.Args.TryGetValue(BudgetCostArg, out var raw))
        {
            return 1;
        }

        if (raw is decimal decimalCost)
        {
            if (decimalCost >= 1m
                && decimalCost == decimal.Truncate(decimalCost)
                && decimalCost <= int.MaxValue)
            {
                return (int)decimalCost;
            }

            throw InvalidStepCost(intimacyStepFact.FactId, decimalCost.ToString(CultureInfo.InvariantCulture));
        }

        if (raw is int intCost)
        {
            if (intCost >= 1)
            {
                return intCost;
            }

            throw InvalidStepCost(intimacyStepFact.FactId, intCost.ToString(CultureInfo.InvariantCulture));
        }

        throw InvalidStepCost(intimacyStepFact.FactId, FormatRawValue(raw));
    }

    /// <summary>Sums weighted landed act steps for one durable encounter across all frame revisions.</summary>
    public static int ActsLanded(IReadOnlyList<Fact> facts, EncounterId encounterId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(encounterId);

        var stepCosts = new Dictionary<int, int>();
        for (var index = 0; index < facts.Count; index++)
        {
            var fact = facts[index];
            if (!fact.Truth
                || !string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || !string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawEncounter)
                || rawEncounter is not string id
                || !string.Equals(id, encounterId.Value, StringComparison.Ordinal))
            {
                continue;
            }

            RecordStepCost(stepCosts, fact, $"encounter '{encounterId.Value}'");
        }

        return SumValues(stepCosts);
    }

    /// <summary>Sums weighted landed act steps for one scene number across all frame revisions.</summary>
    public static int ActsLanded(IReadOnlyList<Fact> facts, int sceneNumber)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (sceneNumber < 1)
        {
            return 0;
        }

        var expectedScene = (decimal)sceneNumber;
        var stepCosts = new Dictionary<int, int>();
        for (var index = 0; index < facts.Count; index++)
        {
            var fact = facts[index];
            if (!fact.Truth
                || !string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || !string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue(EncounterFrame.Args.Scene, out var rawScene)
                || rawScene is not decimal scene
                || scene != expectedScene)
            {
                continue;
            }

            RecordStepCost(stepCosts, fact, $"scene {sceneNumber.ToString(CultureInfo.InvariantCulture)}");
        }

        return SumValues(stepCosts);
    }

    /// <summary>Returns remaining act budget (never negative when a material change shrinks budget below landed acts).</summary>
    public static int Remaining(int actBudget, int actsLanded)
    {
        ValidateBudgetOperands(actBudget, actsLanded);
        if (actsLanded >= actBudget)
        {
            return 0;
        }

        return actBudget - actsLanded;
    }

    /// <summary>True when landed weighted act steps have reached or exceeded the active frame's act budget.</summary>
    public static bool IsExhausted(int actBudget, int actsLanded)
    {
        ValidateBudgetOperands(actBudget, actsLanded);
        return actsLanded >= actBudget;
    }

    internal static int SumDistinctStepCosts(IReadOnlyList<Fact> intimacyStepFacts, string scopeDescription)
    {
        ArgumentNullException.ThrowIfNull(intimacyStepFacts);

        var stepCosts = new Dictionary<int, int>();
        for (var index = 0; index < intimacyStepFacts.Count; index++)
        {
            var fact = intimacyStepFacts[index];
            if (!fact.Truth
                || !string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || !string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal))
            {
                continue;
            }

            RecordStepCost(stepCosts, fact, scopeDescription);
        }

        return SumValues(stepCosts);
    }

    internal static void RecordStepCost(
        Dictionary<int, int> stepCosts,
        Fact intimacyStepFact,
        string scopeDescription)
    {
        var cost = StepCost(intimacyStepFact);
        if (stepCosts.TryGetValue(intimacyStepFact.StepIndex, out var existingCost))
        {
            if (existingCost != cost)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Conflicting intimacy-step budget costs on step {intimacyStepFact.StepIndex} for "
                    + $"{scopeDescription}: fact '{intimacyStepFact.FactId}' carries {cost}, contradicting "
                    + $"earlier cost {existingCost}.");
            }

            return;
        }

        stepCosts.Add(intimacyStepFact.StepIndex, cost);
    }

    internal static int SumValues(IReadOnlyDictionary<int, int> stepCosts)
    {
        var total = 0;
        foreach (var pair in stepCosts)
        {
            total = checked(total + pair.Value);
        }

        return total;
    }

    private static void ValidateBudgetOperands(int actBudget, int actsLanded)
    {
        if (actBudget < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Encounter actBudget '{actBudget}' must be non-negative.");
        }

        if (actsLanded < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Encounter actsLanded '{actsLanded}' must be non-negative.");
        }
    }

    private static DramaConfigurationException InvalidStepCost(string factId, string rawValue)
        => new(
            "DRAMA-CFG-003",
            $"Fact '{factId}' arg '{BudgetCostArg}' must be a positive whole number >= 1 (found '{rawValue}').");

    private static string FormatRawValue(object? raw)
    {
        if (raw is null)
        {
            return "(null)";
        }

        if (raw is IFormattable formattable)
        {
            return formattable.ToString(null, CultureInfo.InvariantCulture);
        }

        var text = raw.ToString();
        if (text is null)
        {
            return "(null)";
        }

        return text;
    }
}
