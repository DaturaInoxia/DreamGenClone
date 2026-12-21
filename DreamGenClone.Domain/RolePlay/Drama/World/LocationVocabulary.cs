using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.World;

/// <summary>
/// The result of reading a written place against the scenario's declared locations (<see cref="LocationVocabulary"/>).
/// <see cref="LocationId"/> is set only when resolution was unambiguous. Otherwise <see cref="Code"/> is a named
/// <c>DRAMA-PRES-*</c> reason and <see cref="Reason"/> says why the written place could not be addressed; the caller
/// must not move anybody.
/// </summary>
public sealed record LocationResolution(
    string? LocationId,
    string? Code,
    IReadOnlyList<string> Candidates,
    string Reason)
{
    /// <summary>True when the written place resolved to exactly one declared location id.</summary>
    public bool Resolved => LocationId is not null;

    public static LocationResolution Found(string locationId) => new(locationId, null, [], string.Empty);
}

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 4, amended 2026-11-10: the scenario's location vocabulary. The model (and a writer)
/// names a place the way prose does — "the garden", "Garden", "The  Garden" — while the state stores the authored id,
/// "garden". Resolution is therefore a closed lookup over the pinned <see cref="ScenarioSetup.Locations"/>, never a
/// guess:
/// <list type="bullet">
/// <item>an exact id wins (case- and whitespace-insensitive);</item>
/// <item>otherwise a label wins when exactly one location carries it;</item>
/// <item>a leading article ("the ", "a ", "an ") is ignored on both sides, so "the garden" and "Garden" address
/// <c>garden</c>;</item>
/// <item>a written place that matches no declared location is <c>DRAMA-PRES-002</c>;</item>
/// <item>a written place that matches more than one declared location is <c>DRAMA-PRES-005</c> — two candidates are
/// never collapsed into one.</item>
/// </list>
/// Pure: no I/O, no clock, no randomness.
/// </summary>
public static class LocationVocabulary
{
    /// <summary>The written place is not declared by the scenario.</summary>
    public const string UnknownCode = "DRAMA-PRES-002";

    /// <summary>The written place matches more than one declared location; the model never guesses between candidates.</summary>
    public const string AmbiguousCode = "DRAMA-PRES-005";

    /// <summary>
    /// ARCHITECTURE-V2 section 16.1 rule 4, third amendment (2026-11-10): the one destination value that means "off
    /// stage". A presence fact may name it explicitly (<c>loc: "off-stage"</c>); the resolver then writes the agent's
    /// location as <c>null</c>. Nothing infers off stage from a missing destination.
    /// </summary>
    public const string OffStageId = "off-stage";

    /// <summary>
    /// True when a written destination is the reserved off-stage value. It is matched exactly like a place (trimmed,
    /// case-folded, whitespace-collapsed) and is never resolved against the declared locations: the scenario cannot
    /// declare a place with this id because it is a presence signal, not an address.
    /// </summary>
    public static bool IsOffStage(string? written)
        => written is not null && string.Equals(Normalise(written), OffStageId, StringComparison.Ordinal);

    private static readonly string[] Articles = ["the ", "a ", "an "];

    /// <summary>
    /// Resolves <paramref name="written"/> against <paramref name="locations"/>. An empty/blank written place is unknown:
    /// there is no place to move to, and a caller that requires a destination rejects it with the same named reason.
    /// </summary>
    public static LocationResolution Resolve(
        string? written,
        IReadOnlyCollection<LocationDefinition>? locations)
    {
        if (locations is null)
        {
            return new LocationResolution(
                null,
                UnknownCode,
                [],
                "the scenario's setup declares no locations at all, so no written place can be addressed");
        }

        if (string.IsNullOrWhiteSpace(written))
        {
            return new LocationResolution(
                null,
                UnknownCode,
                [],
                "no place was written (the location argument is empty)");
        }

        var writtenKey = Normalise(written);
        if (writtenKey.Length == 0)
        {
            return new LocationResolution(
                null,
                UnknownCode,
                [],
                $"the written place '{written}' is blank after normalisation");
        }

        var idMatches = Match(locations, writtenKey, location => location.Id);
        if (idMatches.Count == 1)
        {
            return LocationResolution.Found(idMatches[0].Id);
        }

        if (idMatches.Count > 1)
        {
            return Ambiguous(written, idMatches.Select(location => location.Id), "id");
        }

        var labelMatches = Match(
            locations,
            writtenKey,
            location => location.Label);
        if (labelMatches.Count == 1)
        {
            return LocationResolution.Found(labelMatches[0].Id);
        }

        if (labelMatches.Count > 1)
        {
            return Ambiguous(written, labelMatches.Select(location => location.Id), "label");
        }

        var declared = string.Join(", ", locations.Select(location => location.Id).OrderBy(id => id, StringComparer.Ordinal));
        return new LocationResolution(
            null,
            UnknownCode,
            [],
            declared.Length == 0
                ? $"the scenario's setup declares no locations at all, so '{written}' cannot be addressed"
                : $"the scenario's setup declares no location named '{written}' (declared: {declared})");
    }

    private static LocationResolution Ambiguous(
        string written,
        IEnumerable<string> candidates,
        string field)
    {
        var ids = candidates.OrderBy(id => id, StringComparer.Ordinal).ToList();
        return new LocationResolution(
            null,
            AmbiguousCode,
            ids,
            $"the written place '{written}' matches more than one declared location {field}: "
            + string.Join(", ", ids.Select(id => $"'{id}'"))
            + "; the world model never guesses between candidates");
    }

    private static List<LocationDefinition> Match(
        IReadOnlyCollection<LocationDefinition> locations,
        string writtenKey,
        Func<LocationDefinition, string> selector)
    {
        var matches = new List<LocationDefinition>();
        foreach (var location in locations)
        {
            var candidate = selector(location);
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            if (SamePlace(writtenKey, Normalise(candidate)))
            {
                matches.Add(location);
            }
        }

        return matches;
    }

    /// <summary>
    /// Case-insensitive, whitespace-collapsed comparison that also ignores one leading article on either side. The
    /// article is stripped only after the raw forms have been compared, so an id that genuinely begins with "the "
    /// still wins by exact match.
    /// </summary>
    private static bool SamePlace(string writtenKey, string candidateKey)
    {
        if (string.Equals(writtenKey, candidateKey, StringComparison.Ordinal))
        {
            return true;
        }

        return string.Equals(
            WithoutArticle(writtenKey),
            WithoutArticle(candidateKey),
            StringComparison.Ordinal);
    }

    private static string WithoutArticle(string key)
    {
        foreach (var article in Articles)
        {
            if (key.StartsWith(article, StringComparison.Ordinal))
            {
                return key[article.Length..];
            }
        }

        return key;
    }

    /// <summary>Trims, lower-cases, and collapses every run of whitespace to one space.</summary>
    private static string Normalise(string value)
    {
        var parts = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts).ToLowerInvariant();
    }
}
