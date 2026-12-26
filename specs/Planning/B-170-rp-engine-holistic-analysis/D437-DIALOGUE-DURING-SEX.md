# D-437 — actors' spoken dialogue during sex scenes

**Status:** IMPLEMENTED (2026-12-18, §0 rulings + §8 record) — source + targeted tests landed; not published; the acceptance is a new operator session. **2026-12-20: D-512 re-authored the third axis as the role-relative adoration ladder** (the wife's cock adoration None/Praise/Adore/Compare/Claim; the other man's and husband's pussy adoration None/Praise/Adore) — source + content + targeted tests landed, pack `drama-core@1.9.172` seeded; no publish/restart; a new operator session is the acceptance. **2026-12-21: D-525 restored the other man's own husband-reference ladder (None/Mention/Compare/Claim) as a separate fourth axis** — the wife keeps her husband reference in the Compare/Claim bands of her cock-adoration ladder, the husband and background cast have None only; source, content, character-editor/session-creation/genesis UI, prompts and targeted tests landed, pack `drama-core@1.9.178` seeded; no publish/restart; a new operator session is the acceptance. See §2.C/§2.E, §11, §12 and §13.
**Date:** 2026-12-17 (rulings and implementation 2026-12-18).
**Operator goal:** what the actors say and how they say it must differ by character and by encounter; it must not be one static voice across the cast. The proposed scale runs from almost wordless to loud, explicit, obscene speech. The wife is the first focus; the other man gets the same machinery with content appropriate to him. The operator's sample lines are **concept examples only — not a phrase library and not prompt text**.

---

## 0. Operator rulings (2026-12-18)

1. **Explicit dialogue is capped by the rung (Q4: CAP).** The resolved rung ceilings the X band — rung 1=X0, 2=X1, 3=X1, 4=X2, 5=X3 — authored as a required `SpeechExplicitnessCeiling` field on `IntensityRung`, validated with the payload; no code-only default. Verified against the authored rung texts: rung 1 "chaste" (X0), rung 2 "no explicit physical content" (X1), rung 3 "avoid graphic anatomical detail" (X1), rung 4 "Include explicit language" (X2), rung 5 "raw explicit language, no euphemisms" (X3). The cap formalizes what the rungs already govern today; spoken words do not leave the rung's vocabulary law. V and the adoration band are never rung-capped (only the vocabulary X is capped; D-512). [ruled]
2. **`SpeechProfile` lives on the character DEFINITION (Q1).** A standing per-character setting authored beside the voice line and the preset weights — set before the session starts, fixed for the session, editable in the character editor, genesis untouched. Not on the personality presets (no preset coupling, no genesis sampling), not in the dimension system. [ruled]
3. **Validation consequence (from the planning pass):** every cast member carries an explicitly authored profile — including the generated background cast and deliberately silent characters; a missing profile is a named payload failure, never an inferred default (no-fallback rule). [code]
4. **Authoring path — hybrid; generator go given.** The migrated cast's profiles are authored in the migration source (the generator the pack is built from — the same place Becky's preset weights are authored), so a regeneration cannot clobber them; new/future characters are authored through the guided editor. Operator go-ahead for the generator edit given 2026-12-18. [ruled]
5. **Per-encounter mode persistence (captured in the planning pass, 2026-12-17/18):** a sibling `speech-mode` fact mirroring `encounter-frame` (D-379) — never an extension of the frame (its `Routed()` moves only the route fields) and never plan-only. Committed once at the encounter's opening from profile + state + a journaled `RngDraw` (stream/index/value/purpose); every beat of the encounter reads it; a retry re-reads the committed fact instead of redrawing. [code]
6. **Volume drives watcher audibility (Q5, captured in the planning pass).** The effective V band + the brief's audibility + the vantage decide what the watcher makes out — through the existing watcher-clause path, ONE decision path feeding both the scene prompt and the watcher clause. The shared scene stays watcher-blind: its audibility line is room physics ("the words carry past the door" / "the words stay between them"), never what the hidden watcher hears. [ruled]
7. **Precedence over the existing speech gates.** A speech-free stop clause (D-371) and an act's authored no-speech sound (D-406) beat the encounter mode for that beat; the mode governs every beat where neither applies. [code]
8. **Progression shape (I-18).** No stages, counters or beat numbers: one seeded per-actor baseline in the `speech-mode` fact; the per-beat band is a deterministic function of committed state (arousal, act register, rung ceiling), never arc- or beat-driven. The function's parameters are authored/configured data, not C# literals. **Home ruled in the implementation pass:** `EngineSettings.speech` (`arousalLow/high`, `midClimb/highClimb`, `hesitantPull`, `finishClimb`, `adorationArousalFloor`), authored in the pack and validated by `DialoguePlanner.ValidateSettings`. The V/X bands are the per-beat climb; the adoration band is an encounter allowance (mode) activated from `adorationArousalFloor`, not a climb (D-512). [ruled]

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

### C. Adoration (a role-relative allowance, not a per-beat level)

**D-512 (2026-12-20, operator):** the third axis is the adoration ladder, replacing the husband-reference allowance. The wife's ladder is **cock adoration**; the other man's (and the husband's) ladder is **pussy adoration**. It is a character/encounter allowance (a mode), not a per-beat climb: the profile's band is copied into the encounter mode and activates when the arousal floor is passed; it is independent of V/X. The old H0-H3 interpretation was the planning-pass misunderstanding (see §11); it is replaced, not kept. The husband-reference content now lives only in the wife's Compare/Claim bands, which name her husband.

| Wife band | Concept |
|---|---|
| None | No cock adoration; no comparison to her husband. |
| Praise | A brief, plain positive remark about his cock — one remark, not sustained adoration; no comparison to her husband. |
| Adore | Sustained verbal adoration of his cock in her spoken lines: she names it and says what she loves or admires about it (size, shape, feel, taste) and/or what it does to her; no comparison to her husband. |
| Compare | Adore + an explicit comparison of his cock to her husband's on a concrete axis (size/endowment, shape, feel, how it makes her feel, what her husband lacks), naming both men. |
| Claim | Compare + the comparison used against her husband: rank his cock above her husband's, name what her husband lacks, or claim she wants/chooses his cock over her husband's. |

| Other-man / husband band | Concept |
|---|---|
| None | No pussy adoration. |
| Praise | A brief, plain positive remark about her pussy — one remark, not sustained adoration. |
| Adore | Sustained verbal adoration of her pussy in his spoken lines: he names it and says what he loves or admires about it (look, feel, taste, tightness, wetness) and/or what it does to him. |

The male ladder stops at Adore. Compare and Claim above Adore are wife-only: a character definition is role-agnostic, so a band above the cast role's ceiling fails by name (`SpeechAdorationRules.Validate`, and the prompt's `SpeechBands` guard), never silently lowered. Mention and Humiliation are no longer separate modes; the wife's Compare/Claim are the only husband-reference content in the speech axis.

### D. Focus (runtime-selected, not a stored trait)

The content of the lines can shift among present sensation, request/instruction, her own pleasure, the adoration band (C — the body-praise content), claim/possession, and the wife's husband (only in her Compare/Claim bands). The other man's husband reference is the separate axis E below. The character/state selects the emphasis; this is not a fixed phrase list.

### E. Husband reference (the other man's restored axis, D-525)

D-437's original third axis let the other man mention/compare her husband ("your husband can't make you cum like this, can he"); D-512's adoration migration folded his Compare/Humiliate into Adore and that behaviour disappeared. **D-525 (2026-12-21, operator):** the other man gets his own independent husband-reference axis, separate from his pussy adoration. The wife's husband reference stays the Compare/Claim bands of her cock-adoration ladder; the husband (no husband referent) and background cast have `None` only.

| Band | Other man's behaviour |
|---|---|
| None | No mention of her husband in his speech; no comparison, ranking or claim. |
| Mention | May mention her husband only as a passing fact (where he is, whether he knows); no comparison, ranking or claim. |
| Compare | In his spoken lines, aloud to her, names her husband and explicitly compares himself to him on a concrete axis — how he makes her feel, his cock, his skill, his stamina, or what her husband lacks. A bare mention, a vague "better" or a private thought does not satisfy it. |
| Claim | Compare + the comparison used against her husband: ranks himself above him on a concrete axis, names what her husband lacks, or claims she wants or chooses him over her husband. The comparison must name the axis and both men. |

The axis is an allowance (a mode), not a per-beat climb; it activates from the same authored content floor as the adoration band (`EngineSettings.speech.adorationArousalFloor`, D-512), is independent of V/X and of the adoration band, and is copied into the `speech-mode` fact at the encounter opening (`husbandReference` argument). The character definition is role-agnostic: only the other-man pool may carry a band above None; an over-ceiling band fails `DRAMA-CFG-002` by name, never silently lowered. The prompts state the concept rules and the cast names; they carry no phrase library.

## 3. Character range versus encounter mode

The model has two layers:

### 3.1 Character profile (authored, stable)

Add a small speech profile to the character definition. It sets the range, the role-relative adoration allowance and (D-525) the other man's independent husband-reference allowance, not the lines. Illustrative shape:

```
speech:
  vocal: [0, 1]        # a near-silent woman
  explicit: [0, 1]
  adoration: none      # the role's ladder: her cock adoration (None/Praise/Adore/Compare/Claim) or his pussy adoration (None/Praise/Adore)
  husbandReference: none   # the other man's ladder (None/Mention/Compare/Claim); every other role is None only
```

A bolder wife might have `vocal: [2, 5]`, `explicit: [1, 3]`, `adoration: compare`, `husbandReference: none`. A quiet man could have `vocal: [0, 2]`, `explicit: [0, 2]`, `adoration: none`, `husbandReference: none`; a confident other man `vocal: [2, 5]`, `explicit: [1, 3]`, `adoration: adore`, `husbandReference: compare`. The husband uses the same male pussy-adoration ladder as the other man and husbandReference none (he has no husband referent); the shipped husband profiles are None on both.

This is the part that makes the cast different. The existing `voice` prose stays as the **voice/rhythm** cue; the new profile is the **range** cue. [built]

### 3.2 Encounter mode (chosen once per encounter, per actor)

At the encounter's opening, select for each principal:

- a starting vocal target within the character's range;
- a starting explicitness target within the character's range;
- the adoration band allowed for this encounter (role-relative: her cock adoration / his pussy adoration);
- the other man's husband-reference allowance for this encounter (D-525).

The selection uses the character profile plus the encounter context:

- arousal, need, and current act register;
- privacy and audience (who can hear);
- partner's assertiveness/confidence;
- novelty and the D-434 first-with-this-man / first-cheating flags;
- a seeded variation within the character's allowed range.

A seeded variation is the point: the same woman does not deliver the same vocal mode every encounter, but she never exceeds her own character range. The mode is journaled in the `speech-mode` fact so every beat of the encounter reads the same baseline (vocal, explicit, adoration and, D-525, husbandReference). [built]

### 3.3 Within-encounter progression

The actual band at a beat is not the static encounter baseline. It moves with the encounter:

- early/low-arousal beats sit near the encounter's starting target;
- as arousal and intimacy depth rise, the actor climbs toward the top of her/his range;
- a finish or a very high-arousal beat may reach the top;
- the act register (`hesitant`, `hungry`, `performative`, etc.) modifies urgency and tone;
- the adoration band is a mode, not a climb: it activates from the authored arousal floor (D-512) and does not move per beat; the V/X bands are the ones that climb;
- the other man's husband-reference band (D-525) is also a mode, not a climb: it shares the authored content floor and activates independently of the adoration band.

This gives an arc: a reserved woman can go from V0 to V2 across an evening; an uninhibited woman can open at V3 and reach V5. The range is character; the path is encounter. [built]

## 4. How it reaches the writer

The shared scene writer writes spoken dialogue. Add a **SPEECH** section to the scene prompt, one entry per bound speaker:

- who is speaking;
- current vocal / explicitness band (concept bands, not example lines);
- the adoration band for this speaker (cock adoration for the wife; pussy adoration for the other man/husband) and whether it is active;
- the other man's husband-reference band (D-525) and whether it is active (his bullet is printed for the other-man role only; the wife's husband reference is in her adoration Compare/Claim);
- the room-physics audibility of the pair's loudest voice (D-437 ruling 6: the shared scene is watcher-blind; whether he actually makes out the words lives in the watcher's own hearing clause, chosen from the same bands);
- the instruction to **answer the other person**, not deliver two unrelated monologues;
- an instruction to avoid repeating a line already used in this encounter.

Do **not** put the operator's sample phrases in the prompt, and do not create a fixed phrase library. The bands and the character's voice are the prompt; the model generates the lines. The scene remains third-person and public; private thoughts stay out of it. [built]

The position prompts can read the resulting scene and let the private react to what was said, without writing a second public dialogue. [built]

## 5. Adoration, the husband's name and auditability

The wife's Compare/Claim bands name her husband. That is her speech about him, not his hidden knowledge:

- The wife can name/refer to her husband whether or not he is hidden; she is speaking about him, not to him.
- D-525: the other man's own husband-reference axis (None/Mention/Compare/Claim) lets him name her husband and compare himself to him aloud; it is independent of his pussy-adoration band. His profile's `husbandReference` is the only source of that behaviour; the wife's is her adoration Compare/Claim. The husband has no husband referent (the axis is None only for him and the background cast). Any other mention of the husband is outside these axes and follows the scene's knowledge/state.
- The hidden watcher hears only what the volume/privacy actually carries. A V0/V1 encounter may give him sounds and body, not words; a loud V4/V5 encounter carries. The watcher's hearing clause says what he can and cannot make out.

This is the built rule (D-437 §0 ruling 6): volume drives audibility, because otherwise the watcher would "hear" whispered obscenities across a party.

## 6. Explicit-content ceiling

Dialogue explicitness must respect the resolved intensity rung. The current scene and position contracts already carry the rung's style and body-word requirements. A likely map:

- low rungs: no X3; explicit words limited;
- middle rungs: X1/X2 allowed;
- rung 4/5: body-explicit and X2/X3 allowed within character range.

The character's ceiling is the smaller of `speech.explicit` and the rung cap. Volume, the adoration band and (D-525) the other man's husband-reference band are not capped by the rung; their vocabulary is still governed by X and the rung cap (D-512).
**Ruled 2026-12-18 (§0):** the cap stands — rung 1=X0, 2=X1, 3=X1, 4=X2, 5=X3, authored as a required `SpeechExplicitnessCeiling` on `IntensityRung`; verified against the authored rung texts (rung 2 "no explicit physical content", rung 3 "avoid graphic anatomical detail", rung 4 "Include explicit language", rung 5 "raw explicit language, no euphemisms"). [ruled]

## 7. Data-model options

**Option A — authored `SpeechProfile` on character definition/preset (recommended).**
Pros: exact control of the silent extreme, the bold extreme, and the adoration band; separate from arousal; content-authorable. Cons: one more content field and validation.

**Option B — three new `speech.*` dimensions in the dimension system.**
Pros: fits the existing preset range system. Cons: dimensions are state and are not naturally a stable per-character range; a per-encounter mode is still needed; broader migration surface.

**Option C — derive only from existing `voice`, personality and arousal.**
Pros: no schema. Cons: the silent/loud and dirty/clean extremes cannot be guaranteed; the same cast can collapse into the same LLM default; hard to test.

Recommendation: **A + a small per-encounter mode**. Do not add a phrase table. [proposed]

## 8. First implementation slice — LANDED (2026-12-18, one approved pass)

**Historical.** The third axis described in this section as the "husband allowance" was re-authored by D-512 into the role-relative adoration ladder (§2.C/§12). D-525 (§2.E/§13) then restored the other man's own husband-reference ladder as a separate fourth axis; the V/X bands, the `speech-mode` fact, the SPEECH section and the watcher audibility still stand. The `Husband`/H references below are the original pre-D-512 shape.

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

**Q3 superseded (D-512, 2026-12-20):** the third axis is the role-relative adoration ladder — the wife's cock adoration None/Praise/Adore/Compare/Claim (Compare names her husband, Claim uses it against him) and the other man's/husband's pussy adoration None/Praise/Adore — not a husband-reference axis.

## 10. Prompt implementation after the operator review (D-494/D-495, 2026-12-19)

**Historical.** The D-494 H0-H3 prompt instructions below were replaced by D-512 (§12); the current prompt emits the role-relative adoration instructions of §2.C. The V/X, body-knowledge and D-496 context work stands.

The first slice's one-line SPEECH text was a label-and-permission summary. The operator reviewed it on app session
`933d9c50` and ruled that it was "incoherent, not actual proper prompt instructions": "It needs to fully elaborate on
exactly what each of the setting does with clear instructions"; the rules are already in this spec, only the prompt that
creates the desired prose was done improperly. D-494 rewrote it for every setting:

- **Vocal presence (V0-V5)** is amount, volume and insistence. The V4/V5 instructions explicitly say the X band decides
  vocabulary; V5 is "talks through the whole beat, loud and insistent; most of the dialogue is theirs; sustained
  demands, praise and claim", without the word "explicit". V0 says not to give the speaker spoken lines; V1 is one or
  two words at most; V2 short phrases; V3 direct wants in ordinary sentences; V4 direct and unhinting, the X band
  deciding how explicit the vocabulary is.
- **Explicitness (X0-X3)** is the words: clean/oblique; suggestive and indirect (hints, euphemism, no anatomical
  naming); explicit anatomy and act; crude and obscene.
- **The combination rule** is printed once: the axes never override each other (V5/X1 = talks constantly, in hints;
  V1/X3 = almost silent, but crude); the husband mode is independent too (a loud, crude speaker can be H0; a quiet
  speaker can be H3), and an active husband mode must happen in the spoken lines of the scene, not only the private.
- **Husband reference (H0-H3)** is no longer a permission menu. None / inactive: no mention or comparison. Mention:
  may mention only as a passing fact; no comparison, ranking or claim. Compare (active): must compare the two men
  aloud on a concrete axis (size/endowment, skill, stamina, how he makes her feel, what he does that her husband does
  not). Humiliate (active): must compare and use it against the husband: rank the other man above him on a concrete
  axis, name what the husband lacks, or claim she is choosing the other man. H2/H3 require it in the spoken lines,
  aloud to the other person, not only in her private thoughts; a bare mention, a vague "better" or a private thought
  does not satisfy it. The speaker, husband and other man are named from the cast; a husband speaker has no
  husband-reference behavior.
- The section budget `EngineSettings.sectionBudgets.speech` was raised 2000 -> 4000 in pack 1.9.167 because the fully
  elaborated two-speaker block measures 2136; the three-speaker case fits as well. The requirement is prompt-only; no
  verifier must-include was added (the first slice keeps the speech rules as prompt instructions).

D-495 adds the body knowledge this comparison needs. The scene writer and the wife's position prompt now receive the
two-men block: the husband's full physical description always; the other man's full description only after the pair has
crossed (`crossed`, the first genital contact), because before that she has not been with him and does not know his body
or performance. Before the crossing the block gives her what she can see of him (the appearance) and says plainly that
she does not yet know his body or performance. `CharacterDescriptionBuilder.Text` now prints every authored physical
trait (including sexual confidence, oral skill, clothing style, attractiveness and the face/body fields it used to
drop), and `AppearanceText` is the observable-only split. The block is scoped to the shared scene and the wife's
prompt; Dean's and Ken's own prompts carry their own full descriptions. The earlier D-475 clothed-touch tactile clause
remains as the specific pre-crossing tactile exception (her palm on his trousers gives her his endowment through the
cloth); the general two-men block is crossing-gated.

Tests: `SpeechBandsTests`, `CharacterDescriptionBuilderTests`, `WifeCharacterKnowledgeTests`, `DramaScenePromptBuilderTests`
(two- and three-speaker budget, the active Humiliate instruction, the wife-knowledge section), `DramaPromptBuilderTests`
(the wife's known-characters section), plus the existing `DialoguePlannerTests`, `SpeechModeFactTests`,
`WatcherPovContractTests` and `PackValidityTests`: 162/162; build 0 errors. See D-494 and D-495 in `DECISIONS.md`.
D-496 (2026-12-19) did not change the V/X/H speech axes. It reworked the surrounding prompt context the operator reviewed with this section: `PRESENT` now carries every genesis layer (including the sexual self), `STATE IN WORDS` prints the human label, band and authored use guide (D-169 extension), and the physical/sexual bands get the `SexualTraitGuide` directives and pair crossover (D-496). The speech section budget remains 4000; pack 1.9.168 carries the D-494 speech setting and the D-496 vocabulary guides. See D-496 in `DECISIONS.md`.

---

## 11. Operator correction (2026-12-20) — the third axis was meant to be a cock-adoration scale, not husband reference

**Operator:** "there was a misunderstanding around the husband compare scale, it was meant to be her cock adoration of the other man scale with one of the items was her comparing it to her husband naming him, what was created was all husband related, now i see it i I may want to combine or something, but I do want at level for her where she is verbally adoring his cock."

**Status: RULED 2026-12-20 and IMPLEMENTED as D-512 (§12).** The "what shipped" bullets and the options below are the pre-change review record; the current design is §2.C.

**What shipped [code]:**
- `SpeechHusbandReference` is None / Mention / Compare / Humiliate (`DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/SpeechProfile.cs:8-14`), and every band is husband-reference behavior (`DreamGenClone.Domain/RolePlay/Drama/Director/SpeechBands.cs:106-159`). No band asks her to verbally adore his cock. Compare is "at least one concrete axis (size/endowment, skill, stamina, how he makes her feel, what he does that her husband does not)" — broader than the cock, and it requires naming both men.
- The setting is a per-character `Husband` allowance on `SpeechProfile` (`SpeechProfile.cs:29-34`); the per-encounter mode is copied at opening (`DialoguePlanner.cs:61`) and activated by `EngineSettings.Speech.HusbandArousalFloor` (`DialoguePlanner.cs:127-128`). It is a mode/allowance, not a per-beat level.
- It applies to both the wife and the other man: wife Compare = she compares the other man to her husband; other-man Compare = he compares himself to the husband (`SpeechBands.cs:133-155`). A wife-only adoration scale must decide what happens to the other man's current setting.
- The spec's §2.D "Focus" lists "praise of his body" among the runtime-selected contents, but it was never a stored field or an emitted speech instruction; the current prompt has no adoration/praise-of-the-cock band.

**What the operator wants (recorded, not yet designed):** an adoration scale about how she verbally adores the other man's cock; one of its items is her comparing it to her husband and naming him; at least one level is explicitly her verbal adoration of his cock.

**Options presented for the ruling (2026-12-20 review):**
- **A — Combine into one adoration ladder** replacing the Husband allowance setting: e.g. None / Praise / Adore / Adore + Compare (naming her husband) / Adore + Compare + Claim/Humiliate. Old "passing mention" either folded in or kept as a small separate flag.
- **B — Split:** keep the existing H husband-reference mode, add a separate Adoration axis (None / Praise / Adore / ...) that composes with it; the husband comparison is named when both allow it.
- **C — Insert an Adore band into the existing ladder** (minimal): None / Mention / Adore / Compare / Humiliate, with Compare narrowed (or kept) to include the cock comparison.

**Open decisions (review record, 2026-12-20).** exact bands; whether the comparison is specifically the cock (the current Compare is any concrete axis); whether passing Mention and Humiliation remain and where; whether the axis is wife-only or has a role-appropriate other-man behavior; whether it is a per-character allowance activated by arousal (like H today) or a per-beat band that climbs like V/X; whether it is rung-capped (V and H are not today). No code, content or pack changed by this review.

**Ruling (2026-12-20).** (1) One adoration ladder replaces the Husband allowance. (2) The wife's bands are None / Praise / Adore / Compare / Claim; Compare compares his cock to her husband's and names him; Claim uses it against him. (3) The other man's pussy-adoration ladder is None / Praise / Adore; the husband uses the same male pussy-adoration ladder. (4) Activation is the mechanism already shipped: the per-character allowance is copied into the encounter mode and activates from the arousal floor; it is not a per-beat climb. (5) Existing profiles map mechanically — wife None→None, Mention→Praise, Compare→Compare, Humiliate→Claim; male None→None, Mention→Praise, Compare→Adore, Humiliate→Adore. (6) The comparison is specifically the cock, not "any concrete axis". The old open decisions above are closed by this ruling.

## 12. D-512 implementation (2026-12-20)

**Code [code].**
- `SpeechProfile.cs`: the `SpeechAdoration` enum (None/Praise/Adore/Compare/Claim) replaces `SpeechHusbandReference`; `SpeechProfile.Adoration` replaces `Husband`; the properties are `JsonRequired`, so an old `{"husband":...}` profile fails deserialization instead of silently becoming None.
- New `SpeechAdorationRules.cs` (Domain/Director): `CeilingForRole` (wife Claim; other man/husband Adore; unknown None), `LadderName`, and `Validate` (a band over the role ceiling is `DRAMA-CFG-002`, never clamped).
- `SpeechMode.cs`: `Adoration` replaces `Husband`; the fact argument is `adoration` (was `husband`). Old `speech-mode` facts fail by name (`DRAMA-CFG-003`); old sessions need a new session.
- `DialoguePlanner.cs`: `SpeechBeat.AdorationAllowance`/`AdorationPermitted`; activation is `mode.Adoration != None && arousal >= settings.AdorationArousalFloor`; the V/X climb is unchanged.
- `SpeechBands.cs`: the third prompt bullet is **Cock adoration** for the wife and **Pussy adoration** for the other man/husband; the instructions cover None/Praise/Adore/Compare/Claim for her and None/Praise/Adore for him; Compare/Claim require the aloud lines, name both men and use the comparison against her husband; the composition rule and the role guard (`SpeechAdorationRules.Validate`) are wired; the old Husband/Mention/Humiliate instructions are gone.
- `EngineSettings.cs`: `SpeechSettings.AdorationArousalFloor` replaces `HusbandArousalFloor`; editor field `speech.adorationArousalFloor`.
- `SessionPresetOverride.SpeechAdoration`, `AgentSeed.SpeechAdoration`, the create-page pins, `DramaCastPresetOptions`, `GenesisDraftBuilder.SelectSpeechProfile` (validates the standing and drawn profiles against the cast role), `DramaGenesisService` (validates the pinned effective profile), `DramaSessionCreation` (offers the role ladder up to the standing allowance and rejects out-of-ladder values), `DramaKindDescriptors`, `DramaGenesisReview.razor` and `DramaSessionOptions.razor` all use the adoration axis; the create-page label is **Cock adoration** for the wife and **Pussy adoration** for the other man/husband.
- `CharacterDefinitionConverter.SpeechProfiles`: the migrated cast is mapped mechanically (QuietWife Mention→Praise; ConfidentCharmer Compare→Adore; the rest None; the speech options follow the same mapping).

**Content [content].** The 13 `content/drama/CharacterDefinition/char.*.md` profiles and `speechOptions` are migrated: both Beckys `adoration: Praise`, both Deans `adoration: Adore`, every other character `adoration: None`; `content/drama/EngineSettings/engine.md` carries `"adorationArousalFloor":45`.

**Pack/DB [journal/code].** Pack `drama-core@1.9.172` (960 entries, hash `63b3c16d587f163652835d96c84a096d756afd65535a92c2350c216dbf4926cf`; the working tree also carries the concurrent D-508/D-510/D-511 content). `drama-seed --check` validates 960 entries. The dev DB's operator-edited `char.becky` row was at Operator version 5 with the old `husband: Humiliate` / options `Compare`; it was migrated to Operator version 6 with `adoration: Claim` / options `Compare` (hash `76e225c0ca03c82367aa6be1484c5c2b6127438f5d18b45536ced6250f33c8e4`); old payload and recovery SQL are in `artifacts/d512-becky-operator-migration-20261220/`. The seed then reported `inserted=0 upgraded=0 skippedOperatorEdited=2 unchanged=958 pruned=0 pack=drama-core@1.9.172`; the concurrent D-510/D-511 pass had already seeded 1.9.172 (21 upgrades) before this pass, so this pass's seed run was a no-op for ContentPack rows and its only DB change was the char.becky operator-row migration. The two skipped rows are the migrated char.becky and the operator-edited Party ScenarioSetup. Active profiles now read: Becky `Claim`, campground Becky `Praise`, both Deans `Adore`, all others `None`.

**Tests [test].** New `SpeechAdorationRulesTests` (role ceilings/ladders); rewritten `SpeechBandsTests` (every V/X band, Praise/Adore/Compare/Claim for the wife, the male pussy ladder, the husband speaker, inactive/None, the male Compare/Claim ceiling); updated `DialoguePlannerTests`, `SpeechModeFactTests` (the `adoration` fact arg), `DramaScenePromptBuilderTests.TheSpeechSection*`, `WatcherPovContractTests`, `GenesisSpeechProfileTests` (including the role-ceiling failure and the old-profile deserialization failure), `DramaSessionCreationTests`, `DramaGenesisPresetChangeTests`, `CharacterDefinitionConverterTests`, `PayloadSchemaValidatorTests`, and the orchestration/harness speech fixtures. Targeted speech/pack/editor set: **230/230**; build 0 errors. A final `CompositionRule` wording tweak ("male speaker's pussy adoration") was re-checked with `SpeechBandsTests`, `SpeechAdorationRulesTests` and `DramaScenePromptBuilderTests.TheSpeechSection*`: **33/33**. A broader run also surfaces 6 unrelated `DramaScenePromptBuilderTests` failures from the concurrent D-499/D-506 prompt-contract work (`Build_DoesNotCarryTheScenariosGoalsOrConflicts_AsOrientationOrContract`, `Build_SaysTheSceneIsAnInteraction_NotANarratedTableau`, `Build_WithSceneMemory_CarriesThePreviousSceneAndSummaryUnderTheContinuityHeading`, both `Build_CarriesTheSeededRungDirectiveTextForEveryHighRung` cases, `Build_LongSceneMemory_BuildsInItsOwnHistorySectionWithoutDramaBud001`); they are not in the speech section and are not this change.

**Acceptance.** No publish/restart. Rebuild the app, keep/seeded `drama-core@1.9.172`, and start a new session (old sessions carrying the old `speech-mode` fact or an old pinned speech profile fail by name; new sessions are the acceptance). Expected on the next speech beat: the wife's active Claim/Compare/Adore emits the cock-adoration instruction naming her husband where the band requires it; the other man's active Adore emits pussy adoration; the create page's third select reads Cock adoration (wife) / Pussy adoration (other man/husband); the operator-edited Becky row is Claim.

## 13. D-525 implementation (2026-12-21) — the other man's husband-reference ladder restored as a fourth axis

**Ruling (operator, 2026-12-21).** The other man was supposed to have a setting for mentioning the husband too ("your husband can't make you cum like this, can he") — it was lost when D-512 folded the male Compare/Humiliate into Adore. Operator chose the separate-axis shape and asked for it "fully and completely, including the UI for characters, the session creation defaults, the prompts". The wife does **not** get a second husband-reference control: her husband reference stays the Compare/Claim bands of her cock-adoration ladder (D-512). The other man's new axis is independent of his pussy adoration, role ceiling other-man pool only, and shares the authored content floor `adorationArousalFloor` with the adoration band.

**Code [code].** `SpeechHusbandReference` (None/Mention/Compare/Claim) and `SpeechProfile.HusbandReference` (`JsonRequired`) in `SpeechProfile.cs`; `SpeechHusbandReferenceRules` (CeilingForRole: the other-man pool Claim, every other role None; Validate fails `DRAMA-CFG-002`, no clamp); `SpeechMode.HusbandReference` + fact arg `husbandReference` (old `speech-mode` facts fail `DRAMA-CFG-003` by name); `SpeechBeat.HusbandReferenceAllowance`/`HusbandReferencePermitted`; `DialoguePlanner.Baseline`/`Beat` copy the allowance into the mode and activate it on the shared floor; `SpeechBands.Line` emits a fourth "Husband reference" bullet for the other-man role only, with None/Mention/Compare/Claim concept instructions (aloud, not only private; Compare names the axis and the husband; Claim uses it against him), and `CompositionRule` carries the independent fourth axis; `SpeechBands` validates both content axes against the role.

**UI/plumbing [code].** The Character Definition editor descriptors add `speechProfile.husbandReference` and the per-option `husbandReference`; the layout card help text is corrected (it still described the pre-D-512 "how far the husband may come into the words" range). `DramaSessionOptions.razor` adds the "Husband reference" select for other-man cast members only, limited to the standing allowance, with `_speechHusbandReference`/`OnSpeechHusbandReferenceChanged`/`HusbandReferenceChoices`; `BuildPresetOverrides` carries the pin. `DramaGenesisReview.razor` shows the effective husband-reference band for the other man and includes the pin in "Pinned for this session". `SessionPresetOverride.SpeechHusbandReference` and `AgentSeed.SpeechHusbandReference` carry the per-session pin; `DramaSessionCreation` validates the standing/pin ladders; `DramaGenesisService` and `DramaGenesisPresetChange` paths validate and apply the pin; `DramaStepOrchestrator` copies the pin into the pending `speech-mode` draw. `CharacterDefinitionConverter.SpeechProfiles` authors the charmer's restored Compare and every other row None (the converter was updated because the required profile constructor changed).

**Content [content].** All 13 `content/drama/CharacterDefinition/char.*.md` profiles and every `speechOptions` entry add `husbandReference`: both Deans `Compare` (the lost mechanical value), every other character `None` (wife rows too: their husband reference lives in adoration Compare/Claim). The converter's `ConfidentCharmer` standing and both options are `Compare`; all other shared rows are `None`.

**Pack/DB [journal/code].** Shared pack `drama-core@1.9.178` (961 entries, hash `3bd7c0e197d68577ee8887acf777691b28063c64b109179dd8d10cfadd353ccf`; the shared tree also carries the concurrent D-521/D-523 act/facade and D-524 touch content). `drama-seed --check` validates 961 entries. The dev DB's operator-edited `char.becky` active row (Operator v8, adoration Compare, no husbandReference) was migrated to Operator v9 by adding `"husbandReference":"None"` to its standing profile and both options (payload hash `138f007fa483a8aecc04870491ea719926d0ddd444e5cc4d5c289cd52cadcc22`; old/new payload, `insert-v9.sql`, `retire-previous.sql`, `migration-notes.txt` in `artifacts/d525-becky-operator-migration-20261221/`). Seed: first run `upgraded=12 skippedOperatorEdited=2 unchanged=947 pack=drama-core@1.9.178`; after the concurrent re-manifest, `unchanged=959 skippedOperatorEdited=2 pack=drama-core@1.9.178 hash=bec337...`. The two skipped rows are the migrated `char.becky` and the operator-edited Party ScenarioSetup. Active profiles verified: both Deans husbandReference Compare, all other characters None; char.becky active v9 reads adoration Compare + husbandReference None.

**Tests [test].** New `SpeechHusbandReferenceRulesTests`; rewritten/extended `SpeechBandsTests` (every band, the other-man-only bullet, wife/husband no bullet, non-other role over-ceiling failure, composition rule); `DialoguePlannerTests` (independent activation, shared floor, none never references); `SpeechModeFactTests` (`husbandReference` roundtrip, missing arg fails by name); `DramaScenePromptBuilderTests.TheSpeechSection*` (the fourth bullet for the other man, wife/husband absent, budget with the other man's Claim active and three speakers, and `TheSpeechSection_CarriesEveryIndividualSpeechSettingIntoThePrompt` — every V/X/adoration/husband-reference band through the actual SPEECH section); `GenesisSpeechProfileTests` (other-man Compare accepted at genesis, wife band fails by name, old profile missing the field fails deserialization); `DramaSessionCreationTests` (other-man offer/pin validation, UI source assertions); `PayloadSchemaValidatorTests` (missing/unknown `husbandReference`); `CharacterDefinitionConverterTests`; `DramaGenesisPresetChangeTests`; `DramaStepOrchestratorTests`; `WatcherPovContractTests`. Targeted union **170/170** (speech/planner/prompt/session/genesis/creation/converter/orchestrator/watcher); pack validity/catalog **12/12**; schema/editor union **96 passed / 1 pre-existing red** (`PurposeBuiltEditorWiringTests.EngineCap_ReadsTheEngineEntry_AndReportsAbsenceWithoutSubstituting`: the fixture EngineSettings lacks D-513's `advanceResponse`, unrelated). Build 0 errors. No harness, publish/restart, or full suite.

**Open/acceptance.** Rebuild/re-seed the app to `drama-core@1.9.178` and start a **new** operator session (old sessions carrying the old `speech-mode` fact without `husbandReference` fail by name). Expected: on an other-man speech beat with the active Compare/Claim band, the scene SPEECH section contains "Husband reference (Compare/Claim, active)" with the aloud comparison/use-against-husband instruction naming the cast; the wife's line carries no separate Husband-reference bullet (her Claim still reads Cock adoration); the Character Definition editor shows a Husband reference field under Speech profile and in each speech option; the create page shows the "Husband reference" select only for the other-man cast member; the genesis review shows the drawn band. Dean's standing profile is Compare; the operator-edited Becky row is adoration Compare + husband reference None.

## 14. Facade voice (D-568) — covered-facade encounters speak in two layers

**Concept (operator, 2026-12-25).** A covered facade (people nearby; the pair doing the act behind cover) must not carry private-room dirty talk at conversation volume. The pair pretend to hold a normal conversation and interleave minimal dirty talk, whispered; breath and body sound carry the act alongside them. Rulings R1–R8 (rev. 3, review-clarified) are recorded in `DECISIONS.md` and the plan ([D568-FACADE-VOICE-CONVERSATION-PLAN.md](D568-FACADE-VOICE-CONVERSATION-PLAN.md)).

**The two spoken layers.**
- **Layer A — the conversation (R1):** an ordinary conversation at the character's own **normal volume** — deniable small talk about the surroundings (party, drinks, music, cards, the husband's nearness), never the act. The conversation *is* the added cover, so the vocal band is **not** lowered; the V band stays at its unclimbed baseline and its vocabulary is clamped to the authored conversation ceiling (`facadeConversationCeiling: 1`), ordinary-surroundings subject only.
- **Layer B — whispered dirty talk (R2/R3/R4):** minimal dirty talk about the act, **whispered**, interleaved with the conversation — a second spoken layer, not a replacement. Vocabulary X2 (body and act named plainly, but whispered; the character's `ExplicitMax` and the rung ceiling may lower it), amount **at most 2 fragments per speaker per beat** (authored ceiling `facadeWhisperAmount: 2`, not a quota, independent of the X range; zero at V0 or X0), never sustained talk. Nothing explicit is spoken at conversation volume.
- Line-Once applies to both layers; adoration and husband-reference allowances are inactive under facade voice.

**The non-spoken channel (R7).** Breath, caught breath, body sound and the prose carry the act's weight at the authored intensity (`facadeNonSpokenIntensity: 2`), including for a V0 speaker. It is not a quoted line.

**Live-cover release (R6).** Facade voice is active only while the facade-scoped cover holds (`FacadeCover.IsFacadeScopedCover`, not the broader `HasCoverInForce`): leaving cover restores the ordinary D-437 climb from the same baseline; retaking facade cover can resume it. An ordinary private-room cover is not facade cover and does not restart it. This replaces the earlier "for the rest of the encounter" wording.

**Participant scope (R8).** The wife + every bound other man (including joiners); the husband only when bound and `HusbandRole.Participant`. Outsider/known-watcher husbands and background roles keep ordinary speech. Scope is covered facades only (frame Public + Covered, the D-549 reading; R5) — Exposed public facades are unchanged.

**Supersessions.** Rev. 1's vocal cap (V1) and whisper manner clause are superseded (Layer A holds the normal band). Rev. 2's "nothing explicit is ever spoken" is superseded by "nothing explicit is spoken **at conversation volume**" — Layer B whispers the act plainly at X2.
