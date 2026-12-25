namespace DreamGenClone.DbQuery;

/// <summary>
/// Lists the checked-in pre-baked SQL queries in <c>DreamGenClone.DbQuery/queries</c> so an agent can discover an
/// existing query (and its purpose) before writing a new one.
/// </summary>
internal static class QueryLibrary
{
    public static int List(string? filter)
    {
        var directory = FindQueryDirectory();
        if (directory is null)
        {
            throw new DirectoryNotFoundException(
                "The query directory DreamGenClone.DbQuery/queries was not found above the current directory.");
        }

        Console.WriteLine($"Queries in DreamGenClone.DbQuery/queries (run: helpers/dbq.ps1 sql <file> [id]):");
        var files = Directory.EnumerateFiles(directory.FullName, "*.sql")
            .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
            .Where(path => string.IsNullOrWhiteSpace(filter)
                || Path.GetFileName(path).Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var file in files)
        {
            var description = FirstCommentLine(file);
            Console.WriteLine(string.IsNullOrEmpty(description)
                ? $"  {Path.GetFileName(file)}"
                : $"  {Path.GetFileName(file)} — {description}");
        }

        Console.WriteLine($"{files.Count} query file(s).");
        return 0;
    }

    private static DirectoryInfo? FindQueryDirectory()
    {
        for (var current = new DirectoryInfo(Directory.GetCurrentDirectory()); current is not null; current = current.Parent)
        {
            var candidate = Path.Combine(current.FullName, "DreamGenClone.DbQuery", "queries");
            if (Directory.Exists(candidate))
            {
                return new DirectoryInfo(candidate);
            }
        }

        return null;
    }

    /// <summary>The first <c>--</c> comment line, used as the query's one-line purpose.</summary>
    private static string FirstCommentLine(string file)
    {
        foreach (var line in File.ReadLines(file))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("--", StringComparison.Ordinal))
            {
                var text = trimmed[2..].Trim();
                if (text.Length > 0 && !text.StartsWith("===", StringComparison.Ordinal))
                {
                    return text.Length <= 160 ? text : text[..160] + "…";
                }
            }

            if (trimmed.Length > 0 && !trimmed.StartsWith("--", StringComparison.Ordinal))
            {
                break;
            }
        }

        return "";
    }
}
