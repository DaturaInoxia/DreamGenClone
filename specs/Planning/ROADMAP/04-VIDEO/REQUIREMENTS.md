# Requirements — Leg 4: Video Production

**Source:** operator requirements, stated 2026-12-22: *"same concepts for audio and video — all required data
for generating audio and video will already be made available for the studio that renders these assets."*
These are **goals the product must meet**, not implementation tasks. Requirement text is the authority;
linked files are **reference material only**.

---

## REQ-V1 — Engine emits all video-render data per beat

The narrative engine (REQ-N15, `../01-NARRATIVE/REQUIREMENTS.md`) makes **all data required to generate video for
each beat available** to the Production Studio — beat/moments, participants, locations, time-of-day, and the
approved image/keyframe references — so the studio can render video assets without re-deriving anything from
prose. Per the operator's "same concepts" statement, the hands-off posture of REQ-I1 applies to video
rendering as well `[operator-stated 2026-12-22; confirm at design time]`.

Reference material:
- REQ-N15 (`../01-NARRATIVE/REQUIREMENTS.md`) — the emission obligation covering image, sound, and video.
- `../B-113-scene-video-production/plan.md` — video-over-rendered-keyframes design (I2V/FLF2V on keyframes
  implies the image leg's output is a video input; the emission contract must carry it).
- `../B-152-scene-video-composer/SCOPING.md` — settled component scoping (2026-10-06 walkthrough).
- `[code]` partial video presence: `VideoStudio.razor`, `MiniMaxH3SceneVideoPromptCompiler.cs`,
  `Domain/RolePlay/SceneVideoCompilation.cs` (see `DIGEST.md` for the verified state note).

Gaps: the emission contract for video fields is undesigned; the image→video handoff (which renders are
keyframe-eligible) has no design found; B-113/B-150/B-152 target different mechanisms and no execution epic
owns the choice (flagged in `DIGEST.md`).

---

## Coverage snapshot (for the roadmap, not a verdict)

| Req | Existing backing | Status signal |
|---|---|---|
| V1 | emission obligation stated (N15); video compiler + studio page exist in code | no emission contract; mechanism choice open; no execution epic |