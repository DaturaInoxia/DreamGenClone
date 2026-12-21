using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// HUSBAND-KNOWLEDGE (2026-11-23, THEME-MODEL §2b "Facts the engine needs"): the three new fact types of the husband's
/// side of a theme. They are the state the acceptance ladder moves through and the variants of the exhibitionism display
/// read.
/// <para>
/// <b>The three facts.</b>
/// <list type="bullet">
/// <item><c>watched{a: husband, b: wife}</c> — he saw, unseen by her. Written by the display variants that are about his
/// hidden looking (<c>display.pretends</c>, <c>display.knows-she-does-not</c>) on the <b>Covert</b> channel: the beat
/// declares the husband's covert action, so he is the one perceiver and she is not. It is LoadBearing and Observable
/// (he watched; the concealment is the channel) and its only real consumer outside the writing act is the acceptance
/// ladder, which reads it as a near miss.</item>
/// <item><c>knows-she-does-not{a: husband, b: wife}</c> — the coupling: he knows, she does not know he knows. Written by
/// the acceptance pass when he reaches knows-shocked without active concealment and she has not been told. Channel
/// Backstory: no character perceives it in prose (the wife must never be told), the ENGINE reads it as the gate of
/// <c>display.knows-she-does-not</c>.</item>
/// <item><c>accepted{a: husband, b: wife}</c> — the tolerance step: he has accepted it. Written by the acceptance pass when
/// the ladder crosses into accepts. Channel Backstory; its consumer is the facilitator act
/// <c>facilitate.arrange-to-watch</c>, which it opens as an alternative to his voyeurism floor.</item>
/// </list>
/// </para>
/// <para>
/// <b>Channels and perception, exactly.</b> A fact's channel is a property of the written fact, not of this payload. The
/// descriptions and extraction hints state each one: Covert for <c>watched</c> (the husband alone perceives it through the
/// beat's covert action), Backstory for the two engine bookkeeping facts (nobody perceives them, which is the point: a
/// prompt that told her would break the variant).
/// </para>
/// </summary>
public static class HusbandKnowledgeFactTypeConverter
{
    internal const string WatchedId = "watched";
    internal const string KnowsSheDoesNotId = "knows-she-does-not";
    internal const string AcceptedId = "accepted";

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>
        {
            Entry(
                WatchedId,
                "He watched, unseen",
                "The husband sees his wife's intimate or exposing act without her knowing he saw: a is the husband, b the "
                + "wife. Written on the Covert channel by the display variants that stage his hidden looking, so only he "
                + "perceives it; the acceptance ladder reads it as a near miss and moves him up one step. Not him looking at "
                + "her openly, and not a display she meant for him.",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Observable,
                    OutcomeClass.Perception,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                    ],
                    Effects: [],
                    Influence:
                    [
                        new FactInfluence("a", [Believe("watched", "he watched without being seen")]),
                    ],
                    MilestoneCandidate: true,
                    ExtractionHint:
                        "The husband sees something intimate or exposing his wife does without her knowing he saw (a is "
                        + "the husband, b the wife). Covert: only he perceives it. Not him looking at her openly, not a "
                        + "display aimed at him, and not a display she knows he watched.",
                    PresenceEffect: null),
                new SourceItem("generated", "THEME-MODEL.md", "section 2b facts: watched")),

            Entry(
                KnowsSheDoesNotId,
                "He knows, she does not know he knows",
                "The knowledge coupling: a is the husband, b the wife. He has learned enough (the acceptance ladder reached "
                + "knows-shocked) and she has no way to know that he knows. Written by the acceptance pass on the Backstory "
                + "channel — no character perceives it, and the prose must not tell her — and read as the gate of the "
                + "exhibitionism variant display.knows-she-does-not, where her display becomes a performance for an audience "
                + "of one she does not know is there.",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Interpretive,
                    OutcomeClass.Perception,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: false,
                    ExtractionHint:
                        "Never extracted. The engine writes it when the acceptance ladder reaches knows-shocked and the wife "
                        + "has not been told: he knows, she does not know he knows. No character perceives the fact itself.",
                    PresenceEffect: null),
                new SourceItem("generated", "THEME-MODEL.md", "section 2b facts: knows-she-does-not")),

            Entry(
                AcceptedId,
                "He has accepted it",
                "The tolerance step: a is the husband, b the wife. He has moved past shock and tolerated what he knows; the "
                + "acceptance ladder writes it once, when it crosses into accepts. Written on the Backstory channel (nobody "
                + "perceives it in prose) and read by facilitate.arrange-to-watch, which opens on it as an alternative to "
                + "his voyeurism floor — the man who has accepted it is one who can arrange to watch. STAG COMPLETE "
                + "(2026-11-23): the stag family's proposal act (stag.ask-her) writes it too, because a husband who proposes "
                + "the arrangement has plainly accepted what he knows; the three stag acts after the proposal gate on it, "
                + "so the arrangement is disclosed AND recorded. STAG START FIX (2026-11-24): the family's START "
                + "(stag.propose, before any intimacy) writes it as well, so the night can begin from his proposal rather "
                + "than only from a reaction to what has already happened.",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Interpretive,
                    OutcomeClass.Perception,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: false,
                    ExtractionHint:
                        "Never extracted. The engine writes it once, when the acceptance ladder crosses into accepts; the "
                        + "stag family's START (stag.propose) and its proposal (stag.ask-her) also write it on the Backstory "
                        + "channel, because proposing the open arrangement is accepting what he knows. It records that he has "
                        + "tolerated what he knows, not that he likes it.",
                    PresenceEffect: null),
                new SourceItem("generated", "THEME-MODEL.md", "section 2b facts: accepted")),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Entry(
        string entryId,
        string title,
        string description,
        FactType payload,
        SourceItem source)
        => new(
            CatalogKinds.FactType,
            entryId,
            "Global",
            title,
            description,
            MigrationCommon.Source(source),
            MigrationCommon.Serialize(payload));

    private static string Believe(string factTypeId, string pretence)
        => $"believe(perceiver, fact('{factTypeId}', {{a: a, b: b}}), value: true, confidence: 0.7, level: 2, "
            + $"pretence: '{pretence}')";
}
