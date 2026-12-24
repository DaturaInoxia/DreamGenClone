# Leg 3 — Audio & Speech

**State:** thinnest leg — design-only, no epic. **This is the leg that most needs a new backlog item.**

## Starting-point docs (scattered → gathered)

| Doc | Role | State |
|---|---|---|
| `../B-100-progressive-scene-beat-pipeline/beat-production-audio-video-path-plans.md` | the only audio-path planning doc found in the sweep; path plans inside B-100 | design-only |
| `../multimodal-production-program-roadmap.md` §Verified Current State | row: "Speech, sound, music, video, lip-sync execution — **Evidence-backed design only**. Provider adapters, execution jobs, candidate stores, approval flows … need separate epics." [doc 2026-09-05] | gap statement |
| Narrative-side speech machinery (exists in code, usable as input contract) | `SpeechBands.cs`, `SpeechMode.cs`, `SpeechAdorationRules.cs` in `DreamGenClone.Domain/RolePlay/Drama/Director/`; D-527 handoff 08 proposes multi-speaker budget work [code] | exists for text; no TTS/VO consumer |

## Current state (evidence)

- No audio epic, no planning folder, no implemented TTS/VO/soundtrack path found in the Planning sweep.
  [doc] The old roadmap explicitly leaves this to "separate epics" that were never created.
- [code] re-checked 2026-12-22 (TTS/voiceover/soundtrack/audio-cue sweep across all app projects): **no audio
  engine exists**. Historical trace only: `specs/001-final-writing-instruction/debug/` contains audio-adjacent
  entries from the legacy beat-production era (e.g. `041-beat-production-audio-ownership-and-pass-progress.md`,
  `084-beat-production-spoken-speaker-profile-key.md`) — that pipeline was legacy and is not the Drama-era
  audio path.

## Gaps / next actions

1. **D-RM-3:** create a new backlog epic (next free B-number) for audio/speech, or fold into B-100's
   beat-production path plans — operator decision.
2. Design phase must define: input contract from leg 1 (beat/dialogue/speech-mode records), provider choice
   (local vs hosted TTS), storage/versioning of audio candidates (mirror the image asset model — one surface,
   blueprint-as-data), and the lip-sync dependency the old roadmap names.
3. Sequencing note (README §Cross-leg 4): do not start production work before leg 1's beat semantics are stable.