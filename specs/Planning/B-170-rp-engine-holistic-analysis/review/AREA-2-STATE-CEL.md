# AREA 2 OF 8 - SOCIAL STATE AND CEL (read-only conformance review)

| Item | Value |
|---|---|
| Area | 2 of 8: social state + CEL |
| Spec | `ARCHITECTURE-V2.md` §9 core contracts (353-399), §9.1 CEL requirements (401-418), §10 social-state model (420-444), §3 invariants (163-185), A-38..A-42 (126-131), A-40 (128), A-47 (135), D-06 (65); `DATA-MODEL.md` §3.2 payloads (296-499), §4 agents/dyads/couples (501-554), §5 dimension registry + CEL (556-672), §6 runtime state (674-706); `B-193 DESIGN-SPEC.md` §3 dimensions (83-170) |
| Code | `DreamGenClone.Domain/RolePlay/Drama/` (`State/`, `Cel/`, `Journal/`, `Social/`, `Catalog/`), `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/`, `DreamGenClone.Web/Application/RolePlay/Drama/` |
| Journal evidence | Session A `4b0f8da4-51d2-4cd6-bd8c-8a6944590221` (12 committed steps, 2026-11-09/10), Session B `0e20bdc6-70a8-424e-b918-5eeaabca1a8b` (30 committed steps, 2026-11-08). Dev DB `DreamGenClone.Web/data/dreamgenclone.dev.db`, read-only SELECTs only, via `dotnet run --project DreamGenClone.DbQuery --no-build -- sql <file>`. No repo, test, content or DB file was modified. |
| Method | One verdict per normative statement. Every finding carries a spec citation and a code-or-journal citation. Journal evidence preferred; catalog rows (DB) are treated as persisted content evidence. |
| Date | 2026-11-09 |

Actors in the journal: wife `4a3e7417...` (Becky), husband `e5043e83...` (Ken), other man `a9e0782a...` (Dean); 4 background agents.

**Verdicts at a glance: 18 findings - 1 new S1 (A2-01) plus 2 S1 corroborations owned by other areas (A2-03 = AREA-3 F-3-02, A2-04 = AREA-4 F-01), 2 S2, 13 S3; 22 CONFORMANT statements; 7 operator questions.** The new S1 is a theme stage cursor persisted as facts and read by eligibility (violates A-38/I-18); the reason-track mechanism is frozen (S2).

---

## 1. Findings

| ID | Sev | Verdict | Normative statement | Consequence |
|---|---|---|---|---|
| A2-01 | **S1** | IMPLEMENTATION BUG | A-38 (126) / I-18 (184) / A-40 (128) / D-06 (65): no state records a stage, phase or cursor; nothing becomes eligible because of one | 36 storylets are gated on the previous stage's `theme-step` fact, so every theme plays a fixed 5-stage ladder (spark/pattern/risk/peak/after) that cannot reorder or skip. Only the first two stages were ever reached in 30 steps. |
| A2-02 | S2 | IMPLEMENTATION GAP | §10 (435) "Reason tracks with CEL entry and progress rules"; DATA-MODEL 3.2 `ReasonDefinition` (354-360); A-40 (128) pressure is character state | Nothing after genesis evaluates `exit`/`progress`/`driftPerHour`/`crossingSupport` (the `entry` predicate is evaluated once at genesis). In both sessions all 4 reason tracks sit at progress `0`, active `1` from genesis to the last step, and 0 storylets read `reason(...)`. Neglect never accumulates. |
| A2-03 | **S1** (corroborates AREA-3 F-3-02) | IMPLEMENTATION GAP | A-42 (130), §11.12 (488-490), §7 stage 12 (280): completion = timeline end **or** every active arc instance resting in a basin | `DramaState.Completion` is never written from basins; `CompletionCheck.Evaluate` returns `None` unless the timeline ended (`CompletionCheck.cs:86-96`). Session A has `arc.affair` resting in basin `recommits` at step 12 and stays `Running`. |
| A2-04 | **S1** (corroborates AREA-4 F-01) | IMPLEMENTATION BUG | §12.1 (507): Private = "The author only"; §10 (443): influence "applies only to agents that perceive the fact" | A Private fact now has every agent its args name as a perceiver, so it can land in another character's belief. Session A step 6 `lied(a=wife,b=husband)` (Private) produces the husband's belief; session B (before the change) has 0 beliefs in 30 steps. |
| A2-05 | S2 | IMPLEMENTATION GAP | §9.1 (407-408) "Every numeric path is declared in the dimension registry (catalog kind `DimensionDefinition`: owner type, range, clamp rule)"; I-02 (168) | The runtime registry is the hard-coded `DimensionRegistry`; `CatalogValidator` explicitly skips `DimensionDefinition` (`CatalogValidator.cs:72-75`) and resolves bounds via the hard-coded specs (839-851). No runtime path reads them: operator edits to a range, clamp or overflow have no effect. |
| A2-06 | S3 | IMPLEMENTATION GAP | §9.1 (412-413): functions `min, max, clamp, abs, exists, count, sum, since` | `sum` is not implemented (`CelEvaluator.cs:254-355`, `CelTypeChecker.cs:19-25`); any catalog entry using it fails V-001 "unknown function". DATA-MODEL 5.4 also omits it, so the two specs disagree. |
| A2-07 | S3 | IMPLEMENTATION GAP | §9.1 (414-415): effects `set, add, believe, fact, milestone, cooldown`; DATA-MODEL 5.5 (640-648) adds `move` | `move_to(agent, targetAgent)` is an extra effect in code (`CelEffects.cs:94-96, 277-304`) used by 4 content entries (`world.gather`, `om.opportunity`, `theme.brief-disappearance.spark/after`). No spec defines it; §25 change control was not followed. |
| A2-08 | S3 | IMPLEMENTATION BUG | DATA-MODEL 5.1 (564) `location.privacy` comes from the scenario setup; §5.5 effects; V-010 | `set/add(location(x).privacy, ...)` passes validation (`DimensionRegistry.ResolveNumericSpec` allows the `location` root, `:82`; `CelEffects.ResolveTarget:368-372`) but the committer rejects it (`StateCommitter.cs:522-524`). A valid edit becomes a step failure. |
| A2-09 | S3 | IMPLEMENTATION GAP | V-003 (661), §9.1 (405): `arc(...)` readable by arc recognizers **and closing storylets** | `AllowArc` permits only `CelContextKind.ArcRecognizer` (`CelTypeChecker.cs:320-321`); a closing storylet that reads `arc(...)` fails V-003. Latent (0 uses). |
| A2-10 | S3 | IMPLEMENTATION GAP | V-003 (661), §9.1 (410): `recent.*` only in a storylet's `Interest` | `AllowsRecent` permits the whole `Storylet` context and `FactTypeEffects` (`CelTypeChecker.cs:317-318`; one context for every storylet field, `CatalogValidator.cs:187`). A precondition may read the beat-rhythm window, the loophole AREA-3 F-3-13 walks. Latent (0 uses). |
| A2-11 | S3 | IMPLEMENTATION GAP | DATA-MODEL 3.2 (299-309) `DimensionDefinition`: `symmetric` required on Dyad; `writableBy` is the validator scope; §5.1 read-only `world.clock.*`/`session.*` | Seeded payloads are wrong: the 4 symmetric dyad dims are written `symmetric:false` (`DimensionDefinitionConverter.cs:45-48` vs B-193 §3.2:148-151); Couple and Session are written `symmetric:true` (`:52,63`); every read-only root lists `Effect` in `writableBy` (`:83`); `world.clock.minute` is bounded 0-100 although the party spans 960 minutes. Inert today only because of A2-05; the editors and reviews show false data. |
| A2-12 | S3 | IMPLEMENTATION GAP | DATA-MODEL 3.2 (313) `outcomeClass` "required when LoadBearing"; §14 (557-561) load-bearing = the outcome classes | `advance-refused` is `Texture` with `outcomeClass: Crossing` (DB row; source `CONTENT-S2.md` §3.2). It records the refuse outcome (legitimate as a milestone source - `arc.affair` milestone `refused` reads it) but as Texture it can never be extraction-confirmed, and 73 storylets append one per refusal, never pruned. |
| A2-13 | S3 | IMPLEMENTATION GAP | DATA-MODEL 6.3 (701-706): args are `string|decimal`; V-002 (660) type mismatch fails at import | `fact('x', {flag: exists(...)})` passes catalog validation (the type checker infers the object literal but never compares it to the `FactType` schema) and then throws `DRAMA-CFG-002` at commit (`FactArgs.Require`, `CelEffects.ApplyFact:178`). A content error becomes a mid-session step failure. |
| A2-14 | S3 | IMPLEMENTATION GAP | A-07 (93) "confidence, level 0..2, pretence"; DATA-MODEL 5.5 (644) `pretence: 'None'` | `believe` takes `level`/`pretence` as free values (`CelEffects.ApplyBelieve:136-157`); level is not bounded to 0..2 and pretence has no vocabulary. Both sessions persist `pretence: ""` where the data model names `'None'`; every belief has confidence `0.7`, level `2`, value `true` - the model has no revision path in play. |
| A2-15 | S3 | DESIGN GAP (doc) | DATA-MODEL 4.4 (540-551) SessionSettings, 3.2 (321-344) Storylet, 3.2 (387) envelope | The engine persists three fields the frozen data model does not describe: `SessionSettings.Granularity` (`SessionSettings.cs:29`, a C# literal default - I-01), `Storylet.Duration`/`Gap` (`Storylet.cs:84-85`), and a fraction-based intensity envelope (`TimeframeProfile.cs:12`). They are specified only in `TIME-TEMPO-GRANULARITY.md`, which is not in ARCHITECTURE-V2's authority list. |
| A2-16 | S3 | DESIGN GAP | DATA-MODEL 6.1 (689) `cooldowns: { untilMinute?, untilStep? }`; §9 (363) `Cooldown {Steps, Scope}` | The spec never defines the window convention. The code (changed in the last two days) writes `UntilStep = S + N + 1` in both the declared and the effect form (`StateCommitter.cs:340-348`, `CelEffects.cs:249-255`), so "N steps" blocks the next N steps. Internally consistent; unverifiable against the spec. |
| A2-17 | S3 | IMPLEMENTATION BUG | DATA-MODEL 4.2 (522): directed dims are per ordered pair, symmetric dims under the ordinal-sorted key | `RequireDyad` falls back to the reversed key for **every** dimension (`StateCelView.cs:296-311`), so a missing directed row silently answers with the other direction's value; the state carries no per-dimension symmetric flag, so the fallback is also what hides A2-11's symmetric data. Latent (both directions seeded). |
| A2-18 | S3 | UNDETERMINED | §20 (693-694): `DramaFacts` and `DramaBeliefs` are rebuildable projections | Both projection tables are empty while snapshots carry 23 facts and 4 beliefs (session A step 12). §20 is outside this review's scope, so the verdict is "not built or not exercised"; needs the persistence pass to judge. |

Counts: **S1 = 1 new** (A2-01) **+ 2 corroborations** (A2-03 = AREA-3 F-3-02, A2-04 = AREA-4 F-01), **S2 = 2** (A2-02, A2-05), **S3 = 13** (A2-06..A2-18). Cross-area references are not double-counted in the totals.

### 1.1 S1 detail

**A2-01 - a theme stage cursor is persisted as facts and read by eligibility (S1, IMPLEMENTATION BUG).**

*Spec.* A-38 (126): "**Arcs observe; they never steer.** No state records a session's position on an arc - no stage, phase, or cursor." I-18 (184): "Nothing becomes eligible, decided, or more intense because of an arc position, a step or turn count, or a threshold gate." A-40 (128): "Counters and thresholds are never causes ... counters may only suppress repetition (cooldowns)." D-06 (65) retires "the 6-phase scaffold, gates, theme machine". §24 (769) names this exact risk: "A script re-enters under new names (stages, beat chains, timers, phase prose in contracts)".

*Code.* The theme content is generated from the legacy phase-guidance rows (BuildUp, Committed, Approaching, Climax, Reset): `ThemeStoryletConverter.cs:23` (`ExpectedPhases`), and every stage after the first carries a precondition that the previous stage's fact exists:

- `ThemeStoryletConverter.Preconditions` `:234-247` - `location and (state) and exists(fact('theme-step', {a: wife, b: other, theme: '<family>', code: '<previous stage>'}))`
- `ThemeStoryletConverter.Effects` `:249-255` - the stage commits `fact('theme-step', {..., code: '<stage>'}, channel: 'Private')`
- `KnowledgeFactTypeConverter.cs:87` defines `theme-step` (DB row: Texture, outcomeClass Crossing, args `a,b,theme,code`).

*Content/DB.* 144 distinct storylets; **36** (9 families x 4 later stages) gate on a prior `theme-step`; the family names are the retired themes (`theme.public-facade`, `theme.stag-vixen`, `theme.wife-reawakening`, ...). Example: `content/drama/Storylet/theme.public-facade.pattern.md:19` has `preconditions: "... and exists(fact('theme-step', {a: wife, b: other, theme: 'public-facade', code: 'spark'}))"`.

*Journal.* Session B commits `theme-step` facts `{theme: public-facade-exhibition, code: spark}` at clock 109 (step 6), `{theme: wife-reawakening, code: spark}` at clock 338 (step 17), and `{theme: public-facade-exhibition, code: pattern}` at clock 542 (step 28). The ladder is live; the second stage arrived 22 steps after the first.

*Player-visible consequence.* Every family's five beats are a fixed stage ladder: `pattern` cannot happen before `spark`, `risk` before `pattern`, and a stage cannot be skipped even when the state supports it. The story is a beat sheet again, exactly the round-4c regression A-38/I-18 exist to prevent; two themes ran in parallel in one session because both ladders were open, and neither advanced past its second stage.

**A2-03 - completion is never written from basins (S1, IMPLEMENTATION GAP).**

*Spec.* A-42 (130): "Completion = timeline end, **or every active arc instance resting in a basin**; the basins pick the closing storylet." §11.12 (488-490) and §7 stage 12 (280) say the same. `DramaState.Completion` (DATA-MODEL 6.1:692) is the record.

*Code.* `CompletionCheck.Evaluate` `:86-96`: if `!timelineEnded` it returns `None` unconditionally; the basins are only consulted after the timeline ended. `StateCommitter.cs:357-370` sets `completion = input.State.Completion` (never a new record) and the comment states the change: "an arc reaching a basin closes THAT ARC, not the story". `ArcRecognizer.AllInBasins` is still computed and never consumed.

*Journal.* Session A step 12: `arc.affair` bindings `{husband, other, wife}`, `episode 1`, `milestones {lie, recommitment, refused}`, `basin: "recommits"`; `DramaSessions.Status = Running` at step 12 (and B stays Running at step 30). `Completion` is null in all 44 snapshots of both sessions.

*Consequence.* A resolved affair never produces its ending; the session runs on until the 960-minute span expires (and per AREA-3 F-3-02, a timeline end with no basin throws). The operator's "several endings" repertoire is unreachable from the state.

**A2-04 - a Private fact is perceived by every agent it names (S1, IMPLEMENTATION BUG).**

*Spec.* §12.1 (507) "Private - The author only"; §10 (443) influence "apply only to agents that perceive the fact (belief update first, influence second)"; DATA-MODEL 6.3 (704) gives `Fact` no author, but `ExtractedFact.AgentId` knows the author at commit time.

*Code.* `StateCommitter.Perceivers` `:656-684`: `case FactChannels.Private: return NamedAgents(input, fact)` - every string arg equal to a known agent id. The comment says it mirrors the view builder, and it does (`ViewBuilder.cs:419-425`, `ArgsNameAgent`). The change is in the working tree (the diff removes the `fact.Channel == FactChannels.Private` skip).

*Journal.* Session A: step 6 commits `lied(a=wife,b=husband)` Private with provenance Engine (from `wife.conceal` "lands"); by step 12 the husband's belief map holds `lied(a=4a3e...,b=e504...)` at confidence 0.7, level 2. Session B (2026-11-08, written the day before this change) has **0 beliefs at every one of its 31 snapshots** despite `told`, `asked`, `hides-knows`, `intimacy-step` facts - every disclosure in the pack is Private, so the belief model was entirely dead.

*Consequence.* The husband receives a belief that he was lied to without a noticing check, so the concealment beat cannot hold and the discovery arc starts pre-collapsed; before the change no character could form a belief at all. AREA-4 owns the channel rule (F-01); from the state model's side the artifact is the wrong belief holder, and the fix needs the author persisted (question Q2).

### 1.2 S2 detail

**A2-02 - the reason tracks are frozen (S2, IMPLEMENTATION GAP).**

*Spec.* §10 (435) "W9 reasons - Reason tracks with CEL entry and progress rules"; DATA-MODEL 3.2 `ReasonDefinition` (354-360) `entry`, `exit`, `progress[]`, `driftPerHour`, `crossingSupport` "read by crossing propensities while active"; §4 (200) "Reason tracks; crossing checks require an active reason"; A-40 (128) "pressure is bounded character state ... driven by drift rules".

*Code.* `ReasonDefinition` appears only in the catalog validators (`CatalogValidator.cs:244-261`, `PayloadSchemaValidator.cs:394-408`), the editors (`DramaKindDescriptors.cs:236-253`), the converters, and genesis (`GenesisDraftBuilder.cs:1259` uses `definition.Entry` once to set `Active`). Nothing evaluates `Exit`, `Progress`, `DriftPerHour` or `CrossingSupport`; the only runtime writer of a reason is a raw `add(reason(...).progress, n)` effect, and no content contains one. Reads exist (`StateCelView.ReasonValue:100-113`).

*Journal.* Session A and B, last snapshot: `reason.connection`, `reason.curiosity`, `reason.neglect`, `reason.revenge` for the wife, all `progress: 0`, `active: true`. Zero storylets reference `reason(...)`; zero crossing propensities reference a reason.

*Consequence.* The wife's neglect, her connection to the other man and her curiosity never grow, so every crossing check that should depend on a reason is blind to it; all four reasons read "active" at once, so a future content rule on `.active` would fire for all of them. (AREA-3 F-3-06 separately records the missing hysteresis; this finding is the whole mechanism, not just the latch.)

**A2-05 - the catalog dimension registry is inert (S2, IMPLEMENTATION GAP).**

*Spec.* §9.1 (407-408): "Every numeric path is declared in the dimension registry (catalog kind `DimensionDefinition`: owner type, range, clamp rule). Unknown paths and type mismatches fail at import and at session start." I-02 (168) "Config is data."

*Code.* `DimensionRegistry` is a hard-coded `HashSet` of agent/dyad paths plus `Resolve`/`ResolveNumericSpec` returning a constant `NumericSpec(0, 100, 2, Clamp)` (`DimensionRegistry.cs:17-35, 48-87`). `CatalogValidator` indexes `DimensionDefinition` "nowhere: no cross-entry rule reads these kinds" (`:72-75`) and resolves preset/role ranges and writable paths through the hard-coded registry (`:839-851`). `CelEffects` receives `DimensionRegistry.ResolveNumericSpec` from every caller (`StateCommitter.cs:151,189,241,247`, `DriftApplier.cs:128`, `DeltaPaths.cs:56`), and genesis clamps through it too (`GenesisValidator.cs:218`, `GenesisDraftBuilder.cs:529`).

*Journal/DB.* 61 `DimensionDefinition` rows exist and are validated for shape; an operator edit to `agent.affect.arousal` (min/max/overflow/writableBy) changes nothing in play, and a new dimension cannot be added without a code change. The two seeded errors that this hides: `world.clock.minute` declared 0-100 while the journal clock reaches 576-780, and `session.crossingPropensityScale` declared 0-100 while the session stores 1.0.

*Consequence.* The player gets whatever the C# constants say, never the operator's configuration; the guided editor's dimension screen edits data no runtime reads.

---

## 2. State model vs the specified model (question-by-question)

Persisted state is compared with DATA-MODEL 6.1 (the frozen contract; A-47/O-19 make it authoritative over §9's provisional `AgentState`/`DyadState`).

| Element | Spec | Persisted (journal) | Verdict |
|---|---|---|---|
| Agents | AgentRuntime: role, control, principal, displayName, characterDefinitionId, locationId, dims, enums, desires, fantasies, limits, attractions, traitTags (DM 4.1:505-513) | 7 agents; 30-32 dims each; 1-2 desires, 1-2 attractions; `enums {}`; `limits []` (every `CharacterDefinition` declares `hardLimits: []`, so empty is faithful) | CONFORMANT (fields); limits empty is a content fact |
| Dyads | DyadRuntime: a, b, originTypeId, dims; directed dims per `a|b`, symmetric dims under the ordinal-sorted key (DM 4.2:521-528) | 6 dyads = both directions of 3 pairs; directed dims in both; `familiarity/access/friction/stakes` only under the ordered key (wife/other: access 78.72, familiarity 56.43, stakes 81.68; the reverse row has none) | CONFORMANT |
| Couples | CoupleRuntime: a, b, type, frequency, variety, initiativeBalance, satisfaction per partner (DM 4.2:525-527) | 1 couple, `routine`, 49.74 / 18.88 / 41.56, satisfaction wife 40.58, husband 46.07 | CONFORMANT |
| Beliefs | holder, propositionKey, believedValue, confidence, level 0..2, aboutAgentId?, pretence, sourceFactId? (DM 4.3:534; A-07:93) | 4 rows in A: holder + proposition key (`asked(a=...,b=...)`), value true, confidence 0.7, level 2, about null, pretence "", source null | CONFORMANT shape; nulls/pretence are A2-14, holder is A2-04 |
| Facts | factId, factTypeId, args string/decimal, provenance, channel, truth, clockMinute, stepIndex, isMilestone, plannedCheckId?, evidenceSpan? (DM 6.3:701-706) | A/12: 23 facts, provenance Genesis/Prose/Engine, channels Backstory/Public/Private, truth true, clock and step populated; B: 41 facts | CONFORMANT (boolean args correctly rejected - see §3) |
| Arcs | instanceId, recognizerId, bindings, episode, milestones, basin? (DM 4.3:535); **no stage** (A-38) | A/12: `arc.affair` episode 1, milestones map, basin `recommits`; `arc.discovery` no basin | CONFORMANT for the arc instance itself (A2-01 is a second, parallel cursor in facts) |
| Cooldowns | `{untilMinute?, untilStep?}` (DM 6.1:689) | A/12: 8 keys `storylet:<id>`, all `untilStep`; e.g. a 1-step cooldown committed at step 6 reads 8 | CONFORMANT mechanism; window convention A2-16 |
| RNG | named streams `genesis.sample`, `genesis.click`, `director.select`, `director.tiebreak`, `checks`, `noticing`, `world.jitter`, `schedule` (DM 6.2:697-699) | exactly those 6 (schedule is S5): checks 11, director.select 11, director.tiebreak 209, genesis.click 4, genesis.sample 198, world.jitter 12 in A | CONFORMANT |
| Clock | `clock: { minute: int }` (DM 6.1:681) | minute 0 at genesis, 191 at A/12, 576 at B/30; `world.clock.hour` = minute/60, so hour is elapsed-since-start, not hour-of-day | CONFORMANT shape; CEL semantics noted in Q6 |
| Reasons | ReasonTrack agentId/reasonId/progress/active (DM 4.3:533) | A and B: 4 tracks, progress 0, active true | IMPLEMENTATION GAP (A2-02) |
| completion | `completion?: { basins, closingStoryletId }` (DM 6.1:692) | null in all 44 snapshots | IMPLEMENTATION GAP (A2-03): never written |
| arrangement | `arrangement: string` | "none" | CONFORMANT |
| Intentions | derived per step, not state (A-39; §10:425); journaled in `DramaSteps.IntentionsJson` | derived by `IntentionCalculator` with one binding (own state only), not in the state record | CONFORMANT |

**Dimensions vs §10 / B-193 §3.** The registry and the content have **no invented dimensions and no missing B-193 dimension**: 38 agent paths (needs 6 incl. `need.security`, dispositions 20, drives 2, `sex.libido`, affect 7, circ 2), 13 dyad paths (the 9 directed + the 4 symmetric), 4 couple intimacy items, and the DATA-MODEL 5.1 pseudo-paths (`location.privacy`, `world.clock.minute/hour/day`, `session.crossingPropensityScale/tendencyInfluence`, `reason(...).progress/active`, `belief(...).confidence/level/value`, `recent.*`, `arc(...)`). S3-marked dimensions are seeded alongside S2 ones, which is permitted. The scaling rule is "0-100, 2dp, Clamp" for all, applied by `RoundAndBound` (`CelEffects.cs:379-403`), and repeated adds to one path are summed before clamping (`DeltaPaths.Merge:65-108`). The defects are the registry's authority (A2-05) and the payload data (A2-11), not coverage.

**State the design requires that is not persisted at all.** `Belief.AboutAgentId` and `SourceFactId` are never written (`StateCommitter.cs:543-551` passes null; `BeliefUpdate` has no such fields) - AREA-4 F-08 already rates this S2. The fact author (`ExtractedFact.AgentId`) is known at commit and dropped (`DramaStepOrchestrator.cs:1280-1291`), which is the root of A2-04. `Completion` is declared and never written (A2-03). Nothing else in DATA-MODEL 6.1 is missing.

---

## 3. CONFORMANT statements (so the next pass does not re-audit them)

1. **Agent record shape** - `SocialModels.cs:11-25` matches DATA-MODEL 4.1 field for field; journal 7 agents with dims/enums/desires/fantasies/limits/attractions/traitTags.
2. **Dyad record + symmetric storage** - `SocialModels.cs:31-35`; `GenesisInput.cs:52-63` (9 directed, 4 symmetric); `GenesisStateBuilder.BuildDyads:125-175` merges the symmetric dims into the ordinal-sorted key and keeps the directed ones per direction; journal confirms.
3. **Couple record** - `SocialModels.cs:38-45`; per-partner satisfaction; `StateCelView.CoupleItem:70-98` reads `type/frequency/variety/initiativeBalance/satisfaction(partner)`.
4. **Belief record shape and level range representation** - `SocialModels.cs:55-63` (believedValue bool, confidence decimal, level int, pretence string, sourceFactId).
5. **ArcInstance has no stage/cursor** - `SocialModels.cs:66-72`; selection input carries no arcs (`StoryletSelector.cs:14-31` SelectionRequest; `StoryletSelector` reads only state/cooldowns/recent facts).
6. **Fact record shape and channels** - `DramaState.cs:18-29`, `StateCommitter.cs:780-789` (Public/Covert/Private/Backstory, the last per DATA-MODEL §7:713).
7. **Fact args are string|decimal only; boolean args are rejected** - DATA-MODEL 6.3 (704) and 3.2 (314: no Bool arg type); `FactArgs.TryNormalise:27-111` rejects True/False/Null/object, `Require` fails with `DRAMA-CFG-002` naming fact type, arg and source; `DramaState.NormaliseFactArgs:62-102` applies it to every fact read back from a journal; `StateCommitter` applies it at the commit boundary (`:120-121, 159-162`) and the extraction parser rejects wrong-kinded args per declared `FactArgType` (`ExtractedFact.cs:293-411`) and discards rather than fails (`:515-554`). **The last two days' boolean-arg rejection is conformant** (and the old code's silent pass-through was the bug).
8. **Fact provenance vocabulary** - `FactProvenance` Engine/Prose/Operator (`ExtractedFact.cs:27-37`) + Genesis/Backstory from `GenesisStateBuilder.BuildFacts:90-123`; journal shows Genesis/Prose/Engine only, each on the right fact.
9. **Texture vs load-bearing fact types** - `FactType.Category` (DM 3.2:312); the extraction parser accepts only `LoadBearing` types (`ExtractedFact.cs:426-444`); DB has 107 LoadBearing / 56 Texture.
10. **`plannedCheckId` and `evidenceSpan` are persisted** - `Fact` fields; `DramaStepOrchestrator.cs:1274-1291`; DB columns; `FactReconciler` validates the claimed check against the plan (`:72-83`).
11. **Cooldown storage and read/write agreement** - `Cooldown(UntilMinute, UntilStep)`, `CooldownKeys.For` implements Storylet/Binding/tag scopes (`PlanRecords.cs:110-147`), commit writes and `StoryletSelector.EvaluateCooldowns:646-684` reads the same keys; the effect form writes the same shape (`CelEffects.cs:221-258`).
12. **RNG stream names and next-index semantics** - `RandomStreams`/journal; `Compose` advances each stream to `max(index+1)` (`StateCommitter.cs:560-568`); genesis carries its draws forward (`GenesisStateBuilder.BuildRng:205-217`); no extra stream exists.
13. **Clock persistence** - `WorldClock(Minute)`, advanced once per step; `world.clock.*` is read-only in CEL (`DimensionRegistry.IsReadOnlyRoot`, `CelTypeChecker.CheckWrite:256-269`).
14. **CEL path taxonomy** - all roots `agent/dyad/couple/reason/belief/location/world/session/cast/recent/arc` resolve through the type checker (`CelTypeChecker.cs:14-17, 308-312`); no cursor path exists (no step/turn/phase/arc-position path in `DimensionRegistry.Resolve:48-66`) - I-18's static requirement holds here.
15. **CEL equality across types** - `RequireCompatible`/`TypesCompatible` reject Number-vs-String (and only allow Enum/String) (`CelTypeChecker.cs:384-393`), matching the typed-paths rule; `ValuesEqual` is type-strict at runtime (`CelEvaluator.cs:625-644`).
16. **CEL functions of DATA-MODEL 5.4** - `min`, `max`, `clamp`, `abs`, `exists`, `count`, `since`, `together`, `alone`, `sees`, `present`, `spouse`, `married`, `overlap`, `has`, `fact` are all implemented and typed (`CelEvaluator.cs:254-356`, `CelFunctions.cs`); `spouse()` of an unmarried agent and division by zero raise `DRAMA-CEL-003` (5.4:633).
17. **`since` requires an explicit `none:`** - V-009 at import (`CelTypeChecker.CheckSince:241-254`) and at evaluation (`CelEvaluator.cs:292-302`); the seeded drift rules pass it (`drift.need.attention` etc.).
18. **Fact pattern matching** - `fact('type', {args})` with unspecified args matching anything (`StateCelView.QueryFacts:187-216`); proposition keys are `<factTypeId>(arg=value,...)` in ordinal name order (`CelFunctions.PropositionKey:205-229`), verified by the journal keys (`asked(a=...,b=...)` with the lower GUID first).
19. **Effects `set/add` clamp per the registry and round to 2dp** - `RoundAndBound` (Clamp or Reject per spec, `CelEffects.cs:379-403`); `add` is relative to the pre-step value and repeated adds on one path are summed, not overwritten (`DeltaPaths.Merge:65-108`) - the content's `forbidden-touch` adds (+1, +1, +2, +3 libido) and the `affect` drift both rely on this.
20. **Commit order** - effects (storylet, then committed outcome branches) -> extraction facts -> fact-type effects -> per-perceiver belief then influence -> declared milestones -> arc recognition -> cooldowns (`StateCommitter.cs:133-355`), matching §7 stage 10 and §10's "belief update first, influence second".
21. **Genesis seeding** - backstory facts at step 0 with `Channel=Backstory`, `Provenance=Genesis|Scenario|Operator` (journal: 3 facts, `otherman-charmer`, `husband-neglect-felt`, `guilt-recommitment`), symmetric split, rng continuation, arrangement, and 4 reason tracks (DATA-MODEL §7:710-713).
22. **Intentions are derived, not persisted, and read only the initiator's own state** - `IntentionCalculator` evaluates with exactly one binding and fails `DRAMA-CEL-003` on any other accessor (`:66-192`), matching A-39/§10:425; the journal records them in `DramaSteps.IntentionsJson` (A-25 observability).

---

## 4. Operator questions (DESIGN GAPs and one policy call)

**Q1 - Theme stages: delete the ladder or amend the invariants?** A2-01 persists a 5-stage cursor per theme and 36 storylets read it, and `ISSUES.md` records this as the intended "Resolution 2026-11-08 (themes)". Options: (a) delete the `theme-step` precondition chain and let the five situations compete on state (keeps I-18/A-38 intact; themes become tendencies only); (b) keep the chain and amend A-38/I-18 to allow authored situation chains (the spec then loses its "no script" guarantee); (c) keep the facts as observation only and remove them from every precondition (arcs/recognizers may read them). Consequence of (a): sessions must find their own order; of (b): the headless no-script gate must be rewritten to allow it.

**Q2 - What does "Private" mean for an engine-committed fact?** A2-04/AREA-4 F-01: §12.1 says "the author only", but `Fact` has no author and the engine uses "every agent its args name". Options: (a) persist the extraction author (`ExtractedFact.AgentId`) and give the belief only to it; (b) define Private as the named participants and amend §12.1; (c) make participant-sharing disclosures Covert and reserve Private for interiority. Consequence: (a) restores secrecy but the wife would no longer learn what the husband said privately; (c) requires re-tagging disclosure fact types and giving covert actions to those beats.

**Q3 - Completion from basins.** A2-03: the code deliberately dropped "all arcs in a basin" (comment in `StateCommitter`/`CompletionCheck`). Options: (a) restore A-42 (a basin ends the story even mid-timeline, with an extend offer); (b) amend A-42 to "timeline end only", and give the ending an explicit operator trigger; (c) keep both and let the operator choose a "stop when the story resolves" session setting. Consequence: (a) sessions can end at 22:00 with three hours of authored night unused; (b) the O-15 ending repertoire is mostly unreachable.

**Q4 - Reasons.** A2-02: should the reason mechanism be built as designed (entry/exit hysteresis, progress from fact types, `driftPerHour`, `crossingSupport` folded into crossing propensities), or retired like `B-034`? The current state is the worst of both: four active reasons at progress 0 that nothing reads. Consequence of building it: crossing checks gain the plausibility signal §4 requires; of retiring it: `ReasonDefinition` and the four seeded tracks should be deleted so the inspector does not show a mechanism the engine ignores.

**Q5 - Dimension registry authority.** A2-05: should the runtime read `DimensionDefinition` (config is data, I-02) or should the catalog kind be deleted and the hard-coded registry be declared the registry? Consequence: reading the catalog makes range/clamp/overflow operator-editable (and requires the payloads of A2-11 to be corrected); deleting it removes 61 dead entries and the editor screen.

**Q6 - Story time vs wall time in CEL.** The party starts at 19:00 (`timeframe.the-party` `minuteOfDay: 1140`) and the clock is elapsed minutes, so `world.clock.hour` is 0-16 and content hard-codes offsets (`world.morning` requires `world.clock.minute >= 780`). Should CEL expose hour-of-day (from `TimeframeProfile.Start`) so a scenario's morning is expressible without a per-scenario constant? Consequence: new timeframes currently need hand-computed offsets, and a "morning" predicate silently means "780 minutes into this session".

**Q7 - Cooldown window convention.** A2-16: the last two days changed `steps: N` to block `S+1..S+N` (commit writes `S+N+1`). Is "N" the number of blocked steps (current), or the earliest allowed step (the old behaviour)? Both forms now agree, so this is a documentation decision; the consequence is only whether a seeded `steps: 1` cooldown means "not next step" or "next step is fine".

---

## 5. Adjacent findings handed to other areas (not counted here)

- AREA-3 F-3-02 (completion) - corroborated by the persisted `Completion` field being null in all 44 snapshots.
- AREA-3 F-3-03 (hard-coded `ChainMomentum` salience) - a sixth salience term, not CEL, not in §11.2; it also reads recent committed facts from the state, so it belongs to the director.
- AREA-3 F-3-12 (`arc(...)` in closings) and F-3-13 (`recent.*` scope) - I confirm both from the type checker (A2-09/A2-10).
- AREA-4 F-01 (Private perception) and F-08 (`AboutAgentId`/`SourceFactId` always null) - corroborated from the state side (A2-04, §2).
- Content observation: every seeded `intention.predicate` is trivially true (`agent(wife).need.attention >= 0`), so A-39's "eligible only while the initiator's intention holds" never excludes anything. That is a content gap (migration), not a code finding.
- Content observation: 73 storylets append an `advance-refused` fact per refusal and nothing prunes the fact list; it is the only source of the `refused` arc milestone.

---

## 6. Not reviewed in this area

§17 boundaries content, §18 editors, §20 persistence/compatibility, §21 inspector UI, §22 legacy cutover, §23 deferred, §24 risk, §25 change control (recorded, not judged). The Drama projections (`DramaFacts`/`DramaBeliefs`) are reported only as A2-18/UNDETERMINED because they fall under §20.
