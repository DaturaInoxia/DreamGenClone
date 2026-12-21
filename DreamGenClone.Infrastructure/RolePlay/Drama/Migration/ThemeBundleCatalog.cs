namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// One theme bundle: the operator-facing label, the model's definition, the arcs its headless what-if reads, the
/// <c>scenarioDistinction</c> that says what makes it this theme rather than the neighbouring one, and the sibling the
/// small negative weight discourages.
/// </summary>
internal sealed record ThemeBundleSpec(
    string Family,
    string Label,
    string Description,
    IReadOnlyList<string> Recognizers,
    string Distinction,
    string? Rival);

/// <summary>
/// THEME-MODEL MIGRATION (2026-11-24, <c>THEME-MODEL.md</c> §1-§2 and §6): the NINE themes as tendency bundles.
/// <para>
/// <b>One table, one definition.</b> The bundle's label, description and <c>scenarioDistinction</c> are the model's own
/// definition of the theme, not a summary of a legacy row. The five families that also carry the legacy five-stage
/// conversion (<c>exhibitionism</c>, <c>public-facade</c>, <c>wife-reawakening</c>, <c>stag-vixen</c>,
/// <c>threesome-exclusion</c>) read their label and description from this table, so a chain situation, the create screen
/// and the bundle can never name the same theme three different ways.
/// </para>
/// <para>
/// <b>The nine, in the model's order.</b> 1 Exhibitionism, 2 Under his nose, 3 The Affair, 4 The Fling, 5 Awakening,
/// 6 Stag, 7 Cuckold, 8 Competition, 9 The Collection. The four legacy families that were not themes are gone from this
/// table: <c>public-facade-exhibition</c> (display + concealment in one night is 1 and 2, no combo needed),
/// <c>public-discovery</c> (discovery is the branch, not a theme) and <c>brief-disappearance</c> (a mode of 2, so its
/// acts are tagged <c>theme:public-facade</c>).
/// </para>
/// <para>
/// <b>Stable ids, new labels.</b> The four renamed themes keep their existing bundle entry ids
/// (<c>tendency.public-facade</c>, <c>tendency.wife-reawakening</c>, <c>tendency.stag-vixen</c>,
/// <c>tendency.threesome-exclusion</c>) because those ids are referenced by stored ScenarioSetup payloads, the session
/// settings and the operator's existing sessions; the LABEL is the model's name. Only the four themes the pack never had
/// as bundles gain new ids (<c>tendency.affair</c>, <c>tendency.fling</c>, <c>tendency.competition</c>,
/// <c>tendency.collection</c>).
/// </para>
/// <para>
/// <b>Rival weights.</b> Each bundle carries its own <c>theme:&lt;family&gt;</c> at 0.5 and a −0.3 nudge on the sibling it
/// is most often confused with. The rival is a small discouragement inside the ±15% spark nudge; it is never a gate and a
/// family absent from the session's list is still tested. The pairs are the model's adjacencies: display/concealment
/// (1 ↔ 2), history/no history (3 ↔ 4), blessing/exclusion (6 ↔ 7), courting/juggling (8 ↔ 9), and Awakening against the
/// display it is often mistaken for (5 → 1).
/// </para>
/// </summary>
internal static class ThemeBundleCatalog
{
    /// <summary>The verbatim legacy V4 definition of Under his nose (operator request 2026-11-23, restored in 1.6.10).</summary>
    internal const string UnderHisNoseDistinction =
        "The husband is physically present — nearby or within conversational range — but unaware of the transgression, "
        + "which happens either in an adjacent space (briefly separated at a party) or concealed in plain sight (under a "
        + "table, behind a counter, or otherwise hidden from the waist down). Exhibitionist behaviour is frequent — "
        + "flashing breasts, pussy or ass, bending over in revealing positions, masturbating or touching herself in "
        + "visible ways, or performing lewd acts for the other man — and afterwards she stays composed, engages normally "
        + "with her partner and others, and projects a facade of normalcy while carrying the secret.";

    internal static readonly IReadOnlyList<ThemeBundleSpec> All =
    [
        new(
            "exhibitionism",
            "Exhibitionism",
            "She displays to entice him — the flash, the bend, the deliberate show.",
            ["arc.affair", "arc.discovery"],
            "The wife displays to entice a man while her husband is present and not looking: her exhibitionism, thrill "
                + "and self-regard meet his inattention. The display itself is the act, and her husband does not perceive "
                + "it.",
            "public-facade"),

        new(
            "public-facade",
            "Under his nose",
            "The act itself with him present and unaware — concealed in plain sight, or briefly aside.",
            ["arc.discovery"],
            UnderHisNoseDistinction,
            "exhibitionism"),

        new(
            "affair",
            "The Affair",
            "They have done it before — prior intimacy, a routine, an excuse that already works.",
            ["arc.affair"],
            "The wife and the other man have a history: a routine, an alibi that already works, and the habit of lying. "
                + "His absence or his inattention makes it possible; his suspicion, if it grows, ends it. He does not know "
                + "until the pattern shows.",
            "fling"),

        new(
            "fling",
            "The Fling",
            "The first time with this man — no history, no routine, nothing to fall back on.",
            ["arc.affair"],
            "The first time with this man: her freedom, novelty and disinhibition meet a husband who is present, absent "
                + "or indifferent — he is not what makes it possible. He does not know.",
            "affair"),

        new(
            "wife-reawakening",
            "Awakening",
            "Good sex rewrites her — inhibitions fall, risks appeal, her standards drop, and she wants sex, and to make "
                + "men come, more than she wants anything else.",
            ["arc.affair"],
            "A skilled lover gives her good sex and it rewrites her: her inhibitions fall, risks appeal, her standards "
                + "drop, and she wants sex and to make men come more than she wants anything else. His neglect or poor "
                + "sex is the cause; after that he is irrelevant. He does not know, or learns too late.",
            "exhibitionism"),

        new(
            "stag-vixen",
            "Stag",
            "She is with another man with his blessing, and it pleases him — he joins, or watches and enjoys it.",
            ["arc.sanctioned"],
            "She is with another man with her husband's blessing, and it pleases him: her openness, trust and appetite "
                + "meet his compersion and encouragement. He knows and wants it; his voyeurism decides whether he watches "
                + "or joins.",
            "threesome-exclusion"),

        new(
            "threesome-exclusion",
            "Cuckold",
            "She takes another man and excludes him — made to watch, wait, listen, or be told afterwards.",
            ["arc.sanctioned"],
            "She takes another man and excludes her husband: her assertiveness, coldness and appetite for power meet his "
                + "desire for humiliation. He knows, and that is the point — made to watch, wait, listen, or be told "
                + "afterwards.",
            "stag-vixen"),

        new(
            "competition",
            "Competition",
            "Two or three men courting her at once — she has not chosen.",
            ["arc.discovery"],
            "Two or three men court her at once and she has not chosen: her appetite, attention need and indecision meet "
                + "a husband who is unaware, amused or threatened. He does not know.",
            "collection"),

        new(
            "collection",
            "The Collection",
            "She has more than one lover and juggles them.",
            ["arc.discovery"],
            "She has more than one lover and juggles them: appetite, nerve and organisational coldness against a husband "
                + "who is unaware, or knows and cannot stop it. The collection is not a group scene — at most one man is "
                + "ever in her room.",
            "competition"),
    ];

    internal static ThemeBundleSpec Require(string family)
    {
        foreach (var spec in All)
        {
            if (string.Equals(spec.Family, family, StringComparison.Ordinal))
            {
                return spec;
            }
        }

        throw new DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException(
            "DRAMA-CFG-002",
            $"ThemeBundleCatalog: no theme bundle is registered for '{family}'.");
    }

    internal static string Label(string family) => Require(family).Label;

    internal static string Description(string family) => Require(family).Description;
}
