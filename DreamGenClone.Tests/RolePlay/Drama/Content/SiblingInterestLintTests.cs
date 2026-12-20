using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE SIBLING-INTEREST LINT, AS A TEST (EROTIC-ARC-PLAN §4 Phase 3 and §8 D2).
/// <para>
/// The measurement that opened Phase 3 is <c>artifacts/tmp/sibling_interest_lint.py</c>: a sibling group is a set of
/// storylets that are alternatives for the same moment, and a group whose members share the same top-weighted dimension is
/// a PIVOT — her character cannot choose the response, because the same number prices every member. Phase 3's fix is
/// opposed registers: the base pivot plus 2-3 rows that read DISJOINT top dimensions, so the same state can rank them
/// differently.
/// </para>
/// <para>
/// <b>Scope.</b> This test enforces the rule on the families Phase 3 fixed: the first batch's <c>humiliate</c>, <c>om</c>
/// and <c>act</c>, the second batch's four sibling-interest families — <c>facilitate</c> (the two facilitator pivots),
/// <c>display</c> (the three pivot displays), <c>publicfacade</c> (its three shared-top-dim pairs) and <c>facade</c> (the
/// almost-seen game) — the third batch's four: <c>group</c> (the directing, the taking of two and the gathering),
/// <c>collect</c> (the keeping-apart and the playing), <c>compete</c> (the comparison and the keeping-guessing) and
/// <c>rival</c> (the one-up and the move in the other's absence) — and the final batch's six small families:
/// <c>frame</c> (the cover failure, the recording pair and the near miss), <c>conceal</c> (the watcher's two),
/// <c>discovery</c> (the noticing and the evidence), <c>brief</c> (the slip-away and the hidden mark),
/// <c>affair</c> (the alibi and the double life) and <c>awaken</c> (her asking and her directing). A family outside the
/// scope is measured by the script, not by this test.
/// </para>
/// <para>
/// <b>What a sibling group is here.</b> The base pivot and its register variants: <c>humiliate.compare</c> with
/// <c>humiliate.compare.proud</c> and <c>humiliate.compare.ashamed</c>; <c>om.claim</c> with <c>om.claim.tender</c>;
/// <c>act.kiss</c> with its three registers; <c>facilitate.give-the-room</c> with <c>.eager</c> and
/// <c>.reluctant</c>; <c>display.bend</c> with <c>.unaware</c> and <c>.daring</c>; <c>publicfacade.under-cover</c> with
/// <c>.composed</c> and <c>.shaken</c>; <c>facade.almost-seen</c> with <c>.composed</c> and <c>.shaken</c>;
/// <c>group.directs-them</c> with <c>.dominant</c> and <c>.yielding</c>; <c>compete.compare</c> with <c>.confident</c>
/// and <c>.ashamed</c>; <c>rival.one-ups</c> with <c>.scornful</c> and <c>.desperate</c>. The group key is
/// the longest existing storylet-id prefix of the id, so a future variant of an existing pivot joins its group
/// automatically. The base acts of DIFFERENT pivots are not siblings of one another: <c>humiliate.compare</c> and
/// <c>humiliate.wait-in-the-hall.dreading</c> may read the same dim (the phase's rows do), because they are not
/// alternatives for the same beat — the same reason §8 pairs the variants at a rung rather than across rungs, and the
/// reason the three <c>display.*.daring</c> rows (three different displays) are not one group.
/// </para>
/// <para>
/// <b>The term grammar is the script's.</b> A term is <c>weight * agent(role).dimension / 100</c>, with the optional
/// parenthesised negated form <c>weight * (1 - agent(role).dimension / 100)</c> the pack uses for "the LESS of this, the
/// more likely" (<c>om.back-off</c>, <c>humiliate.admit-it</c>). A negated term still reads the dimension, so it is counted;
/// the test proves the negated form is parsed rather than silently skipped.
/// </para>
/// </summary>
public sealed class SiblingInterestLintTests
{
    /// <summary>
    /// The families Phase 3 fixed: the first batch's three, the second batch's four, the third batch's four, and the
    /// final batch's six small families (<c>frame</c>, <c>conceal</c>, <c>discovery</c>, <c>brief</c>, <c>affair</c>,
    /// <c>awaken</c>).
    /// </summary>
    private static readonly string[] Phase3Families =
        ["humiliate", "om", "act", "facilitate", "display", "publicfacade", "facade", "group", "collect", "compete", "rival",
         "frame", "conceal", "discovery", "brief", "affair", "awaken"];

    /// <summary>
    /// The script's own term regex, extended only for the negated form: <c>(1 - agent(...))</c>. The weight is captured as
    /// written; the role and dimension are the dim the term reads.
    /// </summary>
    private static readonly Regex Term = new(
        @"(\d+(?:\.\d+)?)\s*\*\s*\(?\s*(?:1\s*-\s*)?agent\((\w+)\)\.([A-Za-z.]+)\s*/\s*100",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>The pivots the phase's register work produced; the pack-level test asserts they are all covered.</summary>
    private static readonly string[] ExpectedGroups =
    [
        "humiliate.compare",
        "humiliate.thank-him",
        "humiliate.wait-in-the-hall",
        "om.pursue",
        "om.claim",
        "act.kiss",
        "act.grind.through-cloth",
        "act.grind.bare",
        "act.penetrative.ride",
        "act.penetrative.missionary",
        "act.penetrative.behind",
        // EROTIC-ARC PHASE 3, second batch (2026-12-02): the facilitator beats' two pivots, the three pivot displays, the
        // public-facade family's three shared-top-dim pairs and the facade family's almost-seen game.
        "facilitate.give-the-room",
        "facilitate.look-away",
        "display.kneel",
        "display.bend",
        "display.upskirt",
        "publicfacade.under-cover",
        "publicfacade.display-unseen",
        "publicfacade.composed-return",
        "facade.almost-seen",
        // EROTIC-ARC PHASE 3, third batch (2026-12-02): the group family's three pivots (the directing, the taking of
        // two, the gathering), the collection's two (the keeping-apart, the playing), the competition pair (the
        // comparison, the keeping-guessing) and the rivalry pair (the one-up, the move in the other's absence).
        "group.directs-them",
        "group.takes-two",
        "group.gathers-them",
        "collect.keeps-them-apart",
        "collect.plays-them",
        "compete.compare",
        "compete.keep-guessing",
        "rival.one-ups",
        "rival.opportunity",
        // EROTIC-ARC PHASE 3, final batch (2026-12-02): the WHOLE act ladder — the twenty-four rungs the first batch did
        // not vary, each now a pivot of its base plus the three registers.
        "act.touch.clothed",
        "act.bare-skin",
        "act.undress",
        "act.gaze",
        "act.hand-brush",
        "act.hold",
        "act.neck",
        "act.breast",
        "act.show.him",
        "act.manual.her",
        "act.manual.him",
        "act.manual.mutual",
        "act.oral.her",
        "act.oral.him",
        "act.oral.mutual",
        "act.grind.her",
        "act.penetrative.bent-over",
        "act.penetrative.lap",
        "act.penetrative.legs-up",
        "act.penetrative.prone",
        "act.penetrative.pounding",
        "act.penetrative.spoon",
        "act.penetrative.standing",
        "act.penetrative.wall",
        // D-468: the other-man-initiated counterparts, each a base plus its three registers. The base row of each
        // counterpart joins the existing family group; its registers form this new pivot group.
        "act.kiss.other",
        "act.touch.clothed.other",
        "act.grind.bare.other",
        "act.grind.her.other",
        "act.grind.through-cloth.other",
        "act.manual.mutual.other",
        "act.oral.mutual.other",
        "act.penetrative.lap.other",
        "act.penetrative.ride.other",
        "act.gaze.other",
        "act.hand-brush.other",
        // ... and the six small families the final batch reached: the brief-disappearance pair, the two discovery pivots,
        // the cover failure and the recording pair with the near miss, the watcher's two, the alibi and the double life,
        // and her asking and directing.
        "brief.slip-away",
        "brief.hide-mark",
        "discovery.someone-notices",
        "discovery.evidence-appears",
        "frame.cover.fail",
        "frame.camera.plant",
        "frame.camera.found",
        "frame.near.miss",
        "conceal.watcher.take",
        "conceal.watcher.follow",
        "affair.cover-story",
        "affair.double-life",
        "awaken.asks-for-it",
        "awaken.directs-him",
    ];

    [Fact]
    public void NoRegisterSiblingsInThePhase3Families_ShareTheirTopWeightedDimension()
    {
        var storylets = LoadStorylets();
        var ids = storylets.Keys.ToHashSet(StringComparer.Ordinal);
        var rows = storylets
            .Where(pair => Phase3Families.Contains(FamilyOf(pair.Key), StringComparer.Ordinal))
            .Select(pair => (Id: pair.Key, pair.Value.Interest))
            .ToList();

        var violations = SharedTopViolations(rows, id => GroupKey(id, ids));

        Assert.True(
            violations.Count == 0,
            "sibling registers share their top-weighted dimension (the pivot's character cannot choose):\n  "
            + string.Join("\n  ", violations));

        // The test cannot be vacuous: every pivot the phase fixed is a group of at least two, and the rule was applied to
        // each. A renamed row that dropped a group is a failure here, not a quiet pass.
        var groups = rows
            .Where(row => Terms(row.Interest).Count > 0)
            .GroupBy(row => GroupKey(row.Id, ids), StringComparer.Ordinal)
            .Where(group => group.Count() >= 2)
            .Select(group => group.Key)
            .OrderBy(key => key, StringComparer.Ordinal)
            .ToList();
        Assert.Equal(ExpectedGroups.OrderBy(key => key, StringComparer.Ordinal), groups);
    }

    /// <summary>
    /// The rule's own failing case, so a green pack cannot hide a broken lint: two rows whose top-weighted dim is the same
    /// produce a violation even when the rest of their formulas differ.
    /// </summary>
    [Fact]
    public void TheRule_FailsOnTwoSiblingsReadingTheSameTopDimension()
    {
        var violations = SharedTopViolations(
            [
                ("pivot.base", "clamp(4 + 6 * (agent(wife).disposition.warmth / 100), 0, 40)"),
                ("pivot.sibling", "clamp(2 + 3 * (agent(wife).affect.guilt / 100)"
                    + " + 9 * (agent(wife).disposition.warmth / 100), 0, 40)"),
            ],
            _ => "pivot");

        Assert.Single(violations);
        Assert.Contains("disposition.warmth", violations[0], StringComparison.Ordinal);
        Assert.Contains("pivot.base", violations[0], StringComparison.Ordinal);
        Assert.Contains("pivot.sibling", violations[0], StringComparison.Ordinal);
    }

    /// <summary>
    /// A negated term is READ, not skipped: the script's regex would drop <c>(1 - agent(...))</c>, which would make
    /// <c>om.back-off</c>'s assertiveness term invisible and let a real collision through. This pins the extended grammar.
    /// </summary>
    [Fact]
    public void ANegatedTerm_IsStillCountedAsTheDimensionItReads()
    {
        var terms = Terms("clamp(3 + 12 * (1 - agent(other).disposition.assertiveness / 100)"
            + " + 8 * (1 - agent(other).drive.pursuit / 100), 0, 23)");

        Assert.Equal(2, terms.Count);
        Assert.Equal(("other", "disposition.assertiveness", 12m), terms[0]);
        Assert.Equal(("other", "drive.pursuit", 8m), terms[1]);
        Assert.Equal("disposition.assertiveness", Top(terms).Dim);
        Assert.Equal(12m, Top(terms).Weight);
    }

    /// <summary>
    /// The real <c>om.back-off</c> is the pack's own negated formula; it must parse to two real terms. This is the guard's
    /// guard: if the pack ever drops such a formula, this test says so rather than the lint silently ignoring it.
    /// </summary>
    [Fact]
    public void ThePacksOwnBackOffFormula_ParsesWithBothNegatedTerms()
    {
        var backOff = LoadStorylets()["om.back-off"];
        var terms = Terms(backOff.Interest);

        Assert.Equal(2, terms.Count);
        Assert.Equal("disposition.assertiveness", Top(terms).Dim);
    }

    // ── the rule, in one place ──────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The rule: within each sibling group, no two rows whose interest carries numeric terms may share their top-weighted
    /// dimension (the max term's dimension; the weight is what "top" means). Rows with a constant interest have no term and
    /// cannot collide; rows in a one-member group are not siblings.
    /// </summary>
    internal static IReadOnlyList<string> SharedTopViolations(
        IReadOnlyList<(string Id, string Interest)> rows,
        Func<string, string> groupOf)
    {
        var violations = new List<string>();
        var groups = rows
            .Select(row => (row.Id, row.Interest, Group: groupOf(row.Id), Terms: Terms(row.Interest)))
            .Where(row => row.Terms.Count > 0)
            .GroupBy(row => row.Group, StringComparer.Ordinal);
        foreach (var group in groups)
        {
            var members = group.ToList();
            if (members.Count < 2)
            {
                continue;
            }

            foreach (var bucket in members.GroupBy(member => Top(member.Terms).Dim, StringComparer.Ordinal))
            {
                if (bucket.Count() < 2)
                {
                    continue;
                }

                violations.Add(
                    bucket.Key + " is the top dimension of " + group.Key + ": "
                    + string.Join(", ", bucket.Select(member => member.Id)));
            }
        }

        return violations;
    }

    /// <summary>The group key: the longest existing storylet-id prefix of the id (the pivot), else the id itself.</summary>
    internal static string GroupKey(string id, IReadOnlyCollection<string> existingIds)
    {
        var parts = id.Split('.');
        for (var take = parts.Length - 1; take >= 1; take--)
        {
            var prefix = string.Join('.', parts.Take(take));
            if (existingIds.Contains(prefix))
            {
                return prefix;
            }
        }

        return id;
    }

    internal static List<(string Role, string Dim, decimal Weight)> Terms(string interest)
        => Term.Matches(interest)
            .Select(match => (
                Role: match.Groups[2].Value,
                Dim: match.Groups[3].Value,
                Weight: decimal.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)))
            .ToList();

    /// <summary>
    /// The script's own top-term selection: <c>max(terms)</c> over the tuple (weight, role, dimension), so ties resolve the
    /// same way the measurement did.
    /// </summary>
    internal static (string Role, string Dim, decimal Weight) Top(
        IReadOnlyList<(string Role, string Dim, decimal Weight)> terms)
        => terms
            .OrderByDescending(term => term.Weight)
            .ThenByDescending(term => term.Role, StringComparer.Ordinal)
            .ThenByDescending(term => term.Dim, StringComparer.Ordinal)
            .First();

    private static string FamilyOf(string id) => id.Split('.')[0];

    private static SortedDictionary<string, Storylet> LoadStorylets()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var result = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            result[entry.EntryId] = Assert.IsType<Storylet>(payload);
        }

        return result;
    }
}
