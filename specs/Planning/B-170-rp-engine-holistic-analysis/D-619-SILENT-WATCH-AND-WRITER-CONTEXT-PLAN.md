# D-619 — the watch is silent: fact ownership, lie perception, and relationship context

**Session evidence:** `a598ae63-f080-4bed-971d-3f1f4a0a63ca`, step 3 `husband.watchful` (and the step-2
`world.join-the-party` writer prompt) `[journal]`.
**Status:** IMPLEMENTED (2026-12-31): code, content, pack `drama-core@2.0.44` and dev-DB seed landed; live new-session
acceptance owed. Targeted D-619/prompt/catalog/pack union 339/339; admission/session fixtures 64/64. Beat selection/D-613 is **out of scope** by
operator ruling ("leave the beat selection for now").
**Authority:** the operator's rulings in this conversation, recorded below; the session journal and the code/content
sites are the evidence. This page is a plan, not proof.

---

## 1. What the operator saw

Step 3 selected `husband.watchful` for Ken (`husband.observer`: voyeurism 70.19, attentiveness 81.97, jealousy 35.93,
assertiveness 58.3, conscience 87.91) `[journal: state; code: CharacterPreset/husband.observer.md]`.

The selected storylet's planned check was a **silent Private `noticed`**: Ken notices a sign, and the landing
contract says only "show Ken registering it" `[journal: PlanJson.checks; code: husband.watchful.md]`. The check landed
(propensity 0.71436855, draw 0.1359370787).

The page then had Ken ask **"Are you all right?"** and **"You're turning your ring."** `[journal: RendersJson step 3]`.
The extraction/reconciliation accepted `asked`, `lied` and `courted` as prose additions `[journal: VerificationJson step
3; DramaFacts step 3]`:

- `asked {a: Ken, b: Becky}` — the question.
- `lied {a: Becky, b: Ken}` — from "It's tight. The heat."
- `courted {a: Becky, b: Ken, what: "Dean holds her chair…"}` — the wrong actor pair for Dean's action.

The state then gave Ken the belief `lied(a=Becky, b=Ken)` at confidence 0.9, and the arcs recorded
`arc.affair` **`lie`** and `arc.discovery` **`suspicion` + `confrontation`** `[journal: DeltasJson.beliefs and arcs]`.
Ken's own private only says he suspects something is wrong.

The operator's reading is the ruling: **the watch is a quiet observer beat; a question belongs to a different beat;
the husband cannot know she is lying; only his suspicion should rise.**

The step-2/3 writer prompt also had **no relationship-origin context**: it described the cast, but not the seeded
`origin.wife-friend` (Becky/Dean old friends) or `origin.friends-husband` (Ken/Dean friends). Beat 2's summary said
"Introduced to Dean" and the prose said "longer than a stranger needed to"; beat 3 treated Dean as a familiar
table-mate but never used the origin `[journal: render requests step 2/3; seed dyads; RendersJson step 2]`.

---

## 2. Rulings recorded for this plan

1. **The watch is silent.** `husband.watchful` is observation, not questioning. A question, accusation, confrontation
   or spoken challenge belongs to `discovery.the-question` / `husband.confront`, not this storylet. Ken may notice and
   keep it to himself; he does not ask her about it.
2. **A lie does not inform its target.** A lie fact may record the lie for the liar/reader/arc, but it must not give
   the target `b` the belief that he was lied to. The target's suspicion is a separate fact (`noticed`/`suspected`), and
   his knowledge requires evidence, discovery, or being told. This is not about whether the lie concerns an affair; it
   is about the knowledge asymmetry.
3. **`asked` is storylet-owned, not prose-extracted.** The engine already has storylets that own the real question
   (`discovery.the-question`; `om.claim`/`om.claim.tender`/`om.proposition`; `wife.proposition`). The prose extractor
   must not mint `asked`, and the discovery `confrontation` milestone must fire only from a real question.
4. **`courted` has a role pair.** `a` is the other man and `b` is the wife. A prose `courted` with `a = wife` and
   `b = husband` is not a fact; it is rejected.
5. **Relationship origins are prompt context.** The shared scene writer must get the present cast's seeded origins
   (`origin.wife-friend`, `origin.friends-husband`), in writer-facing words, so it cannot present old friends as
   strangers or stage a first introduction that the state says never happened.
6. **The beat selection is not changed here.** The D-613 watch utility (1.0) remains. This plan changes what the watch
   is, what the extractor may mint, and what the writer is told — not which storylet the director picks.

---

## 3. Scope

### In scope

- `content/drama/Storylet/husband.watchful.md`: silent-watch contract.
- `content/drama/FactType/asked.md` + a narrow prose-extraction guard.
- `content/drama/FactType/lied.md`: remove the target belief influence.
- A narrow `courted` role-pair guard in the extraction reconciliation.
- `OriginType` writer notes + a `RELATIONSHIPS` writer-prompt section built from committed dyad origins.
- Targeted tests, one pack bump/seed, and a new-session acceptance.

### Out of scope

- D-613's `husbandWatchingScale`/`husbandMaxUtility`, the 1.0 watch vs 0.985 display arithmetic, the director's
  proposal menu, and the missing `display.kneel`/`om.flirt` proposal. These are separate selection items.
- D-618 reason evaluation/content.
- A general D-604 public-prose knowledge-boundary rewrite. This plan removes `lied`'s automatic target belief and does
  not rely on a lie fact for the beat; a liar-only perception model for a retained lie fact is a D-604 follow-up.
- Changing the beat-2 `courted` fact (Dean→Becky, correctly paired). It is evidence, not a defect. If the operator later
  wants `om.flirt` to be the sole owner of `courted`, that is a separate content decision.
- The `watch` scene thread semantics. It is unchanged: a concurrent scene thread, max four beats; see §7.

---

## 4. The changes

### 4.1 `husband.watchful`: the watch is silent

File: `content/drama/Storylet/husband.watchful.md`.

Add to the storylet's **base** `contract.mustNot`:

> a question, accusation, confrontation or spoken challenge to her about what he noticed

Add to the storylet's **landing** outcome (`lands`) contract `mustInclude` (or a `mustNot` that carries the same
boundary):

> He notices and keeps it to himself; he does not ask her, accuse her or put his suspicion into words.

Add the same no-question/no-accusation line to the `falls-flat` contract's `mustNot` so neither branch opens a
conversation.

Do **not** change:

- the `checks` `beat` propensity or its `lands`/`falls-flat` effects;
- the `noticed` fact (Private), the watch `thread-start`, the cooldown, the preconditions or the interest;
- the storylet's role list (husband/wife) or its position contracts.

The design point: `husband.watchful` is the generic household **watch**. A husband who wants to put it to her gets
`discovery.the-question` (the real question, after `observed-interaction`/`noticed` or `evidence-found`) or
`husband.confront` (the confrontation after an intimacy step). One storylet must not be both observation and
interrogation.

### 4.2 `asked`: engine-owned

**Content:** `content/drama/FactType/asked.md` changes its `extractionHint` to:

> Never extracted. The engine writes it from the storylet that owns the question: `discovery.the-question`
> (husband→wife), `om.claim`/`om.claim.tender`/`om.proposition` (other→wife), `wife.proposition` (wife→other).

Keep the `influence` on the target `b`: when a real question is asked, the target hears it. The `asked` fact is a
LoadBearing Disclosure; the real question storylet writes it with `Provenance: Engine`.

The prose `asked` definition ("demands or presses for something that matters") is a story judgment, not an observable
extraction rule; this plan removes it from the extractor rather than trying to improve the adjectives.

**Code:** in `FactReconciler.Reconcile`, add a narrow guard before the plan comparison:

- If `fact.FactTypeId == "asked"` and `fact.Provenance == FactProvenance.Prose`, reject the claim with a named reason
  ("`asked` is engine-owned; prose may not mint it"). Journal it in the extraction discards, like the other rejected
  claims. The step continues; this is not a repair round.

The guard is intentionally narrow. It does not change the meaning of `asked` for the storylets that write it, and it
does not remove the `asked` type from the catalog. It prevents the model's "demands or presses" judgment from
becoming a disclosure and from closing the discovery-arc question.

**Arc:** no change is needed to the `arc.discovery` `confrontation` pattern. Its intended writer is the real
`discovery.the-question` (`asked {a: husband, b: wife}`). With the prose source gone, the watch cannot create the
confrontation. The existing `om.claim`/`om.claim.tender` `asked` facts are other→wife and do not satisfy the
husband→wife pattern.

### 4.3 `lied`: the target does not get the belief

**Content:** `content/drama/FactType/lied.md` removes its target influence:

> `influence: []`

The lie may still be recorded as a `lied` fact for the liar/reader/arc. The `arc.affair` `lie` milestone still reads
`lied`; that is the arc seeing a lie, not the husband learning it.

**Knowledge path:** the husband's suspicion continues to come from `noticed` (and `suspected`); his knowledge comes
from evidence, `discovered`, `told`, `confessed`, or a `lying-to-husband`-class fact where the type's own semantics
apply. The `lying-to-husband` fact type already has no influence; it remains the no-belief lie shape for an
affair/whereabouts lie he does not see through. The `lied` type no longer auto-informs the target.

**This beat:** with the watch silent, the question that produced "It's tight. The heat." is gone. If the writer still
puts a lie on the page, the `lied` fact may be recorded, but Ken gets no belief; the only husband perception is
`noticed`. The plan does not require a `lied` fact for the watch.

**Known limitation (D-604, not this pass):** the `lied` fact is currently emitted on a public/private channel whose
`ArgsNameAgent` visibility can still expose the fact to a named target's actor view. Removing the influence removes
the authored belief, not every possible view exposure. This plan's acceptance does not require a `lied` fact for the
watch; if one is recorded, the target belief is gone but the general view-visibility model is unchanged. A general
liar-only perception rule for retained lie facts is a D-604 follow-up. Do not claim the general visibility model is
solved by this pass.

### 4.4 `courted`: role-pair validation

**Code:** in `FactReconciler.Reconcile`, validate `courted` against the step's `RoleBindings`:

- `a` must be one of the plan's other-man bindings (`other`/`other2`, using `DramaRoles.OtherBindings`/`IsOtherMan`);
- `b` must be the wife binding.

If the pair does not match, reject the claim with a named reason ("`courted` must bind the other man to the wife").
This is a discard, not a repair and not a step failure. The engine's authored `courted` effects in the storylets
already use the correct pair; they pass. The beat-2 `courted` (Dean→Becky) passes. The beat-3 `courted`
(Becky→Ken) is rejected.

The `courted` fact type has no `influence`; this is state/gate hygiene, not a belief fix. No content change is required
to `courted.md`; its description already states `a` is the other man and `b` the wife.

### 4.5 Relationship origins in the writer prompt

This is the H item. The prompt has no origin context today `[journal: render requests step 2/3]`.

**Content: writer-facing origin notes**

Add an optional `WriterNote` to the `OriginType` payload (`content/drama/OriginType/*.md`), and author a one-line
public relationship note for every active origin; at minimum the two Party origins:

- `origin.wife-friend` (title "The wife's friend"): "They have known each other for years — an old friendship, not a
  first meeting."
- `origin.friends-husband` (title "A friend of both"): "They are friends through the husband's own circle — they
  already know each other; do not stage a first introduction."

The existing `OriginType` descriptions are technical ("B-193 section 5…") and must not be shown to the writer. The
prompt uses the **title + writer note**, not the description. The generator's prose rationale is not the source (it is
not persisted in state); the authored content note is deterministic and replay-safe.

**Code: one builder + one prompt section**

1. Add a writer-facing origin map to `DramaStepCatalog` (a small record: `id`, `title`, `writerNote`), loaded by
   `DramaStepCatalogBuilder` from the pinned `OriginType` rows. The real builder fills it; fixtures may omit it
   (no section).
2. Add a pure `RelationshipContext.Build(catalog, state, present)` helper in the Prompts area. It:
   - iterates the committed `state.Dyads` with a non-null `OriginTypeId`;
   - deduplicates the two directed rows for the same unordered pair;
   - includes only pairs where **both** agents are in the present cast;
   - renders `- A and B — <Title>: <WriterNote>.`;
   - fails loudly (`DRAMA-CFG-001`) if a present origin pair has no writer note (no technical-description fallback).
   The married couple has no `OriginTypeId`; this section is the dyad-origin context only. It must not include private
   knowledge or the `WHAT BECKY KNOWS` body information.
3. Add `RelationshipContext` (nullable string) to `ScenePromptRequest` and render a section **`RELATIONSHIPS`**
   after `CHARACTERS` and before `WHAT BECKY KNOWS`, using the existing `PromptSection`/`DramaPromptSection.Self`
   pattern. Add it to the scene-template legend's Scene Context list.
4. Build/pass the context in `DramaStepOrchestrator` where `characterDescriptions`/`wifeKnowledge` are built. The
   private position prompts are not part of the required acceptance; the shared scene writer is the target.

**Why this fixes beat 2/3:** the writer sees that Becky and Dean are old friends and Ken and Dean already know each
other. It cannot write "Introduced to Dean" or "longer than a stranger needed to" as if they had never met, and it
cannot stage the introduction beat as a first meeting. The relationship is public scene context, not a hidden fact.

### 4.6 The watcher thread (unchanged; explanation for the record)

The `thread-start {kind: watch, scene: 0}` is a **scene thread**, not a standing watcher mode `[journal:
DramaFacts step 3; code: SceneThread.cs]`:

- watch-kind beats get 3× interest while live; ordinary unthreaded beats are excluded; world beats are capped;
- the pair's escalation/display/flirt/route are a concurrent lane and are not blocked (D-563);
- the thread lasts at most `MaxBeats = 4` committed beats and has a `MinBeats = 2` floor; started at step 3, it has
  expired by the planning of step 7;
- it can be superseded by another thread after the minimum life; it is not "he watches her from now on";
- the persistent part is the `noticed`/suspicion fact, not a permanent `watch` flag.

This plan does not change the thread mapping, the watch lane, or the cap. The watch storylet's silent contract is the
only behavioral change.

---

## 5. Code and content sites

| site | change |
|---|---|
| `content/drama/Storylet/husband.watchful.md` | add no-question/no-accusation must-not to the base and both check-outcome contracts; keep the check/effects |
| `content/drama/FactType/asked.md` | extractionHint → "Never extracted…"; keep the target influence for storylet-written questions |
| `content/drama/FactType/lied.md` | remove the target `influence` |
| `content/drama/OriginType/*.md` | add `writerNote` for active origins; the two Party origins are required |
| `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/OriginType.cs` | optional trailing `WriterNote` (default null) |
| `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs` | validate `writerNote` when present (non-empty, bounded) |
| `DreamGenClone.Domain/RolePlay/Drama/Extraction/FactReconciler.cs` | narrow `asked` Prose guard; `courted` role-pair guard |
| `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/RelationshipContext.cs` | new pure builder |
| `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaScenePromptBuilder.cs` | `ScenePromptRequest.RelationshipContext`; `RELATIONSHIPS` section; legend |
| `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepCatalog.cs` | pinned origin map (id/title/writer note) |
| `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepCatalogBuilder` (same file) | load pinned `OriginType` rows into the map |
| `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` | build/pass the relationship context with the scene prompt |
| `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs` | `OriginType` editor descriptor gains `writerNote` help (if the payload field is editable) |

No migration/converter edit is required: `WriterNote` is an optional trailing payload field with a default; the
content pack is the source. If the validator/record shape forces a converter construction site, stop and get the
operator's explicit migration-source approval before touching `OriginTypeConverter` (AGENTS.md migration rule).

---

## 6. Test plan (targeted)

**Fact ownership / reconciliation**

- `FactReconcilerTests`: a Prose `asked` is rejected/discarded; an Engine `asked` (e.g. `discovery.the-question` effect)
  passes; a Prose `courted` with `a=wife,b=husband` is rejected; `a=other,b=wife` passes.
- `StateCommitterTests` / belief tests: committing `lied {a: wife, b: husband}` does not add a belief for the husband;
  `noticed {a: husband, b: wife}` still adds his Private suspicion; `discovered`/`told` still inform.
- `ArcRecognizer` tests: the watch's Private `noticed` produces `arc.discovery` `suspicion`; a bare `asked` from
  prose is impossible after the guard; the real question storylet produces `asked` and `confrontation`; the `arc.affair`
  `lie` milestone still reads a committed `lied` fact without the husband's belief.

**Storylet content**

- `PackValidityTests` / a content test: `husband.watchful`'s base and outcome contracts contain the no-question /
  no-accusation clause; the check, the `noticed` effect and the cooldown are unchanged; `asked`'s extractionHint is
  "Never extracted"; `lied`'s influence is empty; the two Party origin writer notes exist.
- A focused content assertion that `husband.watchful` carries no `asked`/`lied`/`courted` effect.

**Writer prompt**

- New `RelationshipContextTests`: present origin pairs render; duplicate directed dyads dedupe; absent pairs are
  omitted; a present origin without a writer note fails `DRAMA-CFG-001`; no technical `B-193` text; no private body
  knowledge.
- `DramaScenePromptBuilderTests`: `RELATIONSHIPS` is present/absent as supplied; its order is after `CHARACTERS` and
  before `WHAT BECKY KNOWS`; the legend carries it; a fixture with no origins renders no section and no invented text.
- `DramaStepCatalogBuilder`/`DramaStepOrchestratorTests`: the pinned origin map is loaded and passed; the new request
  field reaches the scene prompt. The existing prompt tests remain green.

**No selection assertions** unless a regression test already covers the storylet's contract. Do not re-pin D-613 or
the proposal menu in this pass.

---

## 7. Pack, seed and acceptance

- The content changes are pack content: `husband.watchful`, `asked`, `lied`, and the `OriginType` writer notes. Build
  the next manifest (currently 2.0.43; the implementation pass takes the next free version), seed, and verify the
  active pack state. The code changes (`FactReconciler`, prompt builder/catalog/orchestrator) require a build; the
  operator's new session on the republished build is the acceptance.
- **Acceptance (new session, not this one):**
  - an observer husband's `husband.watchful` beat can still be selected (D-613 is unchanged), but the page is a watch:
    he notices and does not ask/accuse;
  - the committed state has Private `noticed` and no Prose `asked`; no `lied` target belief; no mispaired `courted`;
  - the discovery arc records `suspicion`, not `confrontation`, from the watch; no `arc.affair` `lie` from a silent
    watch;
  - the writer prompt for a session with `origin.wife-friend` / `origin.friends-husband` contains the relationship
    notes; beat 2/3 do not present Dean as "introduced" or "a stranger";
  - the beat-2 correctly paired `courted` still commits; `om.flirt` remains the storylet that owns the overt flirt.
- The old session `a598ae63` is evidence, not the test bed. Do not edit its journal to "fix" it.

---

## 8. Trail to write with the implementation

- `DECISIONS.md`: D-619 entry with the two operator rulings (silent watch; a lie does not inform its target) and the
  prompt-context ruling. Append-only.
- `DRAMA-BACKLOG.md`: D-619 item with evidence, status, tests and this plan link. (D-619 is currently free; the
  D-618 ledger is the latest.)
- `HOLISTIC-STATE-2026-11-29.md`: §2 what landed and §4 index row when the implementation lands; do not mark it
  landed before the tests/night.
- The design docs the change measures against: `ENCOUNTER-ENGINE-REFERENCE.md` (the watch/lie/fact-ownership and
  writer-prompt sections) and the D-604 public-prose note for the liar-visibility follow-up. Update them in the same
  pass as the code; do not let the code be the only record.
- This plan file remains the handoff.

---

## 9. Open items (not blockers for the plan)

1. **D-613 selection.** Left alone. D-613's watch 1.0 still outbids the 0.985 display under the current arithmetic;
   this plan does not alter that. Whether the wife's display should be allowed to outbid the watch is a separate
   operator tuning decision.
2. **The missing display/flirt proposal menu.** The selector report had `display.kneel`/`om.flirt` eligible, but the
   director's three-entry menu did not include them. This plan does not trace that; it is not caused by D-613 and is
   not part of the silent-watch fix.
3. **Liar-only visibility for retained lie facts.** The influence removal is in this plan; the general fact view
   visibility is a D-604 follow-up. This beat does not retain a `lied` fact.
4. **`courted` ownership.** The beat-2 `courted` is correctly paired but was a world-join prose addition. If the
   operator wants `om.flirt` to be the only writer of `courted`, that is a separate content decision; this plan only
   rejects the mispaired beat-3 fact.
