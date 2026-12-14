# Fix protocol — decide from the documents, prove it, write the trail

## The decision rules

1. **The design documents are the authority.** `DRAMA-ENGINE-INTENT.md` (the north star), the encounter one-pager,
   `ENCOUNTER-INTENT-IMPLEMENTATION-DESIGN.md`, `DECISIONS.md` (operator law). If the code contradicts them, the doc is
   right and the code is wrong. If the operator's expectation contradicts them, their expectation is a **new ruling**:
   record it in `DECISIONS.md` and change the doc in the same pass.
2. **Classify the remedy — not everything is a fix.** A gap can be a bug (the code does not do what the design says),
   a content gap (a new or modified storylet), a data-model gap (the location/cover/line-of-sight, the knowledge
   state, the finish outcome space, a fact or dimension), a character/genesis/formula gap (the preset dims, the
   genesis draws, the formulas/policy), a component gap (the selector/director/manager/orchestrator/verifier), or a
   spec gap (a new ruling/the intent page). Do not force the night or the existing data to fit: the packs, stats,
   genesis, formulas and the location model may be changed (D-218, the holistic design review). Name the remedy class
   before the change; a new storylet, a location-model change or a stat/genesis change is a first-class remedy, not a
   workaround. Content/theme work edits `content/drama` only. The migration converters (`ThemeFocusActConverter`,
   `ThemeBundleCatalog`, `ThemeConversionCatalog`, `TendencyBundleConverter`, `ConvertRunner`, the scenario/character
   converters) are not the content; do not touch them unless the operator explicitly asks for the migration source.
   A code fix goes to the component that owns the decision (see `references/component-flow.md`).
3. **No fallbacks or defaults for a gate/state input.** A missing value fails loudly with a named code. Do not add a
   second path that guesses.
4. **One instruction, one scope.** Do not publish/restart the app, touch the tests beyond the change's proof, or edit
   the tree beyond the ask. If the change needs more, say so and ask.
5. **No git restore/checkout --/reset --hard/stash.** Forward-only edits.

## The proof

- A test per changed decision, in the repo's style: xUnit `[Fact]`, `DramaFixtures` for synthetic storylets,
  `ContentPackFormat.ReadEntry` for real pack payloads, fakes only at the boundary. Name the test after the rule.
- Build the Web + Tests projects (`dotnet build ... --no-restore`) and run **only the targeted tests** — a `--filter` on
  the changed class/namespace/test name; never the full suite (it is slow and its noise hides the change's own reds).
  Separate the **pre-existing reds** in the working tree from the change's reds: run the focused namespace before/after
  if in doubt, and record the pre-existing list.
- "Tests pass" is not "fixed": the defect closes only where observed (a new night). Say which is which.
- A headless/harness night on the new pack is a validation aid, **only when the operator explicitly asks to include the
  harness**, and then **exactly one session** (`drama-create ... --runs 1`); no multi-seed sweeps. It creates a **new**
  session on the current pack; it does not touch the app. Read `<out>/run-0/run.json` `beats[]`; the run's DB is at
  `<out>/working/session.db` (set `DREAMGEN_DB` to query it). The operator's own app session is the acceptance.

## The pack

Content changes are pinned to existing sessions; a new session picks up the new pack. The recipe (D-186):

```
DreamGenClone.SessionHarness/bin/Debug/net9.0/DreamGenClone.SessionHarness.exe pack-manifest --dir content/drama --version <next>
DreamGenClone.DbQuery/bin/Debug/net9.0/DreamGenClone.DbQuery.exe drama-seed
```

Read back `DramaContentPackState`: expect `upgraded=<n>` and the new hash. The version increments (e.g. 1.9.44 →
1.9.45). The app must be republished/restarted to run new **code**; a content change alone needs a new session (the
running app reads the DB catalog). Do not republish/restart unless asked.

## The trail (not logged = not done)

- `DECISIONS.md` — append-only; one decision per entry, the date, the context, the operator's words where they exist,
  the status (`applied`/`content`/`code`/`open`/`rejected`/`no change`). Mark a superseded entry, never rewrite it.
- `DRAMA-BACKLOG.md` — a new item with the next free number (do not renumber), the evidence (session/step/fact,
  file:line, test), the status, and the open acceptance. Handoffs (`D122`/`D123`) for the act chain/act detail.
- `HOLISTIC-STATE-2026-11-29.md` — re-stamp §2 (what landed) and §4 (the item row) in the same pass. It is an index;
  never cite it as evidence.
- The design doc the change contradicts — update it in the same pass, or the next agent reverts the change.
- `artifacts/analysis/<session8>-beat-by-beat-notes.md` — append the fix set, the tests, the pack, the acceptance.
- The session notes for the other sessions are **not** edited to match; they are the earlier nights' record.

## The acceptance

A **new** session from the beginning, on the republished build, is the acceptance for a code change; a content change
needs a new session too (the old session keeps its pinned pack). The operator starts it; the analysis then reads the
first beats and records whether the arc's step played. The old session remains evidence, not a test bed.

What the next session must show for the recurring arc: the flash, then his pursuit and/or her first act, then the
facade acts (touch/grind) opening the scene, then the slip/brief, the composed return, the repeat. If the beat still
does not, the same intake names the next stage — do not patch symptoms.

## The report to the operator

The beat table, the arc status (which steps played and which could not, tagged), the defects ranked with the stage and
the evidence, the decisions (or why not) with the design grounding, the tests/pack/trail, and the acceptance. Be explicit
about what remains unproven.
