using System.Text;
using System.Text.RegularExpressions;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.Architecture;

/// <summary>
/// B-170 S2 (T-S2-01): the legacy-isolation guard (I-10, ARCHITECTURE-V2 section 22.2). Two directions:
/// (1) Drama code must not reference the listed legacy types; (2) legacy code must not reference the Drama
/// namespaces outside the routing allow-list (SLICE-S2.md section 6).
/// </summary>
public sealed class DramaIsolationTests
{
    // ARCHITECTURE-V2 22.2: types Drama code must never reference.
    private static readonly string[] ForbiddenLegacyTypes =
    {
        "NarrativePhase",
        "ScenarioLifecycleService",
        "ScenarioSelectionService",
        "ClimaxBeatEntry",
        "IClimaxBeatRepository",
        "DecisionPointService",
        "SteerGenerationJobHandler",
        "RolePlayAdaptiveStateService",
        "CharacterStatProfileV2",
        "WifeWillingnessCalculator",
        "RolePlayDerivedFormulaEvaluator",
        "IPromptSlot", // the legacy prompt-slot contract (and its *Slot implementations)
    };

    // ARCHITECTURE-V2 22.2: prefixes whose whole family is forbidden.
    private static readonly string[] ForbiddenLegacyPrefixes = { "NarrativeGateProfile", "ThemeMachine" };

    // SLICE-S2.md section 6: the legacy files/areas that may reference the Drama namespaces.
    private static readonly string[] RoutingAllowList =
    {
        "DreamGenClone.Web/Program.cs",
        "DreamGenClone.Infrastructure/Persistence/SqlitePersistence.cs",
        "DreamGenClone.Domain/ModelManager/AppFunction.cs",
        "DreamGenClone.Web/Domain/RolePlay/RolePlaySession.cs",
        "DreamGenClone.Web/Domain/RolePlay/RolePlaySessionStatus.cs",
        "DreamGenClone.Web/Components/Pages/RolePlaySessionsList.razor",
        "DreamGenClone.Web/Components/Pages/RolePlayCreate.razor",
        "DreamGenClone.Web/Components/Pages/ScenarioEditor.razor",
        "DreamGenClone.Web/Components/Pages/RolePlayWorkspace.razor",
        // T-S2-56/T-S2-58: the Drama pages are Drama code by role even though they live beside the legacy pages; they
        // consume the Drama namespaces the way the shared Drama components do.
        "DreamGenClone.Web/Components/Pages/Drama",
        "DreamGenClone.Web/Components/Layout/NavMenu.razor",
        "DreamGenClone.Web/Application/RolePlay/SceneImagePromptGenerationJobHandler.cs",
        "DreamGenClone.DbQuery/Program.cs",
        // T-S2-40: the portable journal commands are a sanctioned Drama consumer like Program.cs; they live in a sibling
        // file (the DbQuery convention for named commands) and read the journal through the pure Domain replay types.
        "DreamGenClone.DbQuery/DramaJournalCommands.cs",
        "DreamGenClone.SessionHarness/",
        "DreamGenClone.Tests/",
    };

    [Fact]
    public void DramaCode_DoesNotReferenceLegacyTypes()
    {
        var root = TestRepositoryRoot.Find();
        var dramaFiles = FallbackScope.EnumerateCsFiles(root).Where(FallbackScope.IsDrama).ToList();

        var offenders = new List<string>();
        foreach (var file in dramaFiles)
        {
            var content = File.ReadAllText(Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar)));
            foreach (var type in ForbiddenLegacyTypes)
            {
                if (Regex.IsMatch(content, $@"\b{Regex.Escape(type)}\b"))
                {
                    offenders.Add($"{file} -> {type}");
                }
            }

            foreach (var prefix in ForbiddenLegacyPrefixes)
            {
                if (Regex.IsMatch(content, $@"\b{Regex.Escape(prefix)}\w*"))
                {
                    offenders.Add($"{file} -> {prefix}*");
                }
            }
        }

        Assert.True(offenders.Count == 0,
            $"Drama code must not reference legacy types: {string.Join("; ", offenders)}");
    }

    [Fact]
    public void LegacyCode_DoesNotReferenceDrama_OutsideAllowList()
    {
        var root = TestRepositoryRoot.Find();
        var allowList = RoutingAllowList.ToHashSet(StringComparer.Ordinal);

        var offenders = new List<string>();
        foreach (var file in EnumerateSourceFiles(root))
        {
            if (FallbackScope.IsDrama(file))
            {
                continue;
            }

            if (allowList.Any(prefix => file.StartsWith(prefix, StringComparison.Ordinal)))
            {
                continue;
            }

            var content = File.ReadAllText(Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar)));
            var referencesDrama =
                Regex.IsMatch(content, @"using\s+[\w.]*Drama[\w.]*\s*;")     // using DreamGenClone....Drama...;
                || Regex.IsMatch(content, @"\bAddDramaEngine\b")             // the DI entry point
                || Regex.IsMatch(content, @"\bDrama\.");                     // fully-qualified Drama.X

            if (referencesDrama)
            {
                offenders.Add(file);
            }
        }

        Assert.True(offenders.Count == 0,
            $"Legacy code must not reference the Drama namespaces outside the routing allow-list: {string.Join("; ", offenders)}");
    }

    private static IReadOnlyList<string> EnumerateSourceFiles(string repositoryRoot)
    {
        var results = new List<string>();
        var roots = new[]
        {
            "DreamGenClone.Domain",
            "DreamGenClone.Application",
            "DreamGenClone.Infrastructure",
            "DreamGenClone.Web",
            "DreamGenClone.DbQuery",
            "DreamGenClone.SessionHarness",
        };

        foreach (var rel in roots)
        {
            var dir = Path.Combine(repositoryRoot, rel);
            if (!Directory.Exists(dir))
            {
                continue;
            }

            foreach (var pattern in new[] { "*.cs", "*.razor" })
            {
                foreach (var file in Directory.EnumerateFiles(dir, pattern, SearchOption.AllDirectories))
                {
                    results.Add(Path.GetRelativePath(repositoryRoot, file).Replace('\\', '/'));
                }
            }
        }

        return results.OrderBy(x => x, StringComparer.Ordinal).ToList();
    }
}
