# Requirements — Cross-cutting: Platform & Tooling

**Source:** operator requirements, stated 2026-12-22. These are **goals the product must meet**, not
implementation tasks. Requirement text is the authority; linked files are **reference material only**.

---

## REQ-X1 — Pluggable, swappable components for all things (tools WILL change)

All tooling in the system is **pluggable and swappable — for all things**. Implementation may target
specific tools for today — e.g. **Qwen Image 2.1** for image generation and **MiniMax H3** for video — but
the overall system must always allow **new tools to be added**, because **these tools WILL change over
time** (a little or a lot). No leg's design may hard-wire a tool such that replacing it requires surgery
elsewhere.

This is a standing architectural constraint on every leg (narrative models, image, audio, video, AVN
playback), not a one-off: when a tool is swapped, the rest of the system must not need redesign.

Reference material (the existing pluggability substrate — this requirement generalizes patterns already
in the codebase `[code]`):
- Image: `ImageGenerationClientDispatcher` (protocol-keyed client switching), `ModelResolutionService`
  (function-defaults → model → provider resolution), `ISceneImagePromptCompilerRegistry`
  (`Resolve(family, dialect)` — one compiler per pair), Model Manager (models/providers as data).
- Video: `MiniMaxH3SceneVideoPromptCompiler.cs` + `SceneVideoCompilation.cs` — today's H3-targeted path;
  per this requirement it is an instance of a swappable slot, not the slot itself.
- Provider-agnostic contracts already enforced repo-wide: no-negative-prompt compilers, capability
  qualifications per model (`CapabilityQualificationsJson`), per-model ceilings (no shared defaults).
- The single-decision-path rule (`.github/instructions/roleplay-engine-no-fallback.instructions.md` and
  the PersonalImageComposer architecture doc) already forbids duplicated resolution logic — REQ-X1 rides
  on that: one resolution seam per concern, many interchangeable implementations behind it.

**Operator-stated current targets (reference, not constraints):** Qwen Image 2.1 (image generation),
MiniMax H3 (video). Audio target: none stated yet (leg 3 has no engine — see `03-AUDIO/REQUIREMENTS.md`);
the operator naming a tool for audio would be recorded here.

Gap: no doc states the swap-in-a-new-tool procedure or lists which seams are the sanctioned extension
points; a design item should name the allowed seams (compiler registry, client dispatcher, model resolver,
playback adapter) so "pluggable" stays one mechanism, not every mechanism.

---

## Coverage snapshot (for the roadmap, not a verdict)

| Req | Existing backing | Status signal |
|---|---|---|
| X1 | strong — the registry/dispatcher/resolver pattern already implements it for images and models | audio/video/AVN seams undesigned; swap procedure + sanctioned seam list undesigned |