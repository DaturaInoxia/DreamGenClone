using DreamGenClone.Infrastructure.Persistence;

namespace DreamGenClone.Tests.Persistence;

/// <summary>
/// D-011 (2026-11-28): the working database is named, not just the connection string.
/// <para>
/// The configured string is relative (<c>Data Source=data/dreamgenclone.db</c>), so it resolves against the process working
/// directory: the same configuration names the repository database when the app is started from the repository and the
/// published folder's own database when it is started from a published folder. The handover documents the confusion that
/// caused ("I see none of the changes"), and it cost this programme a night — the repo-root database has zero Scenarios rows
/// while the tooling database has three, so "which file is the app reading" is a question the log must answer.
/// </para>
/// </summary>
public sealed class SqliteDatabasePathTests
{
    [Fact]
    public void ARelativePath_IsReportedAbsolute()
    {
        var resolved = SqlitePersistence.ResolveDatabasePath("Data Source=data/dreamgenclone.db");

        Assert.True(Path.IsPathRooted(resolved), resolved);
        Assert.EndsWith(Path.Combine("data", "dreamgenclone.db"), resolved, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAbsolutePath_IsReportedUnchanged()
    {
        var absolute = Path.Combine(Path.GetTempPath(), "drama.db");

        Assert.Equal(absolute, SqlitePersistence.ResolveDatabasePath($"Data Source={absolute}"));
    }

    [Theory]
    [InlineData("Data Source=:memory:")]
    [InlineData("Data Source=")]
    public void AConnectionStringThatNamesNoFile_IsReportedVerbatim(string connectionString)
    {
        // There is no path to resolve, and inventing one would be a silent default. An empty data source answers empty.
        var resolved = SqlitePersistence.ResolveDatabasePath(connectionString);

        Assert.DoesNotContain("dreamgenclone", resolved, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AMalformedConnectionString_IsReportedRatherThanThrown()
    {
        // Start-up must not die on the way to saying WHICH database it opened.
        Assert.Equal("not a connection string", SqlitePersistence.ResolveDatabasePath("not a connection string"));
    }
}
