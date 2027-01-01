# D-621 CODE-AGENT HANDOFF PROMPT — Husband Agency implementation (Slices 1–5 + milestone nights)

Copy everything below the line into a fresh agent session. It is self-contained.

---

You are the implementing code agent for **D-621 — Husband Agency** in the DreamGenClone repository
(`D:\src\DreamGenClone`). The operator has approved the plan and authorized this work, including **milestone harness
nights whose sessions are written to the live dev database** so the operator can watch progress in the app.

## 1. Mandatory first reads (do these before touching anything)

1. `AGENTS.md` (repo root) — entry rules for Drama work; everything in this prompt is subordinate to it.
2. `specs/Planning/B-170-rp-engine-holistic-analysis/HOLISTIC-STATE-2026-11-29.md` §1–§3 (what is in flight / unproven).
3. `specs/Planning/B-170-rp-engine-holistic-analysis/DRAMA-ENGINE-INTENT.md` (the north star).
4. `DECISIONS.md` (repo root) — including the **D-621 entry** (operator rulings R1–R7, Q8, Q9), the D-620 entry, and
   the **D-621a work-process ruling** (decide-and-document; see §7).
5. `specs/Planning/B-170-rp-engine-holistic-analysis/HUSBAND-AGENCY-PLAN.md` — **the specification.** Read in order:
   §4 (the model), §6 (the design), §9.3 (the binding ruling record) and §9.4 (confirmed assumptions), §13 (the
   verified gap table — your defect inventory), §14 (alignment table), §15 (the per-slice handoff).
6. `specs/Planning/B-170-rp-engine-holistic-analysis/ENCOUNTER-ENGINE-REFERENCE.md` (safe-change reference for every
   subsystem you touch — watcher, display/witness, encounter lifecycle, SceneBoundary).
7. `specs/Planning/B-170-rp-engine-holistic-analysis/ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md` (the selection
   pass order — Slice 3 wires the seam across five passes and must state how the move survives the passes it does not
   rewire).
8. `specs/Planning/B-170-rp-engine-holistic-analysis/CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §5 RULING LOG and the **tail of
   §7 SESSION LOG** (this is cast-parity work; you must append a §7 entry for every session you run — not logged = not
   done).
9. `DreamGenClone.SessionHarness/README.md` (harness commands, live modes, integrity preflight) before any harness run.

## 2. Binding repo rules (non-negotiable; condensed from AGENTS.md)

- **Targeted tests only — never the full suite.** Every test run is a `--filter` on the changed class/namespace/test
  name, e.g. `dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~HusbandWitness"`. Report
  any pre-existing reds **separately** and never fix unrelated reds (one instruction, one scope).
- **Tag every claim** `[code]` / `[journal]` / `[inference]`, and cite the file/function or session/step/fact. A claim
  without a tag is not evidence.
- **No git restore / checkout -- / reset --hard / stash.** Forward-only edits.
- **No fallbacks, no defaults, no guessing.** Every new numeric threshold is authored in persisted, UI-backed
  `EngineSettings` and fails loudly (`DRAMA-CFG-002`). Where the plan does not already rule a value (notably the
  `husbandWitness` and `husbandInterrupt` settings), **you decide it using the best approach and document it** (protocol
  §7; the operator may veto after the fact) — decide-and-document means authoring the values, never substituting them at
  runtime.
- **Code change = design doc change, same pass.** When a change corrects or extends behaviour, update in the same pass:
  `DRAMA-ENGINE-INTENT.md` (only when the contract changes), `ENCOUNTER-ENGINE-REFERENCE.md`,
  `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md`, `WATCHER-HUSBAND-PATH-PLAN.md` (Slice 2 changes the follow spec),
  `D572-HUSBAND-PERMISSION-PLAN.md` (Slice 3's Option A bridge), `D-604-…-PLAN.md`, `D-618-…-PROPOSAL.md`,
  `HUSBAND-AGENCY-PLAN.md` (implementation status per slice), `DRAMA-BACKLOG.md` (D-621 ledger), `HOLISTIC-STATE`
  (§2/§4 re-stamp), `DECISIONS.md` (new entries only; append-only). The plan's §15 closing steps list the exact set.
- **Shared-primitive rule.** `hides-knows` (28 storylet consumers + C# readers), the D-321/D-336 gate, the
  `attentiveness <= 39/45` gates (13 storylets), `ApplyWatcherFollowReservation`/`WatcherTrailCue`,
  `EnforceOpenEncounterHasAction`, `reason.permission`, and the `concealed` release are shared primitives. For each:
  produce the full consumer inventory (grep), one test per consumer family that fails if the old behaviour was
  load-bearing there, and update the describing doc in the same pass.
- **Content vs migration.** Content work edits `content/drama/**` only. **Do not edit the migration converters/**
  catalogs (`ThemeFocusActConverter`, `ThemeBundleCatalog`, `ThemeConversionCatalog`, `TendencyBundleConverter`,
  `ConvertRunner`, the scenario/character converters) without explicit operator permission. After each content slice:
  re-manifest `content/drama/pack.json` and run `helpers/dbq.ps1 drama-seed` against
  `DreamGenClone.Web/data/dreamgenclone.dev.db` only — **never** `dreamgenclone.snapshot.db`.
- **Staging never contradicts the act; gates are routes, not vetoes; the manager's pick is the law.** No pass you add
  may zero a picked beat; the seam is an eligibility window (D-613), bounded one-per-scene at S1 and one-per-encounter
  at S2 (D-590 amendment, ruled in §9.3 R3).
- **A defect closes only where observed.** Unit < orchestrator < a real night. "Tests pass" is not "fixed"; the
  milestone nights below are the observation tier, and the operator's own app session is the final acceptance.
- **One night per claim.** When a night is the evidence, report the session id, the beats that mattered, and the
  observation verbatim.
- **The web app must not be published/restarted by you.** The milestone harness runs below create app-visible sessions
  through the harness's own host; the running app picks them up on refresh. Do not start/stop the app.

## 3. What to build (order is binding)

Implement `HUSBAND-AGENCY-PLAN.md` §15, **Slice 1 → 2 → 3 → 3b → 4 → 5** (3b follows 3, per §7's
decide-and-document protocol), each slice
self-contained: code, content, targeted tests green, pack re-manifest + `drama-seed` (dev.db) when content changed,
same-pass docs, backlog/holistic/outcomes-plan logging. The slice definitions, exact files and exact test lists are in
plan §15 — follow them; they already include the review's fixes:

- **Slice 1** — generalized plan-time `HusbandWitness` (public surface only; excluded: covered facade acts, concealed
  husband, husband-initiated beats); `EngineSettings.husbandWitness` (values → decide + document per §7);
  `DiscoveryObservation` reads `plan.HusbandWitness` as single authority; `witness-response` fact (`Private`/`Backstory`
  — never `Public` while D-604 Workstream A is unbuilt); shared observer clauses via `ContractBuilder.SceneContractFor`;
  remove the hardcoded husband-unaware clauses from `cover.pair.take.md`/`frame.cover.take.md`; tag
  `world.join-the-party.md` (`observable:public-exchange`); G16 fix (resolve the cast husband from `state.Agents` at the
  live call site `DramaStepOrchestrator.cs:7876`; keep the helper's no-binding contract for fixture callers); the Q9
  reconciler guard (prose-minted `noticed`/`discovered`/`evidence-found` over a decided miss is discarded and journaled);
  prompt projection of non-rendered sees/hears into the husband's own view (never the wife's).
- **Slice 2** — departure cue (`observed-interaction{kind: 'departure', how, loc, scene}` via `LocationMap`); rewrite
  `world.commit.a-private-room.md` **and** `brief.slip-away.md` (wife's alibi/concern; drop unconditional "unnoticed";
  keep D-589 `slipped-away` route-opener semantics and D-608's concealment-preserving ruling); unify follow + trail on
  the perceived cue **for the non-concealed consumer only** — the already-concealed watcher's take → slip → follow chain
  (D-609/D1-a, session `52b3225c`) keeps its existing cue (the R5 carve-out); restore the follow motive gate at **45**
  (base `voyeurism`, `.hunting` `jealousy`, `.ashamed` `humiliation`) + no-watch exclusion; G15 release of stale
  `concealed{cover: 'none'}` on non-finish encounter close and on open non-concealed husband beats; `FollowGround`
  contract clause.
- **Slice 3** — `EncounterSeam.Of(state, request)` (S1–S4, zero counters, `!FinishPending` for S2, one-per-scene at S1,
  one-per-encounter at S2); wire it across `ApplyLadderOwnsTheOpenAct`, `ApplyThread`, Scene Continuity Stand-Down,
  `ApplyCoverStarterReservation`, `ApplyWatcherFollowReservation` **and state the pass-order analysis** (how the seam
  move survives passes 16–18/27/30–38 — see the selection spec); `SeamHusbandMoveOwnsThePool` in
  `EnforceOpenEncounterHasAction` (a won S2 seam beat must never throw `DRAMA-SEL-002`); all 11 `facilitate.*.md`
  motive re-gating (compersion OR encouragement ≥50 for `give-the-room*`/`look-away*`/`retire-early`; blessing tiers
  stay 55–60; open-stag `arrange-to-watch` `offer-answered` chain untouched); new
  `facilitate.arrange-to-watch.covert` (voyeurism-gated/scaled — D-613 amendment for this beat only, verify the tag's
  consumer list); husband withdrawal move on `give-the-room*`/`retire-early`; `facilitated{mode: 'no-watch'}` marker
  excluding `conceal.watcher.*`/`watch.*` (the stance alternative is rejected); `husband.encourage` lands writes
  `husband-stance{permits, knownToWife: 'true', source: 'engine'}` (D-572 Option A bridge); `reason.permission` leak
  fix + `ValidateReasonCel` fact-arg bindings; `reason.husband.voyeur` + `reason.husband.compersion` tracks.
- **Slice 3b** — decide the 6–12 storylet mapping yourself (storylets + weights, never in `preconditions`), using the
  plan's guidance (wife displays, approaches, route beats, facilitator/watchful beats reading `reason.permission` /
  `reason.neglect` and the husband-side tracks), then **document the mapping as an agent decision per §7** before
  writing the content.
- **Slice 4** — oblivious interrupt event (Option A): `EngineSettings.husbandInterrupt` (values → decide + document per
  §7), stream `husband-interrupt`, interrupt recognition in `IsSceneInterruption`/`EncounterPhasePolicy.Serves`,
  `ReservedInterruptEventOwnsThePool`, `SceneBoundary.CloseReason` consumes `interrupted` (Private closes
  `interruption` preserving D-283 `unfinished`; Facade holds cover/checks sightline), `husband.interrupt-unaware.md`
  update (tag + `other` presence).
- **Slice 5** — D-321/D-336 scoping on `husband.look-for-wife`/`hears-something` to current-encounter watching
  (everything else keeps `hides-knows`); replace `attentiveness <= 45` on `om.touch.md` + 11 `publicfacade.*.md`,
  `display.unaware.md` (`<= 39`) and `display.pretends`' `plain` gate with cover/witness state; one regression test per
  consumer family + `AwarenessPass`/`DisplayWitness` coverage.

Before starting Slice 1: record the current working-tree state (`git status`). The tree is shared with concurrent
sessions (the D-618 ledger noted eight `act.grind.her*.md` deletions and unrelated reds in `S3StartRungFrameTests`/
`ObservabilityGateTests`); verify what is still true, and keep reporting pre-existing reds separately from yours.

## 4. Subagents

You may fan out subagents. Good uses: independent read-only verification of a gap before you fix it; the per-slice doc
updates; a consumer-inventory grep audit for a shared primitive; a review of your final diff per slice. Rules:
- Subagents work on read-only verification or clearly scoped edits; **you integrate everything** — review the final
  diff of every slice yourself and run the slice's targeted tests yourself.
- A shared-primitive change is authored, tested and documented as one unit; do not split its consumer inventory across
  agents.
- Subagent claims are tagged evidence like your own; verify anything you build on.

## 5. Milestone harness nights (operator-authorized; sessions MUST land in the live dev DB)

Harness runs are **milestone-scoped**, one session per preset, no multi-seed sweeps. Run a milestone only after the
slice's targeted tests are green. Every milestone run uses **fresh genesis and its own fresh seed — never reuse a seed
or a genesis across runs or across presets** (operator rule; this is what lets you compare presets honestly). Omit
`--seed` and the harness prints the fresh seed it used, or pick a new unused value; record the seed, the session id and
the run folder in the log entry. Do not reuse seeds already used in this repo (e.g. `20261118`, `20261223`).

**Preflight (every live run):** `icacls .\DreamGenClone.SessionHarness\bin\Debug\net9.0\DreamGenClone.SessionHarness.exe`
must print **no** `Mandatory Label\Low Mandatory Level` line. If it does, rebuild the harness into a Medium directory
(e.g. under `artifacts\tmp`) and run from there — never lower the DB's permissions or label. Then `dotnet build` so the
harness runs your current code. Live runs execute only on this (main) machine.

**Mode:** use `drama-create --live-fresh-genesis` (or `drama --live-fresh-genesis`) so the session is created through
the real app pipeline directly in `DreamGenClone.Web\data\dreamgenclone.dev.db` and is immediately visible at
`/drama/session/<id>` in the app (the id is printed and saved in `session-id.txt`). Constraints: 1 run, ≤ 40 steps, no
`--pin-storylet` (I-18 — no scripted arcs), the harness refuses anything else. Do not play the new session in the app
and the harness simultaneously (separate process-local locks). A milestone run that does not reach its target situation
is `Inconclusive` — report it as such; never force the arc.

**Preset selection per milestone (validated against `content/drama/CharacterPreset/`):**

| Milestone (after slice) | What is being validated | Cast (`--actor-preset <slot>:personality=<id>,sexualSelf=<id>`) | Expected observation |
|---|---|---|---|
| M1 (Slice 1) run A | Observant witness on public beats | wife: `wife.uninhibited`, `sexself.high-libido`; husband: `husband.observer`, `sexself.voyeur`; other:1: `om.experienced`, `sexself.high-libido` (mirrors `75d271ec`) | Page shows him seeing/hearing the flirt/banter; decided misses only where the draw misses; no writer-invented noticing |
| M1 run B | Oblivious misses | wife `wife.uninhibited`; husband `husband.oblivious`; other:1 `om.experienced` (= `sit.oblivious-husband` cast) | Explicit misses with visible reasons; no `observed-interaction` for him; no follow |
| M2 (Slice 2) run A | Departure cue + grounded follow | the M1 run A observer cast | Wife's alibi on departure; follow fires only on his perceived cue; destination grounded; watcher POV earned |
| M2 run B | Compersion no-watch: no forced follow | wife: `wife.devoted`, `sexself.swinger`; husband: `husband.caring`, `sexself.swinger`; other:1: `om.dominant`, `sexself.sharing` (mirrors `0bafd771`) | He does **not** follow; if he gives space, no conceal/watch lane |
| M2 run C | Concealed-watcher regression (R5 carve-out) | wife `wife.uninhibited`; husband `husband.watchful`, `sexself.voyeur`; other:1 `om.experienced` (= `sit.concealed-watcher` cast) | Take → slip → follow chain still plays (D-609/D1-a) |
| M3 (Slice 3) run A | Voyeur facilitator at the seam | the M1 run A observer cast | One bounded husband seam move (covert arrange-to-watch or give-room → watcher lane); pair's act/route still competes; no `DRAMA-SEL-002` |
| M3 run B | Compersion facilitator + no-watch marker | the M2 run B caring+swinger cast | `give-the-room`/`look-away` eligible at S2 (compersion ≥50 opens it); `facilitated{mode: 'no-watch'}` commits; no watcher lane follows |
| M4 (Slice 4) run A | Oblivious interrupt event | wife `wife.uninhibited`; husband `husband.oblivious`; other:1 `om.experienced` | Interrupt can fire inside an open encounter without `DRAMA-SEL-002`; Private closes `interruption` with `unfinished` preserved |
| M4 run B | Non-oblivious exclusion | the M1 run A observer cast | The interrupt never fires for the observant husband |
| M5 (Slice 5) | Gate clean-up / in-between husband | wife `wife.uninhibited`; husband `husband.watchful`; other:1 `om.experienced` (= `sit.watchful-husband` cast) | `om.touch`/`publicfacade.*` legal under cover regardless of attentiveness; D-321/D-336 search beats work after a later separation |

You may also use the named situation runner (`drama-situation --case sit.oblivious-husband|sit.watchful-husband|
sit.concealed-watcher --live`) where the table says "= sit.* cast" — `--live` maps to the same live-fresh-genesis dev-DB
mode. One run per named situation. The situation evaluator's verdict is never `Pass` when the situation never emerged.

**After every milestone night:** append the log entry (below) and, for a crash or a failed expectation, open the
finding in the D-621 backlog ledger (a separate item only if it is unrelated to D-621's slices — the plan §12.2 names
which defects belong elsewhere). A night failure is a finding, not a reason to skip; fix per the plan or file it.

## 6. Logging and reporting (not logged = not done)

Per slice, in the same pass as the code:
1. Update the D-621 section of `DRAMA-BACKLOG.md` (what landed, tests, evidence).
2. Re-stamp `HOLISTIC-STATE-2026-11-29.md` §2/§4.
3. Append the session entry to `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7 (format: Done / Unproven / Next / Rulings needed).
4. `DECISIONS.md`: append your **agent-decision entries** per the §7 protocol — one entry per decision, dated, tagged
   **"agent decision — operator-vetoable"**, with the option chosen, the rationale in outcome language, and the
   evidence. No approval round-trips.
5. Update the plan's §15/status lines as slices land (the plan is the spec; keep its implementation status honest).

## 7. Decision protocol — decide, document, keep going (operator ruling 2026-12-31, DECISIONS D-621a)

The operator has ruled: **you do not stop to ask. You make the best-approach decision, document it, and continue until
D-621 is done.** Where the plan or the §9.3 rulings are silent — including the `husbandWitness` values, the
`husbandInterrupt` values, the Slice 3b storylet mapping table, any threshold, a scope question, a plan error, or a
shared-primitive count that disagrees with the plan — apply this protocol:

1. **Decide with the best approach.** Prefer, in order: (a) an existing precedent in the codebase (e.g. mirror
   `conceal.watcher.take`'s gate pattern, D-592's `EngineSettings.awareness` block, D-619's reconciler guards); (b) the
   plan's recommended option where one exists; (c) the smallest change that satisfies the plan's §11 acceptance. Never
   invent a runtime fallback — missing configuration still fails `DRAMA-CFG-002`; decide-and-document means authoring
   the values, not substituting them.
2. **Document in the same pass.** A new append-only `DECISIONS.md` entry: date, what was undecided, the option chosen,
   the rationale in outcome language, the evidence (test names / night id / file lines), tagged **"agent decision —
   operator-vetoable"**. Record it in the D-621 backlog ledger and the plan's §9.3/§15 status in the same pass.
3. **Keep going.** The operator reviews the documented decisions at their convenience and may veto any of them; a veto
   is treated as a new ruling and implemented forward-only (never a rewrite of history).

Scope questions follow the same protocol: the plan's scope is binding; if a slice is blocked by something outside the
plan (e.g. the `SceneExitRouteNeeded`/`ApplyPrivateRouteReservation` `FinishPending` deadlock), decide the **minimal
unblocking change** for D-621's slices, document it as above, and file the unrelated remainder as its own backlog item
— then continue. Do not silently absorb an unrelated defect into D-621.

**The one hard stop that remains:** migration/converter code edits (`ThemeFocusActConverter`, `ThemeBundleCatalog`,
`ThemeConversionCatalog`, `TendencyBundleConverter`, `ConvertRunner`, the scenario/character converters). D-002 requires
explicit operator permission for those, and this protocol does not grant it. If a slice genuinely cannot proceed
without a converter touch, do everything else, document exactly what the converter change would be and why, and mark
that one item blocked in the ledger — then keep going on the rest.

## 8. Hard prohibitions

- No full test-suite runs; no app publish/restart; no `snapshot.db` writes; no converter edits; no `--pin-storylet`;
  no reusing seeds/genesis; no multi-seed sweeps; no unruled defaults; no git restore; no fix of unrelated pre-existing
  reds; Slice 6 (multi-preset acceptance) is **not** yours — the operator's own app session is the final acceptance.

Definition of done for D-621: Slices 1–5 landed with targeted tests green and docs/logs updated per §6; milestone
nights M1–M5 run with fresh seeds in the live DB and their expectations met or explicitly filed; the authored settings
blocks and the 3b mapping decided and documented per §7 (operator-vetoable); plan §11 acceptance left to the operator's
own new session.
