# Drama content conversion (B-170, slice S2)

Deterministic conversion of legacy roleplay content into the Drama Engine content pack. This directory holds the
conversion tooling, prompts, and docs. The pack format is `DATA-MODEL.md` section 10; the payload schemas are
`DATA-MODEL.md` section 3.2; the binding migration rules are `CONTENT-MIGRATION-PLAN.md` and `CONTENT-S2.md`.

## The `convert` command (T-S2-17)

Runs the deterministic CP-1 converters against a **copy** of a legacy database and writes a content pack.

```
dotnet run --project DreamGenClone.SessionHarness -- convert \
    --source-db <path> \
    --out <dir>
```

Steps:

1. Copy the source database with SQLite's online backup (`WorkingDatabase.CreateAsync`); the source is opened read-only
   and never written. The copy lands at `<out>/working/session.db`.
2. Run the five deterministic CP-1 converters over the copied database's legacy rows.
3. Write each entry as `<out>/<Kind>/<entryId>.md` via `ContentPackFormat.WriteEntry`, plus `<out>/pack.json`.
4. Validate every written payload via `PayloadSchemaValidator` and print a per-kind summary.

Both options are required; there are no defaults.

## CP-1 deterministic converters (T-S2-18)

All converters live in `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/`. They are deterministic: the same
legacy rows produce byte-identical payload JSON and entry files (R-5). Every entry carries `SourceJson` provenance
naming the legacy table + row id(s).

| Converter | Legacy tables | Produces | Explicit map (CONTENT-S2) |
|---|---|---|---|
| `ToneProfileConverter` | `ToneProfiles`, `PhaseRuleOfThumb` | `IntensityRung` | §3.8 tone profile -> rung + `imageNarrativePhase`; phase -> rung map (Opening->1, BuildUp->2, Committed->3, Approaching->4, Climax->5, Reset->1) |
| `StyleProfileConverter` | `StyleProfiles` | `WritingStyle` | §3.13 `style.sultry`, `style.atmospheric` |
| `RoleConverter` | `RoleDefinitions` | `RoleDefinition` | §3.13 `role.wife`, `role.husband`, `role.other-man`, `role.background` |
| `BoundaryConverter` | `ThemePreferences`, `ThemeCatalog` (join), primer rule | `BoundaryRule` | §3.7 `boundary.no-same-sex`; `boundary.deal-breaker.<catalogId>` |
| `EventTypeConverter` | `RPThemeSemanticEventMappings`, `RPThemeSemanticStatMappings` | `FactType` | §3.2 the 48 legacy event ids; stat -> dimension map (B-193 §3.1) |

### Decision record (fields with no legacy source)

These are recorded so a reviewer can confirm or amend them; none is a silent runtime fallback.

- **`IntensityRung.directives.scene`** — the legacy `ToneProfiles` table has five writing directives
  (prose, voice, tone, focus, heat). The Drama rung adds a sixth `scene` directive; `ToneProfileConverter` maps it to the
  tone profile's `Description` (the scene-level direction). CONTENT-MIGRATION-PLAN §3 lists "scene, prose, voice, tone,
  focus, heat directives", but no `ToneProfiles` column is named `Scene*`.
- **`WritingStyle.perspective` / `tense` / `avoid`** — `StyleProfiles` carries no perspective, tense, or avoid columns.
  `StyleProfileConverter` emits `perspective: "third"`, `tense: "past"`, `avoid: []`. The persona's first-person voice is
  a character property, not a style property.
- **`RoleDefinition.agendaTags` / `transgressionAgendaTags` / `presetLayers` / `dimensionRanges`** — CONTENT-S2 §3.13
  marks these "G from B-193 sections 7.1 and 10"; the deterministic `RoleConverter` carries only the id and description
  and emits these lists empty for the G step to fill.
- **`FactType.outcomeClass` / args / effects** — CONTENT-S2 §3.2 gives no per-event outcome class or arg schema for the
  48 legacy ids. `EventTypeConverter` emits `category: LoadBearing`, `outcomeClass: Crossing` (conservative), fixed args
  `a`/`b` (actor, subject), and one `add(agent(a).<dim>, <delta>)` effect per distinct stat mapping via the
  B-193 §3.1 stat -> dimension map. The CP-1 L step refines descriptions and the knowledge-type classification
  (Disclosure / Perception / Presence).
- **`BoundaryRule.kind`** — both boundary sources become `kind: Tag`; the deal-breaker's tags are the `ThemeCatalog`
  `Keywords` array, and `boundary.no-same-sex` uses the tag `same-sex`.

### Stat -> dimension map used by `EventTypeConverter`

From B-193 DESIGN-SPEC §3.1 (binding): `Desire` -> `sex.libido`, `Restraint` -> `disposition.impulseControl`,
`Dominance` -> `disposition.assertiveness`, `Loyalty` -> `disposition.conscience`, `SelfRespect` ->
`disposition.selfRegard`, `Tension` -> `affect.tension`. (CONTENT-MIGRATION-PLAN §6 is marked "initial"; where it differs
from B-193, B-193 wins.)

## Prompts

Conversion prompts that need a live LLM (the CP-1 L step and later packages) are kept under
`tools/drama-conversion/prompts/` and run through the harness `convert` command on DeepSeek flash. They never run at app
startup or during normal use.
