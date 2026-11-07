namespace DreamGenClone.SessionHarness;

internal sealed record HarnessRunPaths(
    string RunId,
    string Root,
    string WorkingDir,
    string LogsDir,
    string MediaDir,
    string TranscriptsDir,
    string ReportJson,
    string ReportXlsx)
{
    internal static HarnessRunPaths Create(string repoRoot, string command, string? outDir)
    {
        var runId = $"{DateTime.Now:yyyyMMdd-HHmmss}-{command}";
        var root = outDir ?? Path.Combine(repoRoot, "harness", runId);
        return new HarnessRunPaths(
            RunId: runId,
            Root: root,
            WorkingDir: Path.Combine(root, "working"),
            LogsDir: Path.Combine(root, "logs"),
            MediaDir: Path.Combine(root, "media"),
            TranscriptsDir: Path.Combine(root, "transcripts"),
            ReportJson: Path.Combine(root, "report.json"),
            ReportXlsx: Path.Combine(root, "report.xlsx"));
    }

    internal static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DreamGenClone.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException($"DreamGenClone.sln not found above {AppContext.BaseDirectory}");
    }
}
