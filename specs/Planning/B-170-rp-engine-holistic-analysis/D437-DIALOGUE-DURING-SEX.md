# D-437 — actors' spoken dialogue during sex scenes

**Status:** IMPLEMENTED (2026-12-18, §0 rulings + §8 record) — source + targeted tests landed; not published; the acceptance is a new operator session.
**Date:** 2026-12-17 (rulings and implementation 2026-12-18).
**Operator goal:** what the actors say and how they say it must differ by character and by encounter; it must not be one static voice across the cast. The proposed scale runs from almost wordless to loud, explicit, obscene speech. The wife is the first focus; the other man gets the same machinery with content appropriate to him. The operator's sample lines are **concept examples only — not a phrase library and not prompt text**.

---

## 0. Operator rulings (2026-12-18)

1. **Explicit dialogue is capped by the rung (Q4: CAP).** The resolved rung ceilings the X band — rung 1=X0, 2=X1, 3=X1, 4=X2, 5=X3 — authored as a required `SpeechExplicitnessCeiling` field on `IntensityRung`, validated with the payload; no code-only default. Verified against the authored rung texts: rung 1 "chaste" (X0), rung 2 "no explicit physical content" (X1), rung 3 "avoid graphic anatomical detail" (X1), rung 4 "Include explicit language" (X2), rung 5 "raw explicit language, no euphemisms" (X3). The cap formalizes what the rungs already govern today; spoken words do not leave the rung's vocabulary law. V and H are never rung-capped. [ruled]
2. **`SpeechProfile` lives on the character DEFINITION (Q1).** A standing per-character setting authored beside the voice line and the preset weights — set before the session starts, fixed for the session, editable in the character editor, genesis untouched. Not on the personality presets (no preset coupling, no genesis sampling), not in the dimension system. [ruled]
3. **Validation consequence (from the planning pass):** every cast member carries an explicitly authored profile — including the generated background cast and deliberately silent characters; a missing profile is a named payload failure, never an inferred default (no-fallback rule). [code]
4. **Authoring path — hybrid; generator go given.** The migrated cast's profiles are authored in the migration source (the generator the pack is built from — the same place Becky's preset weights are authored), so a regeneration cannot clobber them; new/future characters are authored through the guided editor. Operator go-ahead for the generator edit given 2026-12-18. [ruled]
5. **Per-encounter mode persistence (captured in the planning pass, 2026-12-17/18):** a sibling `speech-mode` fact mirroring `encounter-frame` (D-379) — never an extension of the frame (its `Routed()` moves only the route fields) and never plan-only. Committed once at the encounter's opening from profile + state + a journaled `RngDraw` (stream/index/value/purpose); every beat of the encounter reads it; a retry re-reads the committed fact instead of redrawing. [code]
6. **Volume drives watcher audibility (Q5, captured in the planning pass).** The effective V band + the brief's audibility + the vantage decide what the watcher makes out — through the existing watcher-clause path, ONE decision path feeding both the scene prompt and the watcher clause. The shared scene stays watcher-blind: its audibility line is room physics ("the words carry past the door" / "the words stay between them"), never what the hidden watcher hears. [ruled]
7. **Precedence over the existing speech gates.** A speech-free stop clause (D-371) and an act's authored no-speech sound (D-406) beat the encounter mode for that beat; the mode governs every beat where neither applies. [code]
8. **Progression shape (I-18).** No stages, counters or beat numbers: one seeded per-actor baseline in the `speech-mode` fact; the per-beat band is a deterministic function of committed state (arousal, act register, rung ceiling), never arc- or beat-driven. The function's parameters are authored/configured data, not C# literals. **Home ruled in the implementation pass:** `EngineSettings.speech` (`arousalLow/high`, `midClimb/highClimb`, `hesitantPull`, `finishClimb`, `husbandArousalFloor`), authored in the pack and validated by `DialoguePlanner.ValidateSettings`. [ruled]

9. **First-time reactions do not touch speech (Q6: NO).** The D-434 first-with-this-man / first-cheating flags keep driving her PRIVATE novelty reactions only; they do not lower the encounter's starting V/X band. Speech novelty and first-time novelty are independent. [ruled]
10. **Per-beat line anti-repetition ruled in (Q7: YES) — the Line-Once rule.** Beyond the per-encounter variation, no beat repeats a line: once a character has said a line in this encounter, they never say it again verbatim, and no line returns from a previous beat. Named **Line-Once** (`LineOnceRule`, the scene prompt's `*Rule` house naming beside `SilentSceneRule`/`DialogueAttributionRule`); its standing instruction lives in the SPEECH block, pointed at the encounter's committed history (the previous page and the interaction history the writer already receives). The first slice keeps it as the prompt instruction only; a deterministic ledger/verifier hardening is a later option, not part of the slice. [ruled]

Still open: the authored home for the progression parameters (§0 ruling 8) — named in the implementation plan before coding.

11. **Per-session speech profiles via genesis (ruled 2026-12-18, shape 1).** The standing per-character profile (ruling 2) remains the default; a character may additionally author weighted `speechOptions` on its definition. When options are authored, genesis draws ONE per session on the genesis sample stream (the personality-preset rail — `SelectSpeechProfile` in `GenesisDraftBuilder`, purpose `speech:<agentId>`), the genesis review shows the drawn profile, and the accepted seed pins it on the `AgentSeed`. The step path's resolution is ONE rule (`DialoguePlanner.Resolve`): authored options → the seed's pin is required (a session created before the options were authored fails by name and must be re-genesis'd per I-19); no options → the standing profile governs. No third source, no silent default. The per-encounter seeded mode (ruling 5) and the per-beat climb (ruling 8) are unchanged — the session draw picks only the RANGE. Background cast: standing profile only. [ruled]

---

## 1. What already exists

- `CharacterDefinition.Voice` is a single prose line describing the character's voice, and `CharacterPreset.Voice` is optional. Becky's is "Warm, careful, and more tired than she lets on."; Dean's is "Easy, amused, and used to being wanted." [code/content]
- Acting style is state-driven: each act has register variants (`hesitant`, `hungry`, `performative`, etc.) and `IntensityRung` carries the scene/voice/prose directives. [code/content]
- The **shared scene** is the only public writer; thus all spoken dialogue belongs there. The watcher cover is a separate first-person covert with a speech/hearing clause; the private channels are interiority. [code]
- D-432 (husband first watched encounter) and D-434 (wife first with this man / first cheating in the run) now give private novelty reactions. [code]
- There is **no** structured speech profile, no vocal-volume scale, no explicitness scale, no husband-reference axis, and no per-encounter dialogue mode. The current `voice` line is a prose cue, not a dialogue planner. [code]

## 2. The dimensions this feature needs

Do not collapse these into one "dirty talk" slider. They are independent:

### A. Vocal presence (how much she says, not what she says)

Proposed six bands:

| Band | Concept |
|---|---|
| V0 | Wordless: breath, sighs, moans, body only. |
| V1 | Sparse: a word or two, mostly sound. |
| V2 | Low: short phrases about the present sensation. |
| V3 | Engaged: direct wants and instructions. |
| V4 | Explicit: names the body and the act plainly. |
| V5 | Unrestrained: sustained explicit demands, praise and claim. |

### B. Explicitness (how dirty the words are)

| Band | Concept |
|---|---|
| X0 | No sexual words; clean or oblique. |
| X1 | Suggestive, indirect. |
| X2 | Explicit anatomy and sex. |
| X3 | Crude and obscene vocabulary. |

These are deliberately separate. A quiet woman can use obscene words under her breath; a loud woman can speak in clean, urgent pleas. The engine should be able to model both.

### C. Husband reference (a separate mode, not a level)

| Mode | Concept |
|---|---|
| H0 | Never brings the husband into it. |
| H1 | Mentions him, without comparison. |
| H2 | Compares the lover to him. |
| H3 | Deliberate claim / humiliation against him. |

This is not a high-level unlock everyone eventually reaches. It is a character/encounter disposition. A man who does not bring up the husband stays H0 even at V5/X3; a possessive man may use H2/H3 only when the encounter context permits it.

### D. Focus (runtime-selected, not a stored trait)

The content of the lines can shift among present sensation, request/instruction, praise of his body, her own pleasure, claim/possession, and the husband. The character/state selects the emphasis; this is not a fixed phrase list.

## 3. Character range versus encounter mode

The model has two layers:

### 3.1 Character profile (authored, stable)

Add a small speech profile to the character definition or preset. It sets the range and the husband-reference allowance, not the lines. Illustrative shape:

```
speech:
  vocal: [0, 1]        # a near-silent woman
  explicit: [0, 1]
  husband: none        # never; or mention / compare / humiliate
```

A bolder character might have `vocal: [2, 5]`, `explicit: [1, 3]`, `husband: compare`. A quiet man could have `vocal: [0, 2]`, `explicit: [0, 2]`, `husband: none`; a confident man `vocal: [2, 5]`, `explicit: [1, 3]`, `husband: compare`.

This is the part that makes the cast different. The existing `voice` prose stays as the **voice/rhythm** cue; the new profile is the **range** cue. [proposed; not built]

### 3.2 Encounter mode (chosen once per encounter, per actor)

At the encounter's opening, select for each principal:

- a starting vocal target within the character's range;
- a starting explicitness target within the character's range;
- the husband-reference mode allowed for this encounter.

The selection uses the character profile plus the encounter context:

- arousal, need, and current act register;
- privacy and audience (who can hear);
- partner's assertiveness/confidence;
- novelty and the D-434 first-with-this-man / first-cheating flags;
- a seeded variation within the character's allowed range.

A seeded variation is the point: the same woman does not deliver the same vocal mode every encounter, but she never exceeds her own character range. The mode should be journaled on the encounter/scene plan so every beat of the encounter reads the same baseline. [proposed; not built]

### 3.3 Within-encounter progression

The actual band at a beat is not the static encounter baseline. It moves with the encounter:

- early/low-arousal beats sit near the encounter's starting target;
- as arousal and intimacy depth rise, the actor climbs toward the top of her/his range;
- a finish or a very high-arousal beat may reach the top;
- the act register (`hesitant`, `hungry`, `performative`, etc.) modifies urgency and tone;
- the husband-reference mode only activates at the points the mode permits.

This gives an arc: a reserved woman can go from V0 to V2 across an evening; an uninhibited woman can open at V3 and reach V5. The range is character; the path is encounter. [proposed; not built]

## 4. How it reaches the writer

The shared scene writer writes spoken dialogue. Add a **SPEECH** section to the scene prompt, one entry per bound speaker:

- who is speaking;
- current vocal / explicitness band (concept bands, not example lines);
- the husband-reference mode for this encounter;
- whether the words must be audible to the hidden watcher, or only breath/body;
- the instruction to **answer the other person**, not deliver two unrelated monologues;
- an instruction to avoid repeating a line already used in this encounter.

Do **not** put the operator's sample phrases in the prompt, and do not create a fixed phrase library. The bands and the character's voice are the prompt; the model generates the lines. The scene remains third-person and public; private thoughts stay out of it. [proposed]

The position prompts can read the resulting scene and let the private react to what was said, without writing a second public dialogue. [proposed]

## 5. Husband reference and auditability

H3/H2 must not leak hidden knowledge:

- The wife can refer to her husband whether or not he is hidden; she is speaking about him, not to him.
- The other man can refer to the husband if his knowledge/relationship state permits it; a man who does not bring him up stays H0.
- The hidden watcher hears only what the volume/privacy actually carries. A V0/V1 encounter may give him sounds and body, not words; a loud V4/V5 encounter carries. The watcher's hearing clause should say what he can and cannot make out.

This is a separate decision: volume can be purely descriptive, or it can drive the watcher's audibility. The recommendation is that it drives audibility, because otherwise the watcher would "hear" whispered obscenities across a party. [proposed]

## 6. Explicit-content ceiling

Dialogue explicitness must respect the resolved intensity rung. The current scene and position contracts already carry the rung's style and body-word requirements. A likely map:

- low rungs: no X3; explicit words limited;
- middle rungs: X1/X2 allowed;
- rung 4/5: body-explicit and X2/X3 allowed within character range.

The character's ceiling is the smaller of `speech.explicit` and the rung cap. Volume is not capped by the rung.
**Ruled 2026-12-18 (§0):** the cap stands — rung 1=X0, 2=X1, 3=X1, 4=X2, 5=X3, authored as a required `SpeechExplicitnessCeiling` on `IntensityRung`; verified against the authored rung texts (rung 2 "no explicit physical content", rung 3 "avoid graphic anatomical detail", rung 4 "Include explicit language", rung 5 "raw explicit language, no euphemisms"). [ruled]

## 7. Data-model options

**Option A — authored `SpeechProfile` on character definition/preset (recommended).**
Pros: exact control of the silent extreme, the bold extreme, and husband-reference; separate from arousal; content-authorable. Cons: one more content field and validation.

**Option B — three new `speech.*` dimensions in the dimension system.**
Pros: fits the existing preset range system. Cons: dimensions are state and are not naturally a stable per-character range; a per-encounter mode is still needed; broader migration surface.

**Option C — derive only from existing `voice`, personality and arousal.**
Pros: no schema. Cons: the silent/loud and dirty/clean extremes cannot be guaranteed; the same cast can collapse into the same LLM default; hard to test.

Recommendation: **A + a small per-encounter mode**. Do not add a phrase table. [proposed]

## 8. First implementation slice — LANDED (2026-12-18, one approved pass)

1. ~~Add `SpeechProfile` ...~~ **Landed:** `SpeechProfile` on `CharacterDefinition` (definition-level, §0 ruling 2), required by the catalog validator; `SpeechExplicitnessCeiling` on `IntensityRung` (the ruled map, pack-authored); `EngineSettings.Speech` progression block + `SectionBudgets.Speech` — all fail fast, no code default.
2. **Landed:** the `speech-mode` sibling fact (`SpeechMode`, Domain/Director) committed by `SceneBoundary` beside the `scene-open` per actor; `LatestFor` reader; the opening beat draws once on the named `speech` stream (two draws per agent, journaled in the fact) and carries the modes as plan data — a retry re-reads, never redraws.
3. **Landed:** `DialoguePlanner` (Domain, pure) — `Baseline` (seeded within the authored range) + `Beat` (authored climb by arousal, `hesitant` register pull, finish climb; clamped to the profile; explicit capped by the rung ceiling; husband allowance activates from the authored floor). An agent with no arousal gets no band — documented absence, never a default.
4. **Landed:** the scene's SPEECH section (new `DramaPromptSection.Speech`, own budget) — one concept-band line per present bound speaker, the answer-each-other + **LINE-ONCE** instruction, and the room-physics audibility line; omitted on silent beats and on acts whose sound forbids speech; the shared scene never mentions the watcher.
5. **Landed:** the watcher's clause selection from the SAME band computation (`ContractRequest.SpeechBands`): act no-speech wins (D-406), band ≤1 → `WatcherPovMuffledSpeechClause`, ≥2 → the full speech clause, no bands → the pre-feature clause.
6. **Landed:** migrated-cast profiles authored in the converter (`SpeechProfiles` shared rows); pack `drama-core@1.9.141` rebuilt via `pack-manifest` (898 entries, every payload validator-checked); guided-editor descriptors updated for the character profile, the rung ceiling and the engine speech block.
7. **Tests:** `DialoguePlannerTests` (range/climb/cap/H rules/seed variation/no-defaults), `SpeechModeFactTests` (roundtrip/malformed/latest), watcher audibility tests (muffled/full/pre-feature/act-wins), scene SPEECH tests (present/absent/silent/watcher-blind), validator samples (rung ceiling, character profile), converter profile test — targeted 165/165 including the pack validity suites. A stop-clause-watcher gap observed during the work is filed as D-448 (pre-existing).

## 9. Open questions for the operator — all seven ruled 2026-12-18 (§0)

1. Profile source: authored per character/preset (recommended) or new speech dimensions?
2. Encounter variation: seeded within the character's range (recommended), or driven only by state? Should the mode be journaled?
3. Is the three-axis model (vocal presence / explicitness / husband reference) right, or is husband reference part of explicitness?
4. Should explicit dialogue be capped by the resolved intensity rung? What rung map?
5. Should volume drive what the watcher hears, or is it only a style cue?
6. Should D-434 first-with-this-man / first-cheating lower the starting band (more tentative), or are speech and first-time reactions independent?
7. Is per-encounter variation enough, or must the same encounter also avoid repeating the same lines beat to beat?
