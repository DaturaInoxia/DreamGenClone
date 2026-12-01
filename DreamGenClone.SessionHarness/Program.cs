namespace DreamGenClone.SessionHarness;

/// <summary>
/// Harness entry point. Deliberately a named class (not top-level statements) so the harness does not generate its own
/// <c>global::Program</c> — that name must resolve unambiguously to the web app's entry-point class for
/// <see cref="HarnessHostFactory"/>.
/// </summary>
internal static class HarnessEntryPoint
{
    public static int Main(string[] args)
    {
        try
        {
            var command = HarnessCommandLine.Parse(args);

            var repoRoot = HarnessRunPaths.FindRepositoryRoot();
            HarnessRunPaths.UseWorkspaceTemp(repoRoot);
            return command switch
            {
                LegacyCommand legacy => HarnessCommands.RunLegacyAsync(repoRoot, legacy, CancellationToken.None).GetAwaiter().GetResult(),
                V1Command v1 => HarnessCommands.RunV1Async(repoRoot, v1, CancellationToken.None).GetAwaiter().GetResult(),
                ConvertCommand convert => HarnessCommands.RunConvertAsync(convert, CancellationToken.None).GetAwaiter().GetResult(),
                PackManifestCommand packManifest => HarnessCommands.RunPackManifestAsync(packManifest, CancellationToken.None).GetAwaiter().GetResult(),
                HeadlessCommand headless => HarnessCommands.RunHeadlessAsync(headless, CancellationToken.None).GetAwaiter().GetResult(),
                DramaCommand drama => HarnessCommands.RunDramaAsync(repoRoot, drama, CancellationToken.None).GetAwaiter().GetResult(),
                DramaCreateCommand dramaCreate => HarnessCommands.RunDramaCreateAsync(repoRoot, dramaCreate, CancellationToken.None).GetAwaiter().GetResult(),
                _ => 3,
            };
        }
        catch (HarnessUsageException ex)
        {
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine();
            Console.Error.WriteLine(HarnessCommandLine.Usage);
            return 1;
        }
    }
}
