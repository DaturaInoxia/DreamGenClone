using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// The display acts (2026-11-21): Exhibitionism's missing focus beats, and the <c>displayed</c> fact they write.
/// <para>
/// <b>The fact.</b> <c>displayed(a=wife, b=other, what=&lt;act&gt;, deniability=&lt;plain|deniable|unmistakable&gt;,
/// aim=&lt;direct|incidental&gt;)</c> is written on the <b>Private</b> channel and names exactly the wife and the other man.
/// Private is the engine's point-to-point channel: <c>ViewBuilder.Perceives</c> lets a Private fact be perceived only by
/// the agents its args name, so the wife's and the other man's prompts carry the display and the husband's does not — he
/// is present in the scene, and blind to the act. That is the existing believed-presence/concealment machinery, not a new
/// one: the fact never enters his <c>PerceivedHistory</c> and no <c>seen</c> sighting writes the act into his belief. The
/// <c>cover</c>/<c>dyad.concealment</c> state is the physical half (the table, the angle, the dark at the edge of the
/// room), read as a precondition; the Private channel is the knowledge half.
/// </para>
/// <para>
/// <b>The state chain.</b> Deniability is not a phase or a counter: each act's precondition reads the earlier acts'
/// committed <c>displayed</c> facts. A <c>plain</c> act can be the first; a <c>deniable</c> act needs a plain display
/// first; an <c>unmistakable</c> act needs a deniable one. Every act also refuses to repeat its own <c>what</c>, so the
/// chain is monotone across the night. The facts are the whole record — no stage variable exists.
/// </para>
/// <para>
/// <b>The entry acts (2026-11-22 night).</b> The two <c>plain</c> acts are the family's ENTRY acts, and their whole gate is
/// state: the three are present and the pair co-located, the place is private enough or they are concealed, and SHE is in
/// the band that makes an exhibition plausible — <c>disposition.exhibitionism &gt;= 40</c> or
/// <c>affect.thrill &gt;= 45</c>. No prior <c>displayed</c> fact is read, so the first display can fire from a standing
/// start; every later act reads an earlier deniability fact (the chain above) and cannot precede it. The numbers exist
/// because the measured live night drew the same beats for every preset: without a her-side threshold an entry act is
/// equally eligible for a reserved wife and an exhibitionist, so the preset never showed. Genesis seeds
/// <c>affect.thrill</c> at 30, which is why the alternative floor is 45 rather than 30 — a 30 floor would let every preset
/// through on the opening beat and the gate would be decorative.
/// </para>
/// <para>
/// <b>The three knowledge variants (EXHIBITIONISM COMPLETE, 2026-11-23).</b> THEME-MODEL §2b names the combination that
/// changes an exhibition: a husband who is unaware, one who pretends not to know, and one who knows while she does not know
/// he knows. The original nine acts are all variant (i) — the Private <c>displayed</c> fact never reaches him. The slice
/// adds one act per case at the DENIABLE stage, so the plain entry acts remain the chain's only front door:
/// <c>display.unaware</c> (he is present and absorbed elsewhere, <c>attentiveness &lt;= 39</c>), <c>display.pretends</c>
/// (<c>hides-knows</c> present: he sees, gives no sign) and <c>display.knows-she-does-not</c> (<c>knows-she-does-not</c>
/// present: she performs for an audience of one she does not know is there, and the contract forbids telling her). The two
/// seeing variants write <c>watched</c> on the Covert channel with the husband as the beat's covert actor, so he is its
/// only perceiver; the unaware variant never writes it.
/// </para>
/// <para>
/// <b>Visual only.</b> Every act is a display aimed at one man; the effects carry no touch fact and the contract forbids
/// physical contact. The acts are promoted by <c>tendency.exhibitionism</c>'s +0.5 <c>theme:exhibitionism</c> weight
/// (the ordinary tag-sum bias), and they keep full interest inside an open scene while their theme is live because they
/// carry the family's <c>theme:</c> tag.
/// </para>
/// </summary>
public static class DisplayStoryletConverter
{
    internal const string FactTypeId = "displayed";

    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    /// <summary>The tag every display act carries, so the exhibitionism bundle promotes it.</summary>
    internal const string ExhibitionTag = "theme:exhibitionism";

    /// <summary>The tag that marks a focus act (not a theme stage entry).</summary>
    internal const string DisplayTag = "content:display";

    /// <summary>The deniability values, in the order the chain climbs.</summary>
    internal const string Plain = "plain";
    internal const string Deniable = "deniable";
    internal const string Unmistakable = "unmistakable";

    /// <summary>The aim values: shown to him on purpose, or a display he happens to be able to see.</summary>
    internal const string Direct = "direct";
    internal const string Incidental = "incidental";

    /// <summary>
    /// The entry acts' state band: an exhibition needs the place private enough (or the pair covered) AND her in a state
    /// that makes showing him plausible. <see cref="EntryExhibitionismFloor"/> is the preset-facing number (the
    /// exhibitionist / swinger / uninhibited presets seed 60-100); <see cref="EntryThrillFloor"/> is the slower path for a
    /// wife who was not authored exhibitionist — genesis seeds thrill at 30, so 45 is crossed only after the night has
    /// already thrilled her. Both numbers are reported in the decisions record with the preset ranges they select.
    /// </summary>
    internal const decimal EntryExhibitionismFloor = 40m;

    internal const decimal EntryThrillFloor = 45m;

    /// <summary>The cover/privacy floor every display act shares (state, not furniture).</summary>
    internal const decimal PrivacyFloor = 20m;

    internal const decimal ConcealmentFloor = 20m;

    /// <param name="ExtraGate">A knowledge/state term the act adds to the shared precondition. The three EXHIBITIONISM
    /// COMPLETE variants use it for the husband's side of the display: the unaware variant reads his inattention, the
    /// pretends variant reads <c>hides-knows</c>, and the knows-she-does-not variant reads the coupling fact.</param>
    /// <param name="HusbandSees">True for the variants where he DOES see the display and gives no sign. It changes the
    /// contract (he is watching, she must not learn it) and adds the <c>watched</c> fact on the Covert channel, with the
    /// beat's husband covert action as its perceiver.</param>
    /// <param name="Knowledge">The knowledge variant this act expresses, or null for the original display acts (which are
    /// all the "he is unaware" case: the Private <c>displayed</c> fact never reaches him).</param>
    internal sealed record DisplayActSpec(
        string Act,
        string Title,
        string Deniability,
        string Aim,
        string Description,
        string MustInclude,
        IReadOnlyList<string> ExtraThemeTags,
        string? ExtraGate = null,
        bool HusbandSees = false,
        string? Knowledge = null);

    /// <summary>
    /// The twelve acts: the nine chain acts plus the three knowledge variants (EXHIBITIONISM COMPLETE, 2026-11-23). The
    /// order is the chain's documentary order (plain entry, deniable middle, unmistakable top), not a selection order:
    /// eligibility is the committed facts, never the list position.
    /// </summary>
    internal static readonly IReadOnlyList<DisplayActSpec> All =
    [
        new("kneel", "She kneels where he can look", Plain, Direct,
            "She kneels near the other man, close enough to be looked at, and lets him look: a display she does not hide "
            + "and does not announce.",
            "She kneels near him, close enough to be looked at, and lets him look: the offer is the display, and no one "
            + "touches anyone.",
            []),
        new("reach-up", "Reaching up, her top lifts", Plain, Incidental,
            "She reaches up for something and her top lifts, baring her midriff and the underside of her breasts to the "
            + "other man while the husband is not looking.",
            "She reaches up for something and her top lifts, baring her midriff and the underside of her breasts; the "
            + "other man is the one who can see it, and the husband is not looking.",
            []),
        new("down-blouse", "The view down her blouse", Deniable, Incidental,
            "She leans and lets her blouse fall open so the other man can see down it: a display she can pass off as an "
            + "accident.",
            "She leans and her blouse falls open so the other man can see down it; she could call it an accident, and the "
            + "husband does not see it.",
            [ExhibitionTag, "theme:public-facade"]),
        new("bend", "She bends in front of him", Deniable, Incidental,
            "She bends at the waist in front of the other man, offering the line of her body and her ass: a display that "
            + "could be ordinary.",
            "She bends at the waist in front of him, offering the line of her body and her ass; it could be an ordinary "
            + "movement, and the husband's attention is elsewhere.",
            [ExhibitionTag, "theme:public-facade"]),
        new("upskirt", "A glimpse under her skirt", Deniable, Incidental,
            "She shifts and lets her skirt ride up so the other man can see between her legs: a glimpse she could deny.",
            "She shifts and her skirt rides up so the other man can see between her legs; it could have been the way she "
            + "sat, and the husband does not look.",
            [ExhibitionTag, "theme:public-facade"]),
        new("flash.ass", "She shows him her ass", Deniable, Direct,
            "She turns and lifts her dress or bends so the other man sees her bare ass: a deliberate display aimed at him.",
            "She turns and lifts her dress, or bends and lets it ride, so the other man sees her bare ass; it is aimed at "
            + "him and the husband does not see it.",
            [ExhibitionTag, "theme:public-facade"]),
        new("flash.tits", "She shows him her breasts", Unmistakable, Direct,
            "She opens or lifts her top and shows the other man her bare breasts: a deliberate flash held long enough for "
            + "him to see.",
            "She opens or lifts her top and shows him her bare breasts, holding it long enough for him to see; the husband "
            + "is turned away and does not see it.",
            [ExhibitionTag]),
        new("flash.pussy", "She shows him her pussy", Unmistakable, Direct,
            "She lifts her skirt or opens her legs so the other man can see her bare pussy: a deliberate, unmistakable "
            + "display held for him.",
            "She lifts her skirt or opens her legs so he can see her bare pussy, and holds it for him; it cannot be read "
            + "as anything else, and the husband does not see it.",
            [ExhibitionTag]),
        new("self-touch", "She touches herself for him", Unmistakable, Direct,
            "She touches herself where the other man can see — a hand between her legs or on her breast — unmistakably for "
            + "him.",
            "She touches herself where he can see, a hand between her legs or on her breast, unmistakably for him; no one "
            + "touches her, and the husband does not see it.",
            [ExhibitionTag]),

        // ── EXHIBITIONISM COMPLETE (2026-11-23, THEME-MODEL §2b): the three knowledge variants. ───────────────────────
        // They are DENIABLE acts, so the plain/deniable/unmistakable chain is unchanged: the first display is still the
        // plain entry (display.kneel / display.reach-up), and a knowledge variant is a later display the husband's state
        // changes the meaning of, never a replacement front door.

        // (i) Husband unaware: present, his attention elsewhere, the display concealed from him. This is the base
        // display's own case made explicit as a variational act — every original display act is also variant (i).
        new("unaware", "He does not see it", Deniable, Incidental,
            "She displays for the other man while the husband is present but absorbed elsewhere: his attention is on the "
            + "room, the phone or the conversation, and the display is concealed from him by the moment itself.",
            "She shows the other man something she would not show in front of her husband, and the husband is present but "
            + "looking at something else; the display stays hidden from him and is never announced.",
            [ExhibitionTag],
            ExtraGate: "agent(husband).disposition.attentiveness <= 39",
            HusbandSees: false,
            Knowledge: "unaware"),

        // (ii) He pretends not to know: he sees, and gives no sign. `hides-knows` is the pack's existing pretence fact.
        new("pretends", "He watches and gives no sign", Deniable, Direct,
            "She displays in the husband's sight, believing him unaware or not looking; he sees everything and his face "
            + "does not change. She never catches him watching.",
            "The husband sees the display and gives no sign at all: no reaction, no comment, no change in what he is "
            + "doing. She does not notice him looking, and neither of them acknowledges it.",
            [ExhibitionTag],
            ExtraGate: "exists(fact('hides-knows', {a: husband, b: wife}))",
            HusbandSees: true,
            Knowledge: "pretends"),

        // (iii) He knows and she does not know he knows: her display becomes a performance for an audience of one she
        // does not know is there. The contract forbids telling her, in any line.
        new("knows-she-does-not", "A performance for an audience she does not know", Deniable, Direct,
            "She displays as though she were unseen, or to the other man alone, while the husband watches from inside the "
            + "room and knows what she is; she does not know that he knows, so the display is given to an audience of one "
            + "she does not know is there.",
            "She performs the display for the room and for the other man, unaware that her husband is the audience: he "
            + "watches, he knows, and she never learns it in this beat. Every line is written from inside her ignorance.",
            [ExhibitionTag],
            ExtraGate: "exists(fact('knows-she-does-not', {a: husband, b: wife}))",
            HusbandSees: true,
            Knowledge: "knows-she-does-not"),
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(All.Count + 1)
        {
            FactType(),
        };

        foreach (var spec in All)
        {
            entries.Add(Act(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The <c>displayed</c> fact: one visual act, aimed at one man, with how deniable it is.</summary>
    private static ContentPackEntry FactType() =>
        new(
            CatalogKinds.FactType,
            FactTypeId,
            "Global",
            "A display for one man",
            "A visual display the wife makes for the other man: she shows him a part of her body or a deliberate view, "
            + "and the husband present in the same room does not perceive it. `a` is the wife, `b` the other man, `what` "
            + "the act, `deniability` one of plain / deniable / unmistakable, and `aim` direct or incidental.",
            MigrationCommon.Source(new SourceItem(
                "generated",
                "DISPLAY-ACTS (operator request 2026-11-21)",
                "the exhibitionism focus fact; written on the Private channel so only the wife and the other man perceive it")),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                    new FactArg("what", FactArgType.Text, true),
                    new FactArg("deniability", FactArgType.Text, true),
                    new FactArg("aim", FactArgType.Text, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: "Never extracted. The display acts write it on the Private channel: the wife and the other "
                    + "man perceive it, the husband present in the room does not.",
                PresenceEffect: null)));

    private static ContentPackEntry Act(DisplayActSpec spec)
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention(
                "agent(wife).disposition.exhibitionism >= 0",
                "agent(wife).disposition.exhibitionism"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
                // The husband RENDERS: his prompt is the measure of the blindness. The Private fact never enters his
                // PerceivedHistory, so his position is written from what he can actually see (the surface, not the act).
                new StoryletRole(Husband, "true", true, 2),
            ],
            Preconditions: Preconditions(spec),
            Interest:
                "clamp(6 + 14 * (agent(wife).disposition.exhibitionism / 100)"
                + " + 10 * (agent(other).affect.arousal / 100)"
                + " + 8 * (agent(other).need.attention / 100)"
                + " + 6 * (dyad(wife, other).concealment / 100), 0, 44)",
            Tags: Tags(spec),
            Checks: [],
            Effects: Effects(spec),
            Contract: new StoryletContract(
                [spec.MustInclude],
                MustNot(spec),
                "Stop when the display has been seen by him and has passed; nothing follows it in this beat.",
                // The husband's covert action is what makes `watched` his alone: the Covert channel's perceivers are the
                // beat's covert actors, so the wife never reads the fact in her prompt and the prose cannot tell her.
                spec.HusbandSees
                    ? [new CovertAction("watch", Husband, "He watches the display without giving a sign.", [])]
                    : []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 2, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            "display." + spec.Act,
            "Global",
            "Display: " + spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "DISPLAY-ACTS (operator request 2026-11-21)",
                "exhibitionism focus act " + spec.Act)),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// The state chain and the physical precondition, in one expression:
    /// present/together with the target, the husband present (the blindness is the Private channel), a private or
    /// covered place, the earlier deniability fact this act requires, and no repeat of this act.
    /// </summary>
    private static string Preconditions(DisplayActSpec spec)
    {
        var preconditions = "present(wife) and present(other) and together(wife, other) and present(husband)"
            + $" and (location(wife).privacy >= {(int)PrivacyFloor} or dyad(wife, other).concealment >= {(int)ConcealmentFloor})";

        var required = spec.Deniability switch
        {
            Deniable => Plain,
            Unmistakable => Deniable,
            _ => null,
        };
        if (required is not null)
        {
            // The chain is the committed facts, never a phase or a stage index: a deniable act needs a plain display
            // first, an unmistakable act needs a deniable one.
            preconditions += $" and count(fact('{FactTypeId}', {{a: wife, b: other, deniability: '{required}'}})) >= 1";
        }
        else
        {
            // ENTRY ACTS (2026-11-22 night): the first display reads NO displayed fact, only her state — the two plain
            // acts are the chain's entry and must be reachable from a standing start. Without this term every preset is
            // equally eligible and the measured night played the same beats whatever the character presets.
            preconditions += $" and (agent(wife).disposition.exhibitionism >= {(int)EntryExhibitionismFloor}"
                + $" or agent(wife).affect.thrill >= {(int)EntryThrillFloor})";
        }

        if (spec.ExtraGate is not null)
        {
            // The knowledge variant's husband-side gate. It is a state read like the rest: his inattention for (i), the
            // pretence fact for (ii), the coupling fact for (iii).
            preconditions += " and " + spec.ExtraGate;
        }

        // One showing of each act per session: the chain climbs instead of repeating the same display.
        preconditions += $" and not exists(fact('{FactTypeId}', {{a: wife, b: other, what: '{spec.Act}'}}))";
        return preconditions;
    }

    /// <summary>
    /// The act's effects: the Private <c>displayed</c> fact (the wife and the other man perceive it; the husband does
    /// not), her thrill and arousal, his arousal — plus, for the two variants where he SEES, the <c>watched</c> fact on
    /// the Covert channel. `watched` is written only when he saw unseen, which is exactly the two <see cref="DisplayActSpec.HusbandSees"/>
    /// variants; the unaware variant never writes it.
    /// </summary>
    private static IReadOnlyList<string> Effects(DisplayActSpec spec)
    {
        var capacity = 4;
        if (spec.HusbandSees)
        {
            capacity = 5;
        }

        var effects = new List<string>(capacity)
        {
            $"fact('{FactTypeId}', {{a: wife, b: other, what: '{spec.Act}', deniability: '{spec.Deniability}', "
            + $"aim: '{spec.Aim}'}}, channel: 'Private')",
            "add(agent(wife).affect.thrill, 3)",
            "add(agent(wife).affect.arousal, 1)",
            "add(agent(other).affect.arousal, 2)",
        };

        if (spec.HusbandSees)
        {
            effects.Add("fact('watched', {a: husband, b: wife}, channel: 'Covert')");
        }

        return effects;
    }

    /// <summary>
    /// The contract's must-not list. The unaware case forbids the husband seeing the display; the two seeing variants
    /// invert it — he DOES see, so the prohibition moves to any sign from him, and the knows-she-does-not variant also
    /// forbids every line that would tell her he is watching or that he knows.
    /// </summary>
    private static IReadOnlyList<string> MustNot(DisplayActSpec spec)
    {
        var mustNot = new List<string>
        {
            "physical contact between her and the other man",
        };

        if (!spec.HusbandSees)
        {
            mustNot.Add("the husband seeing the display");
        }
        else
        {
            mustNot.Add("the husband giving any sign that he saw");
            mustNot.Add("the wife catching him watching");
        }

        if (string.Equals(spec.Knowledge, "knows-she-does-not", StringComparison.Ordinal))
        {
            mustNot.Add("any line that tells her he is watching or that he knows");
            mustNot.Add("her behaving as though she knows she has an audience");
        }

        mustNot.Add("the display acknowledged out loud between them");
        mustNot.Add("public nudity");
        mustNot.Add("a stranger watching");
        return mustNot;
    }

    /// <summary>True for the chain's entry act: a plain display reads no earlier <c>displayed</c> fact.</summary>
    internal static bool IsEntry(DisplayActSpec spec) => string.Equals(spec.Deniability, Plain, StringComparison.Ordinal);

    private static IReadOnlyList<string> Tags(DisplayActSpec spec)
    {
        var tags = new List<string> { ExhibitionTag, DisplayTag, "agenda:attention-seeking" };
        foreach (var tag in spec.ExtraThemeTags)
        {
            if (!tag.Equals(ExhibitionTag, StringComparison.Ordinal) && !tags.Contains(tag, StringComparer.Ordinal))
            {
                tags.Add(tag);
            }
        }

        tags.Sort(StringComparer.Ordinal);
        return tags;
    }
}
