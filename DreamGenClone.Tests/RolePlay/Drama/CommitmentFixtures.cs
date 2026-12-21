using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>
/// D-161 §6 B6 (2026-12-02): the authored open-commitment policy, mirrored from
/// <c>content/drama/EngineSettings/engine.md</c>. A test that builds an <see cref="EngineSettings"/> must supply it: the
/// engine has no default policy, and its absence is a named configuration error on the first step.
/// </summary>
internal static class CommitmentFixtures
{
    internal static readonly CommitmentsSettings Settings = new(
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["soon"] = 90,
            ["later-tonight"] = 240,
            ["tomorrow"] = 720,
        },
        GraceMinutes: 30,
        ImportanceOrder: ["critical", "major", "minor"],
        MaxSurfaced: 2);
}
