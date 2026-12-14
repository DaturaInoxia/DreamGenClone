using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-6 (G): the <c>DriftRule</c> set (CONTENT-S2 section 3.6). Unmet needs grow, arousal / tension / guilt /
/// intoxication decay, attraction and closeness grow through contact, and the couple's satisfaction drifts with
/// frequency. Each rule applies at most once per elapsed clock hour (the world advancer's drift pass). The values are
/// pure (no database read), so the converter is deterministic.
/// </summary>
public static class DriftRuleConverter
{
    /// <summary>
    /// W2: "Arousal fades when nothing sustains it" is now the rule's actual predicate instead of an unconditional clock.
    /// A landed intimacy step or a forbidden touch that names this agent within the last story hour is the sustainer;
    /// below a resting 5 there is nothing left to fade (which also stops the drift from pinning the dimension at 0).
    /// <para>
    /// D-293 (2026-12-09): the touch is read in BOTH slot orders. The extraction writes the actor first, so a touch on the
    /// wife is <c>{a: other, b: wife}</c> and an <c>{a: self}</c>-only pattern missed it — she kept cooling through the one
    /// fact that should have paused it while the man who touched her got the gain.
    /// </para>
    /// </summary>
    private const string ArousalSustainedRecently =
        "since(fact('intimacy-step', {a: self}), none: 9999) >= 60"
        + " and since(fact('forbidden-touch', {a: other, b: self}), none: 9999) >= 60"
        + " and since(fact('forbidden-touch', {a: self, b: other}), none: 9999) >= 60"
        + " and agent(self).affect.arousal > 5";

    /// <summary>
    /// W2: "An unmet need for closeness grows while she is alone in a room of people" is now the rule's predicate. A
    /// per-agent drift rule binds only <c>self</c>, so "alone" cannot name a partner; the faithful available signal is
    /// whether the need is UNMET (above the satisfied floor) and not already at the cap, which stops a need already met
    /// from growing and keeps a silent night off the 100 clamp. Deliberately not keyed on a recent intimacy step: the
    /// need is the ladder's own pressure signal, so suppressing its recovery after every rung collapses later escalation.
    /// </summary>
    private const string IntimacyNeedUnanswered =
        "agent(self).need.intimacy > 20 and agent(self).need.intimacy < 95";

    /// <summary>
    /// W2: "grows while she is not noticed" is the rule's actual predicate. A <c>noticed</c> fact names the observer as
    /// <c>a</c> and the subject as <c>b</c> (bg.host writes <c>{a: background, b: wife}</c>), so <c>{b: self}</c> means
    /// this agent was noticed; that suppresses growth for an hour. The 95 cap keeps a silent night off the 100 clamp.
    /// </summary>
    private const string AttentionUnanswered =
        "since(fact('noticed', {b: self}), none: 9999) >= 60 and agent(self).need.attention < 95";

    /// <summary>
    /// The crossover path's exposure predicate: an agent whose recent history carries a charged two-hander is under
    /// exposure and its resistance drifts down. The agent binding now carries <c>other</c> (D-293), so the pair can be
    /// NAMED instead of assumed: the two <c>forbidden-touch</c>/<c>desire-spoken</c> terms read BOTH slot orders, because
    /// the extraction writes the actor first (a touch on her is <c>{a: other, b: self}</c>) while the engine writes the
    /// subject first (<c>desire-spoken</c> from her check is <c>{a: self, b: other}</c>). Before this, only facts she
    /// originated counted, so a night where he touched her never moved her.
    /// <list type="bullet">
    /// <item><c>advance-refused {a: self, beat: 'agenda:keep-distance'}</c> - she stayed where she was while he was near;
    /// the refusal is exposure too, which is what lets a LOYAL wife's resistance start moving before she has crossed
    /// anything (the defect this exists for: only the crossing events used to move conscience, so a wife who never
    /// crossed could never become willing).</item>
    /// <item><c>tension-spike {a: self}</c> - she closed the distance and the charged moment landed.</item>
    /// <item><c>forbidden-touch</c> / <c>desire-spoken</c> in either order - the named crossings the brief calls out.</item>
    /// </list>
    /// The 240-minute window is "recent history" in story time: eight 30-minute beats, far longer than the beat that
    /// produced the fact and much shorter than a night, so the erosion stops when the exposure stops.
    /// </summary>
    private const string ExposedToTemptation =
        "since(fact('advance-refused', {a: self, beat: 'agenda:keep-distance'}), none: 9999) <= 240"
        + " or since(fact('tension-spike', {a: self}), none: 9999) <= 240"
        + " or since(fact('forbidden-touch', {a: other, b: self}), none: 9999) <= 240"
        + " or since(fact('forbidden-touch', {a: self, b: other}), none: 9999) <= 240"
        + " or since(fact('desire-spoken', {a: other, b: self}), none: 9999) <= 240"
        + " or since(fact('desire-spoken', {a: self, b: other}), none: 9999) <= 240";

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();
        return Convert();
    }

    /// <summary>The deterministic entry set (exposed for the tests that assert the values directly).</summary>
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>
        {
            Rule("drift.need.attention", DriftOwner.Agent, "An unmet need for attention grows while she is not noticed.",
                AttentionUnanswered, "add(agent(self).need.attention, 2)"),
            Rule("drift.need.intimacy", DriftOwner.Agent, "An unmet need for closeness grows while she is alone in a room of people.",
                IntimacyNeedUnanswered, "add(agent(self).need.intimacy, 1)"),
            Rule("drift.affect.arousal", DriftOwner.Agent, "Arousal fades when nothing sustains it.",
                ArousalSustainedRecently, "add(agent(self).affect.arousal, -2)"),
            // The crossover path (the operator's principle: "they should break; it only needs a small crossover"). Being
            // near him must MOVE her, not merely slow her decay. Arousal's -2/h fade is exactly offset and then outpaced:
            // +3/h under exposure is a net +1/h. The same hour is worth one landed tension-spike (+3), so a sustained
            // proximity hour is a charged moment's worth of want, not a new scale.
            Rule("drift.affect.arousal-proximity", DriftOwner.Agent,
                "Arousal rises while she is under sustained exposure to the other man.",
                ExposedToTemptation, "add(agent(self).affect.arousal, 3)"),
            Rule("drift.affect.tension", DriftOwner.Agent, "Tension eases when nothing sustains it.",
                "true", "add(agent(self).affect.tension, -2)"),
            // "Tension eases when nothing sustains it" - and proximity IS the sustainer. +3/h against the -2/h ease is a
            // net +1/h while he is near, so the charge does not leak away between the beats that touch her.
            Rule("drift.affect.tension-proximity", DriftOwner.Agent,
                "Tension holds while she is under sustained exposure to the other man.",
                ExposedToTemptation, "add(agent(self).affect.tension, 3)"),
            // Resistance. The boundary is the line she has drawn; the conscience is the cost of crossing it. They erode
            // at the existing slow-drift scale: boundary -1/h matches need.intimacy's +1/h growth, conscience -0.5/h
            // matches guilt's -0.5/h fade. Both are well below arousal's -2/h mood swing (a disposition moves slower
            // than a feeling), but over a six-hour party that is -6 boundary and -3 conscience - a real crack rather
            // than the flat line the defect session recorded.
            Rule("drift.disposition.boundaryFirmness", DriftOwner.Agent,
                "Sustained exposure to the other man slowly lowers the line she has drawn.",
                ExposedToTemptation, "add(agent(self).disposition.boundaryFirmness, -1)"),
            Rule("drift.disposition.conscience", DriftOwner.Agent,
                "Sustained exposure to the other man slowly quiets her conscience.",
                ExposedToTemptation, "add(agent(self).disposition.conscience, -0.5)"),
            Rule("drift.affect.guilt", DriftOwner.Agent, "Guilt fades slowly unless something reinforces it.",
                "true", "add(agent(self).affect.guilt, -0.5)"),
            Rule("drift.affect.intoxication", DriftOwner.Agent, "Drink wears off over the evening.",
                "true", "add(agent(self).affect.intoxication, -1)"),
            Rule("drift.dyad.attraction", DriftOwner.Dyad, "Attraction grows slowly through continued contact.",
                "true", "add(dyad(a, b).attraction, 0.5)"),
            Rule("drift.dyad.closeness", DriftOwner.Dyad, "Closeness grows slowly through continued contact.",
                "true", "add(dyad(a, b).closeness, 0.5)"),
            // S3 (SCENE-FRAMING DESIGN E.2, D.4): the pair's own noise decays. -25/hour is roughly one three-band step per
            // 1.3 elapsed story-hours, so a loud act carries for the next beat or two and a couple who stop and LISTEN lose
            // about 8 points in a 20-minute beat — waiting one beat is not a free reset, waiting three or four is a real
            // reduction. That is the scale that makes "wait and listen" a beat instead of a formality. It is much faster
            // than the mood drifts (-2/h arousal, tension) because noise is an ACT, not a feeling: it stops when they stop.
            // The design's illustrative -120/hour was rejected: it floors the dimension inside a single elapsed hour, so
            // every gap would produce the same 0 and the band could not move a step at a time.
            Rule("drift.dyad.noise", DriftOwner.Dyad,
                "The noise the pair make decays once they stop; a loud room cannot make them quieter than the room.",
                "true", "add(dyad(a, b).noise, -25)"),
            Rule("drift.couple.satisfaction", DriftOwner.Couple, "A couple's satisfaction drifts down while nothing renews it.",
                "true", "add(couple(a, b).intimacy.satisfaction(a), -1)", "add(couple(a, b).intimacy.satisfaction(b), -1)"),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Rule(
        string id,
        DriftOwner owner,
        string description,
        string applies,
        params string[] effects)
    {
        var payload = new DriftRule(owner, Applies: applies, PerHour: effects);

        return new ContentPackEntry(
            CatalogKinds.DriftRule,
            id,
            "Global",
            id,
            description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.6 " + id)),
            MigrationCommon.Serialize(payload));
    }
}
