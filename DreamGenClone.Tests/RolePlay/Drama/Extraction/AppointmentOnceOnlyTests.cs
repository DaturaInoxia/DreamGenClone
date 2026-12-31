using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;
using Xunit;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// D-614 (operator, 2026-12-30, session `2c011991` steps 6-7): the appointment is once-only per pair per night. A
/// prose-originated secret-meeting/planned that restates an appointment already committed for the same pair is dropped;
/// the first commitment stands. The guard is prose-only and pair-scoped.
/// </summary>
public class AppointmentOnceOnlyTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    private static ExtractedFact Prose(string factTypeId, string a, string b) =>
        new(Wife, factTypeId, FactProvenance.Prose, "Public", null,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = a, ["b"] = b }, 1m, "evidence");

    private static ExtractedFact Engine(string factTypeId, string a, string b) =>
        new(Wife, factTypeId, FactProvenance.Engine, "Private", null,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = a, ["b"] = b }, 1m, "evidence");

    private static Fact Committed(string factTypeId, string a, string b) =>
        new("f1", factTypeId,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = a, ["b"] = b },
            FactProvenance.Engine, "Public", true, 0, 0, false, null, null);

    [Fact]
    public void RestatedProseSecretMeeting_IsDropped_WhenThePairAlreadyHasOne()
    {
        var committed = new[] { Committed("secret-meeting", Wife, Other) };
        var facts = new[] { Prose("secret-meeting", Wife, Other) };
        var dropped = new List<ExtractedFact>();

        var kept = AppointmentOnceOnly.FilterDuplicates(facts, committed, dropped);

        Assert.Empty(kept);
        Assert.Single(dropped);
    }

    [Fact]
    public void RestatedProsePlanned_IsDropped_WhenThePairAlreadyHasOne()
    {
        var committed = new[] { Committed("planned", Wife, Other) };
        var facts = new[] { Prose("planned", Wife, Other) };
        var dropped = new List<ExtractedFact>();

        var kept = AppointmentOnceOnly.FilterDuplicates(facts, committed, dropped);

        Assert.Empty(kept);
        Assert.Single(dropped);
    }

    [Fact]
    public void FirstAppointment_IsKept_WhenNothingIsCommittedYet()
    {
        var facts = new[] { Prose("secret-meeting", Wife, Other) };
        var dropped = new List<ExtractedFact>();

        var kept = AppointmentOnceOnly.FilterDuplicates(facts, Array.Empty<Fact>(), dropped);

        Assert.Single(kept);
        Assert.Empty(dropped);
    }

    [Fact]
    public void EngineProvenanceAppointment_IsNeverDropped()
    {
        var committed = new[] { Committed("secret-meeting", Wife, Other) };
        var facts = new[] { Engine("secret-meeting", Wife, Other) };
        var dropped = new List<ExtractedFact>();

        var kept = AppointmentOnceOnly.FilterDuplicates(facts, committed, dropped);

        Assert.Single(kept);
        Assert.Empty(dropped);
    }

    [Fact]
    public void ADifferentPair_IsKept()
    {
        var committed = new[] { Committed("secret-meeting", Wife, Other) };
        var facts = new[] { Prose("secret-meeting", "ken", "becky") };
        var dropped = new List<ExtractedFact>();

        var kept = AppointmentOnceOnly.FilterDuplicates(facts, committed, dropped);

        Assert.Single(kept);
        Assert.Empty(dropped);
    }

    [Fact]
    public void ReversedPairOrder_IsStillADuplicate()
    {
        var committed = new[] { Committed("secret-meeting", Wife, Other) };
        var facts = new[] { Prose("secret-meeting", Other, Wife) };
        var dropped = new List<ExtractedFact>();

        var kept = AppointmentOnceOnly.FilterDuplicates(facts, committed, dropped);

        Assert.Empty(kept);
        Assert.Single(dropped);
    }
}