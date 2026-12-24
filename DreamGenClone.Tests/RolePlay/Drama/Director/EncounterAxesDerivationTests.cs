using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-527: production axes reject all 156 impossible tuples and resolve all 132 reachable tuples.
/// </summary>
public sealed class EncounterAxesDerivationTests
{
    [Fact]
    public void StructuralInvariants_PartitionTheTupleSpace_Exactly156ImpossibleAnd132Reachable()
    {
        var total = 0;
        var impossible = 0;
        var reachable = 0;
        var resolver = EncounterPolicyResolverTests.Resolver();

        foreach (var setting in Enum.GetValues<EncounterSetting>())
        foreach (var exposure in Enum.GetValues<EncounterExposure>())
        foreach (var husband in Enum.GetValues<EncounterHusbandRole>())
        foreach (var company in Enum.GetValues<EncounterOtherManBand>())
        foreach (var time in Enum.GetValues<EncounterTime>())
        foreach (var origin in Enum.GetValues<EncounterOrigin>())
        {
            total++;
            var structural = (setting == EncounterSetting.Public && exposure == EncounterExposure.None)
                || (setting == EncounterSetting.Private && exposure != EncounterExposure.None)
                || (setting == EncounterSetting.Private && husband == EncounterHusbandRole.Outsider);
            if (structural)
            {
                var error = Assert.Throws<DramaConfigurationException>(() =>
                    new EncounterAxes(setting, exposure, husband, time, origin, company));
                Assert.Equal("DRAMA-CFG-002", error.Code);
                impossible++;
            }
            else
            {
                var axes = new EncounterAxes(setting, exposure, husband, time, origin, company);
                Assert.NotNull(resolver.Resolve(axes));
                reachable++;
            }
        }

        Assert.Equal(288, total);
        Assert.Equal(156, impossible);
        Assert.Equal(132, reachable);
    }

}
