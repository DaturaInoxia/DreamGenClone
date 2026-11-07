namespace DreamGenClone.Tests.Architecture;

/// <summary>Finds the repository root (the folder containing <c>DreamGenClone.sln</c>) from the test output directory.</summary>
internal static class TestRepositoryRoot
{
    internal static string Find()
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
