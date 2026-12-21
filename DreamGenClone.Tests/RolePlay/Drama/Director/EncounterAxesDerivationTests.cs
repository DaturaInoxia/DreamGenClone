using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Phase 0A (D-527): executable arithmetic for the DOCUMENTED five-axis partition. This is independently useful
/// evidence only; it does not claim the production `EncounterAxes` type exists. A future production-type test must
/// construct every `EncounterAxes` and derive the same counts, because the current type is absent.
/// </summary>
public sealed class EncounterAxesDerivationTests
{
    [Fact]
    public void StructuralInvariants_PartitionTheTupleSpace_Exactly156ImpossibleAnd132Reachable()
    {
        var total = 0;
        var impossible = 0;
        var reachable = 0;

        foreach (Setting setting in Enum.GetValues<Setting>())
        foreach (Exposure exposure in Enum.GetValues<Exposure>())
        foreach (HusbandPosition husband in Enum.GetValues<HusbandPosition>())
        foreach (Company company in Enum.GetValues<Company>())
        foreach (TimeHorizon time in Enum.GetValues<TimeHorizon>())
        foreach (Origin origin in Enum.GetValues<Origin>())
        {
            total++;
            var raw = new RawAxes(setting, exposure, husband, company, time, origin);
            if (StructurallyImpossible(raw))
            {
                impossible++;
            }
            else
            {
                reachable++;
            }
        }

        Assert.Equal(288, total);
        Assert.Equal(156, impossible);
        Assert.Equal(132, reachable);
    }

    private static bool StructurallyImpossible(RawAxes x) =>
        (x.Setting == Setting.Public && x.Exposure == Exposure.None)
        || (x.Setting == Setting.Private && x.Exposure != Exposure.None)
        || (x.Setting == Setting.Private && x.Husband == HusbandPosition.Outsider);

    private enum Setting { Private, Public }
    private enum Exposure { None, Covered, Exposed }
    private enum HusbandPosition { Absent, Outsider, KnownWatcher, Participant }
    private enum Company { OneMan, Shared }
    private enum TimeHorizon { Brief, Some, Long }
    private enum Origin { Spontaneous, Planned }
    private readonly record struct RawAxes(
        Setting Setting,
        Exposure Exposure,
        HusbandPosition Husband,
        Company Company,
        TimeHorizon Time,
        Origin Origin);
}
