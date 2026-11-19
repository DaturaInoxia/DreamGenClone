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
        // Absolute, always: the connection string is built from WorkingDir and a relative Data Source is resolved against
        // whatever the process's current directory happens to be when a connection opens. A run owns its paths.
        var root = Path.GetFullPath(outDir ?? Path.Combine(repoRoot, "harness", runId));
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

    /// <summary>
    /// Points the process's TMP/TEMP at a workspace directory. A harness run must be self-contained: the host %TEMP% is
    /// not guaranteed writable by a confined runner, and SQLite reports an unwritable temp directory as
    /// <c>SQLite Error 14: unable to open database file</c> the first time a query needs a temp file. The product-side
    /// sort removal means the harness no longer needs a temp file for the journal reads, but any library that does
    /// (SQLite sorts, zip extraction, image temp files) must land inside the workspace.
    /// </summary>
    internal static void UseWorkspaceTemp(string repoRoot)
    {
        var temp = Path.Combine(repoRoot, "harness", "_tmp");
        Directory.CreateDirectory(temp);
        Environment.SetEnvironmentVariable("TMP", temp);
        Environment.SetEnvironmentVariable("TEMP", temp);
    }
}
