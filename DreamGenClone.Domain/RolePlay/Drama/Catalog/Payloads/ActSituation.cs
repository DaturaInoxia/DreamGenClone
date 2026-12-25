using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// D-142 (spec v2 §1, operator choice (a), 2026-11-29): the four kinds of scene a physical act can happen in. They are
/// exhaustive and ordered (spec §2): a scene is <see cref="Brief"/> when the pair slipped away or hold a cover,
/// <see cref="Private"/> when the place is private and nobody else is there, <see cref="Facade"/> when the husband is in
/// the scene, and <see cref="Open"/> for everything else — the complement, so no beat can ever be unclassified.
/// </summary>
public enum ActSituationKind
{
    /// <summary>
    /// The husband is present in the room (D-142). The encounter's exposure frame and the room's cover decide whether
    /// he can see the contact; D-534: a covered pair is hidden from him (in the room, not watching).
    /// </summary>
    Facade,

    /// <summary>The pair have slipped away or are under a cover: a short window, one or two acts, then the return.</summary>
    Brief,

    /// <summary>A private place with nobody else in it: the encounter can climb to its own depth.</summary>
    Private,

    /// <summary>A public place, no cover, no slip-away, no husband: contact only, and it never finishes.</summary>
    Open,
}

/// <summary>
/// D-142 (spec v2 §1/§2/§7): the <c>ActSituation</c> content kind — the scene-kind table, as pack data. One entry per
/// <see cref="ActSituationKind"/> (<c>actsituation.facade</c>, <c>actsituation.brief</c>, <c>actsituation.private</c>,
/// <c>actsituation.open</c>), so the budget a brief scene is allowed is authored once and every scenario reads the same
/// table. It is the operator's choice (a) of 2026-11-29: a NEW kind, beside the existing <c>PacingBudget</c> table,
/// which is left exactly as it was.
/// <para>
/// <b>What each field means.</b> <see cref="ActBudget"/> is the number of act beats this kind of scene allows before the
/// matching finish is PROMOTED (spec §4/§5): it is a promotion, never a gate — it cannot make an ineligible finish
/// eligible — and <c>0</c> means the kind never promotes a finish at all. <see cref="FinishAllowed"/> says whether a
/// finish may be promoted in this kind at all; a kind that allows none must carry a budget of zero, because a finish's
/// own precondition needs the matching act's rung and only an act writes one. <see cref="PrivacyFloor"/> is the
/// <c>location(agent).privacy</c> this kind of scene needs; it is read by the <see cref="Private"/> derivation only.
/// </para>
/// <para>
/// <b>Why required properties.</b> A missing field would otherwise deserialize to <c>0</c> / <c>false</c> and silently
/// mean "no acts, no finish, anywhere" — the class of default this repository forbids for gate inputs. Every field
/// therefore carries <see cref="JsonRequiredAttribute"/>, so a payload that omits one fails at load, naming the file.
/// </para>
/// </summary>
public sealed record ActSituation(
    [property: JsonRequired] ActSituationKind Kind,
    [property: JsonRequired] int ActBudget,
    [property: JsonRequired] bool FinishAllowed,
    [property: JsonRequired] int PrivacyFloor)
{
    /// <summary>
    /// The pack entry id of one kind (<c>actsituation.brief</c>). The validator binds an entry's id to its
    /// <see cref="Kind"/>, so the table cannot be read by the wrong name.
    /// </summary>
    public static string EntryIdOf(ActSituationKind kind)
        => "actsituation." + kind.ToString().ToLowerInvariant();
}
