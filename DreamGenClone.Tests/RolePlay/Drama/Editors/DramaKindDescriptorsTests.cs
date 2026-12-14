using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// D-308 (2026-12-11): the VerifierPolicy editor must offer a policy field for EVERY verification class. The payload
/// validator requires a value for every class, so a policy saved through an editor that offered only eleven keys could
/// never be valid; the editor's field set is the class set.
/// </summary>
public sealed class DramaKindDescriptorsTests
{
    [Fact]
    public void TheVerifierPolicyFields_CoverEveryClass()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.VerifierPolicy);

        var declared = descriptor.Sections
            .SelectMany(section => section.Fields)
            .Select(field => field.JsonPath)
            .Where(path => path.StartsWith("perClass.", StringComparison.Ordinal))
            .Select(path => path["perClass.".Length..])
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var expected = Enum.GetValues<VerificationClass>()
            .Select(VerificationClasses.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(expected, declared);
    }
}
