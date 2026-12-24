# Requirements — Leg 3: Audio & Speech Production

**Source:** operator requirements, stated 2026-12-22: *"same concepts for audio and video — all required data
for generating audio and video will already be made available for the studio that renders these assets."*
These are **goals the product must meet**, not implementation tasks. Requirement text is the authority;
linked files are **reference material only**.

---

## REQ-A1 — Engine emits all audio-render data per beat

The narrative engine (REQ-N15, `../01-NARRATIVE/REQUIREMENTS.md`) makes **all data required to generate audio for
each beat available** to the Production Studio — speech/dialogue records, speaker identities and speech modes,
timing, and scene context — so the studio can render audio assets without re-deriving anything from prose.
Per the operator's "same concepts" statement, the hands-off posture of REQ-I1 (minimal user involvement in
generation) applies to audio rendering as well `[operator-stated 2026-12-22; confirm at design time]`.

Reference material:
- REQ-N15 (`../01-NARRATIVE/REQUIREMENTS.md`) — the emission obligation, stated once for all three media legs.
- `[code]` the speaker-data substrate that already exists: `Director/SpeechMode.cs`, `SpeechBands.cs`,
  `SpeechAdorationRules.cs`, `SpeechHusbandReferenceRules.cs` (D-437/D-512/D-525 speech system) and
  `Catalog/Payloads/SpeechProfile.cs` — per-speaker speech data is produced by the engine today.
- `../B-100-progressive-scene-beat-pipeline/beat-production-audio-video-path-plans.md` — the only audio-path
  design found (path plans inside B-100).
- `DIGEST.md` — leg digest: no audio engine exists (`[code]` re-checked 2026-12-22).

Gaps: no audio engine/epic exists (see `DIGEST.md`, D-RM-3); the emission contract for audio fields is
undesigned; the legacy-era audio debug traces are not a design source.

---

## Coverage snapshot (for the roadmap, not a verdict)

| Req | Existing backing | Status signal |
|---|---|---|
| A1 | emission obligation stated (N15); speech data exists in code | no audio engine, no emission contract, no epic |