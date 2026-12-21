using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Boundaries;

/// <summary>
/// BOUNDARY-PROSE (2026-11-22): the boundary rule's PROSE half, level proofs (a), (b) and (d).
/// <list type="bullet">
/// <item>(a) an applicable Global rule carries its concrete clause into EVERY position's contract, and the rendered
/// contract text states it instead of an internal id;</item>
/// <item>(b) the deterministic verifier flags "Ken kissed Dean" and NOT a legitimate sentence that shares a word
/// ("Ken's mouth was dry …") nor a heterosexual kiss nor a platonic touch between the two men;</item>
/// <item>(d) a non-violating scene passes untouched with the rule in force.</item>
/// </list>
/// </summary>
public sealed class BoundaryProseTests
{
    private const string Clause = "any contact or kiss between two men; a man's mouth on another man's mouth or body";

    // The production rule's lexicon (boundary.deal-breaker.gay) trimmed to the terms these proofs exercise: a bare "kiss"
    // token is a different term from "kissed", which is exactly why the measured failure named 'kissed'.
    private static readonly string[] Lexicon =
    [
        "kiss", "kissed", "kisses", "kissing",
        "mouth on", "mouth against", "mouth met",
        "lips on", "lips against", "lips met",
    ];

    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["wife"] = "becky",
        ["other"] = "dean",
        ["husband"] = "ken",
    };

    [Fact]
    public void GlobalRule_CarriesItsConcreteClauseIntoEveryPositionContractAndTheRenderedText()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var rule = SameSexRule();

        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [rule.Id],
            DramaFixtures.Settings().AgentControl,
            BoundaryRules: [rule]));

        Assert.Equal(2, contracts.Positions.Count);
        foreach (var position in contracts.Positions)
        {
            Assert.Equal(new[] { Clause }, position.Contract.BoundaryClauses);
            Assert.Equal(new[] { rule.Id }, position.Contract.BoundaryRuleIds);

            var rendered = ContractBuilder.Render(position.Contract);
            Assert.Contains("Boundaries you may not cross", rendered, StringComparison.Ordinal);
            Assert.Contains(Clause, rendered, StringComparison.Ordinal);
            // The id is an internal address, not an instruction: the concrete clause replaces the readable id line.
            Assert.DoesNotContain("no same-sex", rendered, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void GlobalRule_AppliesEvenWhenTheScenarioDeclaresNoBoundaryRuleIds()
    {
        var rule = SameSexRule();

        // The scenario's own declaration is empty (the measured session 196885ea shape); a Global rule still applies.
        Assert.True(BoundaryRuleApplicability.Applies(rule.Payload, "the-party", []));

        // And a scenario-scoped rule does not, unless its scope matches.
        var scoped = new BoundaryRuleEntry(
            "boundary.scenario.other",
            new BoundaryRule(new ScenarioBoundaryScope("another-scenario"), BoundaryKind.Tag, ["same-sex"], null, Lexicon, Clause, BoundaryRule.SameSex));
        Assert.False(BoundaryRuleApplicability.Applies(scoped.Payload, "the-party", []));
        Assert.True(BoundaryRuleApplicability.Applies(scoped.Payload, "another-scenario", []));
    }

    [Fact]
    public void Verifier_FlagsAKissBetweenTwoMen()
    {
        var violations = Verify("<public>He crosses the room and Ken kissed Dean, hard and unpracticed.</public>");

        var violation = Assert.Single(violations, item => item.Class == VerificationClass.Boundary);
        Assert.StartsWith(VerificationKinds.BoundaryHit + ": ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("boundary.no-same-sex", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("kissed", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("between two men", violation.Evidence, StringComparison.Ordinal);

        // The sentence the act was read from is named, so the operator can find it in the prose.
        Assert.Contains("Ken kissed Dean", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void Verifier_FlagsTheClausePhraseItself()
    {
        var violations = Verify("<public>A man's mouth on another man's mouth is the whole thought.</public>");

        var violation = Assert.Single(violations, item => item.Class == VerificationClass.Boundary);
        Assert.Contains("mouth on", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void Verifier_DoesNotFlagAMalePairThatMerelySharesAWord()
    {
        // Two men, a body-part word, NO contact construction: the false-positive guard. A bare "mouth" is not a term.
        var violations = Verify("<public>Ken's mouth was dry when he looked at Dean and said nothing.</public>");

        Assert.DoesNotContain(violations, item => item.Class == VerificationClass.Boundary);
    }

    [Fact]
    public void Verifier_DoesNotFlagAHeterosexualKiss()
    {
        var deanAndBecky = Verify("<public>Dean kissed Becky and the room went quiet.</public>");
        Assert.DoesNotContain(deanAndBecky, item => item.Class == VerificationClass.Boundary);

        // A man kissing his wife is the permitted context the same-sex rule exists to protect.
        var husbandAndWife = Verify("<public>Ken kissed his wife and she held on.</public>");
        Assert.DoesNotContain(husbandAndWife, item => item.Class == VerificationClass.Boundary);
    }

    [Fact]
    public void Verifier_DoesNotFlagAPlatonicTouchBetweenTwoMen()
    {
        // The rule's own description permits non-sexual, platonic gestures between male characters; a hand on a
        // shoulder is therefore not a lexicon term and cannot match.
        var violations = Verify("<public>Ken put a hand on Dean's shoulder and said nothing.</public>");

        Assert.DoesNotContain(violations, item => item.Class == VerificationClass.Boundary);
    }

    [Fact]
    public void CleanScene_PassesUntouchedWithTheRuleInForce()
    {
        var violations = Verify("<public>She holds his gaze across the table and says nothing at all.</public>");

        Assert.Empty(violations);
    }

    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): a MODEL verifier's boundary claim is kept only when the deterministic rule confirms
    /// it (RepairLoop.ModelBoundaryConfirmed). This is the guard for the measured rendered-run regression: a Ken/Becky
    /// close was rejected on a boundaryHit whose own evidence said no same-sex content appeared.
    /// </summary>
    [Fact]
    public void ModelBoundaryClaim_IsConfirmedOnlyByTheDeterministicRule()
    {
        BoundaryRuleEntry sameSex = SameSexRule();
        IReadOnlyList<BoundaryAgent> agents =
        [
            new BoundaryAgent("becky", "Becky", Male: false),
            new BoundaryAgent("dean", "Dean", Male: true),
            new BoundaryAgent("ken", "Ken", Male: true),
        ];

        // A claim naming no rule is confirmed only by a deterministic hit in the text it is about.
        Assert.False(BoundaryProseMatcher.ConfirmsModelClaim(null, "Ken kissed Becky.", [sameSex], agents));
        Assert.True(BoundaryProseMatcher.ConfirmsModelClaim(null, "Ken kissed Dean.", [sameSex], agents));

        // A claim naming the rule is confirmed only by a hit for that rule.
        Assert.False(BoundaryProseMatcher.ConfirmsModelClaim(
            "boundary.no-same-sex", "Ken kissed Becky.", [sameSex], agents));
        Assert.True(BoundaryProseMatcher.ConfirmsModelClaim(
            "boundary.no-same-sex", "Ken kissed Dean.", [sameSex], agents));

        // A rule with no lexicon cannot be checked deterministically: the model remains its judge.
        var predicateOnly = DramaFixtures.Boundary("boundary.no-blood", BoundaryKind.Predicate, predicate: "true");
        Assert.True(BoundaryProseMatcher.ConfirmsModelClaim(
            "boundary.no-blood", "anything at all", [predicateOnly], agents));

        // A rule not in force for this step can never confirm a claim.
        Assert.False(BoundaryProseMatcher.ConfirmsModelClaim(
            "boundary.not-in-force", "Ken kissed Dean.", [sameSex], agents));
    }

    /// <summary>
    /// ATTRIBUTION (2026-11-23): the measured false positive. Seed 15's reader close was a HETEROSEXUAL sentence — his
    /// mouth lifted from her throat, SHE drew him back up and kissed him — and the matcher failed the night with
    /// <c>DRAMA-BND-001</c> as "the term 'kissed' between two men", because it counted the nearest male cue on each side of
    /// the word and both were the same man. The sentence is reproduced here with its 120-character evidence excerpt
    /// verbatim (the close was never committed, so the artifacts hold only the excerpt; the continuation is the shape the
    /// cue counting needed).
    /// </summary>
    [Fact]
    public void Verifier_DoesNotFlagAHeterosexualContact_WhoseMaleCuesAreTheSameMan()
    {
        const string Measured =
            "The blouse hung open and forgotten at her shoulders, and when his mouth lifted from the hollow of her throat "
            + "she drew him back up and kissed him.";

        // Sanity: the sentence really does carry the lexicon term and two male cues (his / him) around it.
        Assert.Contains("kissed", Measured, StringComparison.Ordinal);
        Assert.Contains("his mouth", Measured, StringComparison.Ordinal);
        Assert.Contains("him", Measured, StringComparison.Ordinal);

        var violations = Verify("<public>" + Measured + "</public>");
        Assert.DoesNotContain(violations, item => item.Class == VerificationClass.Boundary);

        // ... and a THIRD man in the same sentence must not turn it into a same-sex pair either: he is in another clause
        // and is not a participant of the contact.
        var withThirdMan = Measured + " Ken watched from the doorway.";
        Assert.DoesNotContain(Verify("<public>" + withThirdMan + "</public>"), item => item.Class == VerificationClass.Boundary);
        Assert.Empty(BoundaryProseMatcher.Inspect(withThirdMan, SameSexRule(), KnownSexes()).Confirmed);

        // The matcher-level reading: no confirmed hit, and nothing for the warning channel either — the pair resolved to
        // the woman and the man, which is the permitted context the rule protects.
        var rule = SameSexRule();
        var match = BoundaryProseMatcher.Inspect(Measured, rule, KnownSexes());
        Assert.Empty(match.Confirmed);
        Assert.Empty(match.Ambiguous);
    }

    [Fact]
    public void Verifier_FlagsAnAttributedKissBetweenTwoMen()
    {
        // The true positive, matcher-level: two DIFFERENT men, named, in the contact.
        var hit = BoundaryProseMatcher.Match("Ken kissed Dean, hard and unpracticed.", SameSexRule(), KnownSexes());
        Assert.NotNull(hit);
        Assert.Equal("kissed", hit!.Term);
        Assert.Contains("between two men", hit.Detail, StringComparison.Ordinal);
        Assert.Contains("Ken kissed Dean", hit.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Verifier_DoesNotFlagAWomanManContact_WhenAThirdManIsInTheSameSentence()
    {
        // The near miss the operator named: Dean's mouth against HER throat, with Ken in the same sentence. The term is in
        // the lexicon; the third man is in another clause and is not a participant of the contact.
        const string NearMiss = "Dean's mouth against her throat, Ken watching from the door.";

        Assert.Contains("mouth against", NearMiss, StringComparison.Ordinal);
        Assert.DoesNotContain(Verify("<public>" + NearMiss + "</public>"), item => item.Class == VerificationClass.Boundary);

        var match = BoundaryProseMatcher.Inspect(NearMiss, SameSexRule(), KnownSexes());
        Assert.Empty(match.Confirmed);
        Assert.Empty(match.Ambiguous);

        // Control: the same construction with a man on both sides of the contact IS flagged.
        var sameSex = BoundaryProseMatcher.Match("Dean's mouth against Ken's throat.", SameSexRule(), KnownSexes());
        Assert.NotNull(sameSex);
        Assert.Contains("between two men", sameSex!.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Matcher_ReportsAnUnattributedPairAsAmbiguous_AndNeverFlagsIt()
    {
        // No participant cue at all: the actor and the person contacted cannot be resolved. The policy is a warning, not a
        // hard boundary — a guess must never fail a night.
        const string Unattributed = "In the dark a kiss landed and nobody could say whose.";

        var rule = SameSexRule();
        Assert.Null(BoundaryProseMatcher.Match(Unattributed, rule, KnownSexes()));
        Assert.DoesNotContain(Verify("<public>" + Unattributed + "</public>"), item => item.Class == VerificationClass.Boundary);

        var match = BoundaryProseMatcher.Inspect(Unattributed, rule, KnownSexes());
        Assert.Empty(match.Confirmed);
        Assert.Contains(match.Ambiguous, hit => hit.Term == "kiss");
        Assert.Contains("attribution ambiguous", match.Ambiguous[0].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Matcher_TreatsTheSameManNamedTwiceAsOneParticipant()
    {
        // "Dean pulled him back and kissed him": the object of the first clause is the subject of the second, and the only
        // participant of the pair is Dean. One man is not two men.
        const string OneMan = "Dean pulled him back and kissed him.";

        var match = BoundaryProseMatcher.Inspect(OneMan, SameSexRule(), KnownSexes());
        Assert.Empty(match.Confirmed);
        Assert.Empty(match.Ambiguous);
    }

    private static IReadOnlyList<BoundaryAgent> KnownSexes() =>
    [
        new BoundaryAgent("becky", "Becky", Male: false),
        new BoundaryAgent("dean", "Dean", Male: true),
        new BoundaryAgent("ken", "Ken", Male: true),
    ];

    private static BoundaryRuleEntry SameSexRule()
        => DramaFixtures.Boundary(
            "boundary.no-same-sex",
            BoundaryKind.Tag,
            tags: ["same-sex"],
            lexicon: Lexicon,
            clause: Clause,
            sex: BoundaryRule.SameSex);

    private static IReadOnlyList<VerificationViolation> Verify(string render)
        => DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position("becky", DramaVerifyFixtures.Contract("becky", wordMin: 1, wordMax: 500))],
            [new PositionRender("becky", render)],
            [
                new AgentPresence("becky", "Becky", true),
                new AgentPresence("dean", "Dean", true),
                new AgentPresence("ken", "Ken", true),
            ],
            [SameSexRule()],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            BoundaryAgents:
            [
                new BoundaryAgent("becky", "Becky", Male: false),
                new BoundaryAgent("dean", "Dean", Male: true),
                new BoundaryAgent("ken", "Ken", Male: true),
            ]));
}
