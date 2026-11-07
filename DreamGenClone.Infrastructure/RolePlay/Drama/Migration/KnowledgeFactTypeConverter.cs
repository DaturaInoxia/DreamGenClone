using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-6 (G): the fact types CONTENT-S2 section 3.2 lists beside the 49 legacy events — the knowledge set (Disclosure and
/// Perception), the presence set (Presence), the intimacy ladder fact, and the party texture facts. The knowledge facts
/// carry a <c>believe(...)</c> influence so a perceiver forms a belief; without one a perceived fact stays a fact.
/// </summary>
public static class KnowledgeFactTypeConverter
{
    private sealed record FactSpec(
        string FactTypeId,
        FactCategory Category,
        OutcomeClass? OutcomeClass,
        string Description,
        IReadOnlyList<FactArg> Args,
        IReadOnlyList<FactInfluence> Influence,
        IReadOnlyList<string> Effects);

    private static readonly IReadOnlyList<FactSpec> Specs =
    [
        Disclosure("told", "A character discloses something that changes what the other knows: the affair, a betrayal, or a secret. Not ordinary conversation."),
        Disclosure("asked", "A character demands or presses for something that matters: the truth, an explanation, a promise. Not small talk."),
        Disclosure("lied", "A character tells a lie about something that matters: the affair, where they were, who they were with. Not a social fib or a joke."),
        Disclosure("confessed", "A character admits the affair, a betrayal, or what they did. Nothing smaller counts here."),
        Disclosure("feigns-innocence", "One character pretends not to know."),
        Perception("noticed", "A character perceives a sign that something is wrong or hidden: a mark, a lie slipping, a mood that does not fit. Not an ordinary glance."),
        Perception("suspected", "One character forms a suspicion about another."),
        Perception("discovered", "One character discovers what happened."),
        Perception("hides-knows", "A character knows and hides that they know."),
        Perception("alibi-believed", "An alibi is believed."),
        Perception("alibi-doubted", "An alibi is doubted."),
        Perception("evidence-found", "Physical or documentary evidence is found."),
        Presence("arrived", "A character changes location: enters or leaves a place. A door closing, or a room being described, is not an arrival."),
        Presence("left", "A character leaves somewhere."),
        Presence("moved", "A character moves to another location."),
        new("intimacy-step", FactCategory.LoadBearing, OutcomeClass.Crossing,
            "One coded step of the pair escalation ladder (codes 1a..8g).",
            [Agent("a"), Agent("b"), new FactArg("code", FactArgType.Text, true)],
            [],
            []),
        Texture("drink-taken", "A character has had another drink.", "add(agent(a).affect.intoxication, 15)"),
        Texture("game-played", "A party game was played.", "add(agent(a).need.attention, 5)"),
        Texture("danced", "A character danced.", "add(agent(a).affect.arousal, 5)"),
        Texture("stepped-out", "A character stepped outside for air.", "add(agent(a).affect.tension, -5)"),
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Entry(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Entry(FactSpec spec)
    {
        var payload = new FactType(
            spec.Category,
            spec.OutcomeClass,
            spec.Args,
            spec.Effects,
            spec.Influence,
            MilestoneCandidate: spec.Category == FactCategory.LoadBearing,
            ExtractionHint: spec.Description);

        return new ContentPackEntry(
            CatalogKinds.FactType,
            spec.FactTypeId,
            "Global",
            spec.FactTypeId,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.2 " + spec.FactTypeId)),
            MigrationCommon.Serialize(payload));
    }

    private static FactArg Agent(string name) => new(name, FactArgType.Agent, true);

    /// <summary>
    private static FactSpec Disclosure(string id, string description) => new(
        id,
        FactCategory.LoadBearing,
        OutcomeClass.Disclosure,
        description,
        [Agent("a"), Agent("b")],
        [new FactInfluence("b", [Believe(id)])],
        []);

    private static FactSpec Perception(string id, string description) => new(
        id,
        FactCategory.LoadBearing,
        OutcomeClass.Perception,
        description,
        [Agent("a"), Agent("b")],
        [new FactInfluence("a", [Believe(id)])],
        []);

    private static FactSpec Presence(string id, string description) => new(
        id,
        FactCategory.LoadBearing,
        OutcomeClass.Presence,
        description,
        [Agent("a"), new FactArg("loc", FactArgType.Location, false)],
        [],
        []);

    private static FactSpec Texture(string id, string description, string effect) => new(
        id,
        FactCategory.Texture,
        OutcomeClass.Crossing,
        description,
        [Agent("a")],
        [],
        [effect]);

    private static string Believe(string factTypeId)
        => $"believe(perceiver, fact('{factTypeId}', {{a: a, b: b}}), value: true, confidence: 0.7, level: 2, pretence: '')";
}
