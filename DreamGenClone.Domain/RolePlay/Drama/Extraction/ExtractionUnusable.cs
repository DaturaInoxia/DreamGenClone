namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// ARCHITECTURE-V2 section 14 (amended 2026-11-10): the extraction answered with something the parser could not read,
/// and its one repair produced another unreadable answer. The step treats the miss as SILENCE - no facts - rather than a
/// contradiction, so it commits with any planned <c>lands</c> outcome withheld; this record is journaled on the step so
/// the operator can see that the miss was an unreadable model answer rather than the prose failing to show the beat.
/// <para>
/// <see cref="Code"/> is the journaled reason code. It is deliberately NOT <c>DRAMA-EXT-001</c> (the
/// extraction-versus-verifier contradiction, which still rejects the step): a distinct code lets the operator tell an
/// unreadable answer from a genuine contradiction at a glance.
/// </para>
/// </summary>
public sealed record ExtractionUnusable(string Code, string Reason);
