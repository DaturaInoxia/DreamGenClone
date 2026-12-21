namespace DreamGenClone.Tests.Architecture;

/// <summary>
/// B-176: defines the legacy and Drama scopes the fallback guard test scans. Legacy = the five RP directories minus
/// <c>RolePlay/Drama/</c> subfolders and minus the media-pipeline exclusions recorded in the debt list. Drama = every
/// <c>.cs</c> under a <c>RolePlay/Drama/</c> folder (no exclusions allowed there), plus the guided-editor components in
/// <c>Components/Shared/Drama/</c> (they are Drama code even though they live outside a Drama-domain folder).
/// </summary>
internal static class FallbackScope
{
    internal static readonly string[] LegacyRoots =
    {
        "DreamGenClone.Web/Application/RolePlay",
        "DreamGenClone.Web/Domain/RolePlay",
        "DreamGenClone.Application/RolePlay",
        "DreamGenClone.Domain/RolePlay",
        "DreamGenClone.Infrastructure/RolePlay",
    };

    internal static bool IsDrama(string relativePath)
        => relativePath.Contains("RolePlay/Drama/", StringComparison.Ordinal)
            || relativePath.Contains("Components/Shared/Drama/", StringComparison.Ordinal);

    internal static IReadOnlyList<string> EnumerateCsFiles(string repositoryRoot, Func<string, bool>? filter = null)
    {
        var results = new List<string>();
        foreach (var rel in LegacyRoots)
        {
            var dir = Path.Combine(repositoryRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(dir))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(repositoryRoot, file).Replace('\\', '/');
                if (filter is null || filter(relative))
                {
                    results.Add(relative);
                }
            }
        }

        return results;
    }
}
