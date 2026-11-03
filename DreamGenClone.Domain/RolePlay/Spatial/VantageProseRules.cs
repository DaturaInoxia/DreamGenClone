using System.Text.RegularExpressions;

namespace DreamGenClone.Domain.RolePlay.Spatial;

/// <summary>
/// The shared prose vocabulary the spatial validator and the image contract validator both use (B-169 FR-7 rules
/// 5–7, D15). Defined once here so a term added to one surface cannot drift from the other.
/// </summary>
public static class VantageProseRules
{
    /// <summary>
    /// Compass terms are forbidden in RP and image prose because the plan frame is relative, not geographical; a
    /// compass word in a prompt also tells the image model a direction the author never established.
    /// </summary>
    private static readonly Regex Compass = new(
        @"\b(?:north|south|east|west)(?:east|west|ern|erns|ward|wards)?\b|\b(?:northern|southern|eastern|western)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// People/observer bodies. The list mirrors the intent of the image contract's POV rules: a camera view is a
    /// picture of a place, and a person written into it changes what the model draws.
    /// </summary>
    private static readonly string[] PeopleTerms =
    [
        "person", "persons", "people", "human", "humans", "man", "men", "woman", "women",
        "boy", "boys", "girl", "girls", "male", "males", "female", "females",
        "observer", "observers", "onlooker", "onlookers", "bystander", "bystanders",
        "camera operator", "photographer", "she", "he", "her", "him", "his", "hers"
    ];

    /// <summary>
    /// Negations that legitimately name people only to exclude them ("no people", the standard empty-scene clause).
    /// They are removed before the positive people test, so the vocabulary does not punish the phrase it encourages.
    /// </summary>
    private static readonly Regex NegatedPeople = new(
        @"\b(?:no|without|zero|free\s+of|empty\s+of)\s+(?:people|persons?|humans?|anyone|anybody|one|figures?|observers?)\b"
        + @"|\bnobody\b|\bnobody\s+else\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Every compass term in <paramref name="text"/>, distinct, in text order.</summary>
    public static IReadOnlyList<string> CompassTermsIn(string? text)
        => Matches(Compass, text);

    /// <summary>Every positive people/observer term in <paramref name="text"/>; negated exclusions are ignored.</summary>
    public static IReadOnlyList<string> PeopleTermsIn(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var stripped = NegatedPeople.Replace(text, " ");
        return PeopleTerms
            .Where(term => ContainsPeopleTerm(stripped, term))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Whether <paramref name="text"/> contains the people term as a word. Hyphens count as part of a word here, so
    /// "La-Z-Boy" never matches "boy" — the prop name is not a person.
    /// </summary>
    private static bool ContainsPeopleTerm(string text, string term)
        => Regex.IsMatch(
            text,
            $@"(?<![\p{{L}}\p{{N}}-]){Regex.Escape(term)}(?![\p{{L}}\p{{N}}-])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// The off-frame names that appear in <paramref name="text"/>. Whole-word matching, so "couch" never matches
    /// "couching" and a short name never matches inside a longer word.
    /// </summary>
    public static IReadOnlyList<string> OffFrameNamesIn(string? text, IEnumerable<string> names)
        => string.IsNullOrWhiteSpace(text)
            ? []
            : names
                .Where(name => !string.IsNullOrWhiteSpace(name) && ContainsName(text, name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

    /// <summary>Whether <paramref name="text"/> names <paramref name="name"/> as a whole word.</summary>
    public static bool ContainsName(string text, string name)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(name)) return false;
        return Regex.IsMatch(
            text,
            $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(name.Trim())}(?![\p{{L}}\p{{N}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    /// <summary>The people/observer vocabulary, for a caller that wants to state the rule rather than only test it.</summary>
    public static IReadOnlyList<string> PeopleVocabulary => PeopleTerms;

    private static IReadOnlyList<string> Matches(Regex regex, string? text)
        => string.IsNullOrWhiteSpace(text)
            ? []
            : regex.Matches(text)
                .Select(match => match.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
}
