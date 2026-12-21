using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-6 (G): the tag vocabularies the catalog refers to. B-193 DESIGN-SPEC section 3.1 names the attraction tags;
/// section 10 names the agenda tags. Both lists are pure, so the converter is deterministic.
/// </summary>
public static class VocabularyConverter
{
    internal const string AttractionTagsId = "attraction-tags";
    internal const string AgendaTagsId = "agenda-tags";
    internal const string TraitTagsId = "trait-tags";
    internal const string SexualTagsId = "sexual-tags";
    internal const string LeakLexiconId = "leak-lexicon";
    internal const string ArcDirectionLexiconId = "arc-direction-lexicon";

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
            Vocabulary(AttractionTagsId, "Attraction tags", "What draws a character to someone (B-193 section 3.1).",
                [
                    ("confidence", "Confidence", "At ease in their own skin and unafraid to be seen."),
                    ("humor", "Humor", "Quick, warm, and genuinely funny."),
                    ("kindness", "Kindness", "Attentive to other people without being asked."),
                    ("power", "Power", "Commands a room; access and authority follow them."),
                    ("youth", "Youth", "Energy and openness rather than years."),
                    ("experience", "Experience", "Knows what they are doing and is unhurried about it."),
                    ("vulnerability", "Vulnerability", "Shows the parts of themselves that are not guarded."),
                    ("persistence", "Persistence", "Keeps gently showing up without overriding a no."),
                ]),
            Vocabulary(AgendaTagsId, "Agenda tags", "The ordinary-life and transgression agendas of B-193 section 10.",
                [
                    ("socialize", "Socialize", "Talk, mingle, and enjoy the company of the room."),
                    ("couple-time", "Couple time", "Steal a private moment with their partner."),
                    ("keep-distance", "Keep distance", "Stay away from the temptation."),
                    ("look-after-self", "Look after self", "Get air, get a drink, or go to bed."),
                    ("attention-seeking", "Attention seeking", "Be noticed and admired."),
                    ("conceal", "Conceal", "Keep something out of sight."),
                    ("confess", "Confess", "Tell the truth about what has happened."),
                    ("games", "Games", "Run or join the party games."),
                    ("drink", "Drink", "Have another drink."),
                    ("watchful", "Watchful", "Watch for signs of betrayal."),
                    ("confront", "Confront", "Challenge what they suspect."),
                    ("encourage", "Encourage", "Sanction and encourage an arrangement."),
                    ("befriend", "Befriend", "Build a real friendship."),
                    ("pursue", "Pursue", "Create an opening and push for it."),
                    ("opportunity", "Opportunity", "Take the opening the world just offered."),
                    ("brag", "Brag", "Let a secret slip to a background guest."),
                    ("more-time", "More time", "Ask to meet again, linger, text."),
                    ("claim", "Claim", "Press for exclusivity and provoke the husband."),
                    ("back-off", "Back off", "Keep distance and apologise."),
                    ("host", "Host", "Run the party and look after the guests."),
                    ("gossip", "Gossip", "Pass along what they noticed."),
                    ("retire", "Retire", "Leave the party for the night."),
                ]),
            Vocabulary(SexualTagsId, "Sexual tags", "The acts and textures the desire and fantasy pools are drawn from.",
                [
                    ("kissing", "Kissing", "Mouth on mouth, slow and unhurried."),
                    ("touching", "Touching", "Hands on skin, no hurry to go further."),
                    ("undressing", "Undressing", "Taking clothes off, theirs or yours."),
                    ("oral", "Oral", "Mouth on the body."),
                    ("intercourse", "Intercourse", "Being joined."),
                    ("teasing", "Teasing", "Stopping short, making them wait."),
                    ("praise", "Praise", "Being told how good they are."),
                    ("power-exchange", "Power exchange", "One of them deciding what happens."),
                    ("watching", "Watching", "Seeing it happen to someone else."),
                    ("being-watched", "Being watched", "Knowing eyes are on them."),
                ]),
            Vocabulary(TraitTagsId, "Trait tags", "What others see in a personality preset (B-193 section 4).",
                [
                    ("kindness", "Kindness", "Warm and considerate."),
                    ("steadiness", "Steadiness", "Calm and reliable."),
                    ("reserve", "Reserve", "Guarded and quiet."),
                    ("propriety", "Propriety", "Careful about what is proper."),
                    ("curiosity", "Curiosity", "Wonders what else there is."),
                    ("playfulness", "Playfulness", "Light and playful."),
                    ("passivity", "Passivity", "Carried along rather than leading."),
                    ("ease", "Ease", "Comfortable and unhurried."),
                    ("confidence", "Confidence", "Self-assured."),
                    ("humor", "Humor", "Funny and quick."),
                    ("control", "Control", "Wants to direct the situation."),
                    ("poise", "Poise", "Composed under pressure."),
                    ("boldness", "Boldness", "Acts first and worries later."),
                    ("sensuality", "Sensuality", "At home in the body and its wants."),
                    ("earnestness", "Earnestness", "Sincere and serious."),
                    ("faith", "Faith", "Anchored in what they believe is right."),
                ]),
            Vocabulary(ArcDirectionLexiconId, "Arc direction lexicon",
                "Director phrases for where a scene is headed. Multi-word on purpose: V-006 forbids any of these in a "
                + "storylet contract, and single words collide with ordinary prose (CONTENT-S2 section 3.16).",
                [
                    ("moving toward the crossing", "Moving toward the crossing", "The pair is advancing."),
                    ("pulling away from the moment", "Pulling away", "Backing off, cooling, or refusing."),
                    ("holding the moment", "Holding", "Neither advancing nor retreating."),
                    ("interrupting the scene", "Interrupting", "Something outside the pair breaks the moment."),
                    ("opening into the reveal", "Opening into the reveal", "Something hidden is about to be said."),
                    ("closing over the secret", "Closing over the secret", "Something hidden is kept hidden."),
                ]),
            Vocabulary(LeakLexiconId, "Leak lexicon",
                "The phrases that signal information escaping its intended holder (CONTENT-S2 section 3.16).",
                [
                    ("overheard", "Overheard", "Someone hears what they were not meant to."),
                    ("glimpsed", "Glimpsed", "Someone sees a fragment of what happened."),
                    ("told", "Told", "Someone is told, on purpose."),
                    ("confessed", "Confessed", "Someone admits it themselves."),
                    ("evidenced", "Evidenced", "A thing left behind gives it away."),
                    ("rumored", "Rumored", "It reaches someone as gossip."),
                ]),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Vocabulary(
        string listId,
        string title,
        string description,
        IReadOnlyList<(string Key, string Label, string Description)> entries)
    {
        var payload = new Vocabulary(
            listId,
            entries.Select(entry => new VocabularyEntry(entry.Key, entry.Label, entry.Description)).ToList());

        return new ContentPackEntry(
            CatalogKinds.Vocabulary,
            listId,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem("generated", "B-193-DESIGN-SPEC.md", listId)),
            MigrationCommon.Serialize(payload));
    }
}
