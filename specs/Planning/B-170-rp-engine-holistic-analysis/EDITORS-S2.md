# B-170 Slice S2 - Guided Editors and Drama UI (planning deliverable P5)

| Field | Value |
|---|---|
| Status | **PLANNED 2026-11-03** - built in `TASKS-S2.md` phases 2.10-2.11 |
| Standard | `ARCHITECTURE-V2.md` section 18.1 (I-16): no wireframes, no raw ids, no required JSON, help and examples on every field, pickers, a CEL builder, previews, versions, markdown import / export |
| Repo rules | `.github/instructions/razor-editing.instructions.md` (micro-steps, full-context reads, self-validation), `.github/razor-style-reference.md` (no `.razor.cs`; logic in `@code`; `@bind` instead of `EditForm`; `<details>`/`<summary>` sections; Bootstrap 5; `@inject`), the shared-component rule in `.github/copilot-instructions.md` |
| Data | `DATA-MODEL.md` section 3 (payloads), section 2.1 (versions, scope, origin) |

---

## 1. Shared guided-editor framework

Every catalog kind is edited through one framework plus a per-kind descriptor; complex kinds add purpose-built
sections. The framework provides standard items 1, 2, 4, 5, 7, and 8 for every kind; each kind's descriptor provides
item 3 (help and examples) and names its item-6 previews.

| Component (`DreamGenClone.Web/Components/Shared/Drama/`) | Responsibility |
|---|---|
| `DramaCatalogBrowser.razor` | List of entries for a kind: search, filters (scope, tag, origin `ContentPack` / `Operator`, status), description and provenance badge per row; actions: open, duplicate, new from template |
| `DramaEntryEditor.razor` | Host page body: sticky action header (Save - validates first; Retire; History), status / error line, the descriptor's sections as `<details>` cards, read-only JSON view (collapsed), markdown import / export |
| `DramaField*.razor` | `DramaTextField`, `DramaNumberField` (slider + number limited to the registry range), `DramaRangeField` (min / max), `DramaTagListField` (vocabulary-backed chips), `DramaPicker` (catalog entries of a kind, agents, roles, locations, dimensions, fact types, vocabulary tags - always by label, never by id) |
| `CelExpressionEditor.razor` | Text input with autocomplete over registry paths and functions in scope for the field's context (`DATA-MODEL.md` section 5.3), a plain-language rendering under the input ("Becky's attention need is above 60"), and live validation messages from the validator (V-001..V-010) |
| `DramaPreviewPanel.razor` | Hosts the previews below; a preview needs a chosen session snapshot or a scenario (headless) |
| `VersionHistoryPanel.razor` | Versions with origin and date, field-level diff between two versions, revert (= save the old payload as a new version) |
| `MarkdownImportExport.razor` | Export the entry in the pack format (`DATA-MODEL.md` section 10.2); import validates and shows a diff before saving |

Previews (Web/Application/RolePlay/Drama/Editors, pure services over Domain code):

| Preview | What it shows |
|---|---|
| Eligible now | Against a chosen session's latest snapshot: eligible or not, and which predicate failed for each candidate binding |
| Selection simulator | From that snapshot, draw N times (N chosen) and show the distribution over eligible storylets with salience terms |
| Propensity | For a check: the propensity per candidate subject with the contributing terms |
| Headless what-if | Run the scenario headless for K seeds with the edited entry vs the saved version; show situation frequencies and basin frequencies side by side (A-44) |
| Used by | Every entry that references this entry or path (for dimensions, fact types, tags, presets) |
| Resolved value | For settings kinds: the value a session of a chosen scenario would resolve and from which scope (A-20) |

Descriptor (`DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`, static data):

```text
DramaKindDescriptor { Kind, DisplayName, Description, Sections: Section[], Previews: PreviewKind[], TemplateEntryIds[] }
Section { Title, Help, Fields: Field[] }
Field { JsonPath, Label, Help, Example (taken from a seeded entry id + path), Editor: Text | Number | Range | Tags | Picker(kind) | Cel(context) | List(Field[]), Required }
```

A descriptor whose `Example` points to a missing seeded entry fails `DramaEditorChecklistTests` - every help example is
real content.

## 2. Pages and navigation

| Route | Page (`Components/Pages/`) | Purpose |
|---|---|---|
| `/drama/catalog` and `/drama/catalog/{kind}` | `DramaCatalog.razor` | Kind tabs grouped as Story (storylets, recognizers, reasons, tendencies), People (presets, characters, origin types, click rules, genesis rules), World (timeframes, tempo, rungs, styles), Rules (dimensions, fact types, drift, boundaries, verifier, engine, vocabularies, roles); browser + editor |
| `/drama/catalog/{kind}/{entryId}` | `DramaCatalogEntry.razor` | One entry in the editor (deep link from previews and pickers) |
| `/drama/genesis/{sessionId}` | `DramaGenesisReview.razor` | The genesis review screen (section 5) |
| `/drama/session/{sessionId}` | `DramaWorkspace.razor` | The minimal Drama workspace (section 6) |

`NavMenu.razor`: a "Drama catalogs" link in the existing "Play" group. Drama sessions are reached from the existing
sessions list (routing by `EngineKind`, `DATA-MODEL.md` section 2.9).

## 3. Per-kind screens (S2 kinds)

Purpose-built kinds first; the rest use the framework with the listed sections.

### 3.1 Storylet (purpose-built sections)

| Section | Fields and editors | Help focus |
|---|---|---|
| Who starts it | Initiator: role picker or "The world"; intention predicate and strength (`CelExpressionEditor`, context Storylet, self = initiator) | "A situation happens because someone wants it" (A-39); no arc reads |
| Who takes part | Roles list: name, eligibility (CEL), renders toggle, order | Role binding |
| Participant policy | Other-man mode/min/max/scope, symmetric-slot and join-consent toggles, husband requirement, shared-encounter allowance, budget cost | Authored policy metadata; [code] current binder still reads roles and group declarations |
| When it can happen | Preconditions (CEL); plain-language rendering always visible | State and facts only; no counts, phases, or arcs (the validator explains a V-003 failure in plain words) |
| How interesting | Interest (CEL; `recent.*` allowed here only) | Rhythm, not plot |
| What can happen | Checks list: class picker, subject role, propensity (CEL) with the propensity preview, outcomes (id, effects via an effect builder, contract clauses, ends-encounter toggle) | Outcomes are decided before prose |
| What the prose must do | Must include / must not lists; stop condition; covert actions (actor role, description, noticing observers with propensity CEL) | Moment only; the arc-direction lexicon is checked live (V-006) |
| Pacing and heat | Tempo picker; intensity band (range over rung labels) | The envelope permits, never commands |
| Repetition | Cooldown minutes / steps, scope | Counters only suppress repetition (A-40) |
| What it records | Milestones (recognizer + milestone pickers, optional outcome) | Records, never positions |
| Closing | Basins it closes (closing storylets only) | |

Previews: eligible now, selection simulator, propensity, headless what-if. Templates: one per group in `CONTENT-S2.md`
section 3.3 (ladder rung, world event, agenda situation, knowledge, consequence, closing).

### 3.2 ArcRecognizer (purpose-built)

Sections: roles; milestones (list: id, label, repeatable toggle, fact-pattern builder that lists matching fact types);
episodes; basins (cards: label, ending picker over the O-15 list, predicate CEL, closing tags); the unnamed-basin card
(always present, cannot be deleted). Previews: headless what-if (basin frequencies), used by. Help repeats "observes,
never steers" (A-38).

### 3.3 TendencyBundle (purpose-built)

Sections: description and scenario-distinction notes; tag weights (a slider per tag with the count of storylets the tag
touches and a link to them); recognizers it cares about. Preview: headless what-if is shown on open (tendency on vs off:
basin and situation frequencies - NS-7 made visible).

### 3.4 CharacterPreset and CharacterDefinition (purpose-built)

- **Preset**: layer and roles; ranges as dual sliders grouped by registry group (needs, dispositions, drive, affect
  seeds, circumstances) with each dimension's help text; desire and fantasy pools (tag + weight + count range); soft
  limits; attraction and trait tags; for marriage presets, the couple block (type options, frequency, satisfaction,
  love, commitment, resentment per role). Previews: "sample 5 characters" (draws on a preview stream and shows the
  values), used by.
- **Definition**: identity picker (character template, scenario character, or the session persona); personality,
  sexual-self, and circumstance preset options with weights; narrowing ranges; **hard limits** (a separate locked card:
  edited only here, shown as locked everywhere else, never sampled - O-16); stated facts (fact-type picker + argument
  pickers); voice. Previews: sample genesis values for this character.

### 3.5 Framework-only kinds

| Kind | Sections | Previews |
|---|---|---|
| `DimensionDefinition` | Identity (path, owner, type), range and precision, overflow, who may write it, help and example | Used by |
| `FactType` | Category and class, arguments (name, type, required), effects, influence on perceivers, milestone candidate, extraction hint | Used by |
| `ReasonDefinition` | Subject role, entry and exit (CEL), progress rules (fact-type picker + condition + amount), drift, crossing support | Propensity (on a snapshot), headless what-if |
| `DriftRule` | Owner, applies (CEL), per-hour effects | Resolved value over N simulated hours from a snapshot |
| `BoundaryRule` | Scope, kind, tags / predicate / lexicon | "Would block" check against a snapshot's eligible set |
| `IntensityRung` | Rung and label, the six directives, rules of thumb, avoid list, image phase | Resolved value |
| `TimeframeProfile` | Start, span, end behavior, envelope rows (a small timeline chart), history window | Resolved value; envelope gap check |
| `TempoBounds` | Minute bounds, jitter, word target | Resolved value |
| `VerifierPolicy` | Repair limit, per-class policy table, deterministic checks | Resolved value |
| `EngineSettings` | Grouped fields; channel format; model seeds per role (role, temperature, top-p, max tokens, thinking) | Resolved value with scope source |
| `WritingStyle`, `RoleDefinition` | Directives / agenda tags and ranges | Used by |
| `OriginType` | Ranges, discovery channels, implied relations, backstory facts | Headless what-if |
| `CompatibilityRule` | Applies (CEL, a / b), effects | "Click matrix" for the Party cast from a seed |
| `GenesisRule` | Kind, target / value or predicate / message / resolutions | Run against a draft seed |
| `Vocabulary` | List id, entries (key, label, description) | Used by |

## 4. Existing pages gain Drama sections (shared pages are extended, not forked)

### 4.1 Scenario editor (`ScenarioEditor.razor`, new card after "Story Direction", ~line 346)

A `<details>` card "Drama Engine" bound to the scenario's `ScenarioSetup` entry (created on first save if absent).

| Sub-section | Content |
|---|---|
| Status | Setup version, origin (`ContentPack` / `Operator`), validation summary (V-012, V-013, GEN-001..006 for the setup) |
| Timeline | Timeframe picker + envelope summary; writing style picker |
| Cast | Explicit other-man capacity (1..9; over-capacity casts fail without truncation); table of the scenario's characters, the persona slot, and background agents: role, principal, control, character definition picker (with "open definition"); add background agent |
| Relationships | Each principal pair: origin-type picker or "genesis decides" (explicit choice); stated facts |
| Couples | Marriage preset options with weights; stated sex-life values |
| Places | The scenario's linked locations: privacy slider, adjacency picker; added Drama-only places. **Bridge amendment (2026-11-09):** every new session projects the scenario-linked `SceneAssets` nodes; this table remains the authored base/legacy list and drama-only entries. Asset-backed prose/voyeur text is edited in `LocationStudio`. |
| Opening, tendencies, boundaries | Pickers and weight sliders |
| Validate | Runs the validator for the setup and lists actionable messages |

Legacy behavior of the editor is unchanged; saving the scenario and saving the Drama setup are separate actions.

**Voyeur amendment (2026-11-09):** the cast voyeur flag is not authored here. `DramaCastVoyeurResolver`
resolves it from each scenario character's `DefaultEncounterProfileId` encounter profile at session
creation and writes it into the resolved snapshot. Edit the character's encounter profile, not the
Drama setup.

### 4.2 Session creation (`RolePlayCreate.razor`)

- Step 1 gains an engine choice (two radio cards: "Classic role-play" and "Drama Engine") before the scenario pick.
  The choice is required; nothing is preselected.
- With Drama chosen, steps 2 and 3 are replaced by one "Drama session" step pre-filled from the scenario's setup and
  the engine settings, each value showing its source (A-20): tendencies and weights, tendency influence, crossing
  propensity scale, intensity floor / ceiling / pin, who controls the husband, arrangement, genesis mode (review or
  auto-accept), auto-play. A scenario whose setup fails validation cannot be chosen (the message names the problem
  and links to the scenario editor's Drama card).
- Create -> `RolePlaySession` with `EngineKind = Drama` + `DramaSessions` row in `Genesis` -> navigate to the genesis
  review page (or, in auto-accept mode, run genesis and open the workspace).

## 5. Genesis review screen (`DramaGenesisReview.razor`)

Implements B-193 DESIGN-SPEC section 8.2: sections for the cast, sexual selves (hard limits locked), relationships,
the marriage (with the climate paragraph), the click matrix (display bands), likely reasons, the arrangement, backstory
facts, and diagnostics. Each value shows its provenance badge and help. Actions: accept and start; edit a value
(pickers and sliders); re-roll a section; regenerate narrative proposals; start from an earlier session's seed;
cancel. Errors disable accept and name the field; warnings inform.

## 6. Minimal Drama workspace (`DramaWorkspace.razor`)

| Area | S2 behavior |
|---|---|
| Header | Title, scenario, clock (day and time of day), status, link to the session's debug events (existing debug page filtered by session id) |
| Transcript | Uses the shared `TranscriptEntryView` (section 7) per position and close; covert segments marked, private text styled distinctly; clock markers between steps; time skips shown as markers |
| Presence | Who is where (location list with agents) |
| Actions | Continue; free-text steer; storylet suggestions (top-k chips, picking one forces it); input as the operator-controlled agent (public or private); retry prose (same plan); retry step (new draws); auto-play N steps or until completed; all disabled while a step runs |
| Failure | A failed step shows its diagnostic code and message; state is unchanged; retry is offered |
| Completed | Banner with the basins reached per arc instance and the closing; further steps disabled (extend arrives in S5) |
| Images | Per moment, the existing scene-image entry point for the projected interaction (no new image UI) |

## 7. Shared transcript extraction (legacy touch point)

- New `DreamGenClone.Web/Components/Shared/TranscriptEntryView.razor`: renders one entry's body from an engine-neutral
  model `TranscriptEntry { Id, ActorName, Kind (User | Npc | Narrative | System), Segments: { Text, Style (Normal | Covert | Private) }[] }`
  using the same markup and CSS classes as today's `rw-interaction-text` block.
- `RolePlayWorkspace.razor`: only the per-interaction **text body** block inside the transcript loop is replaced by
  `<TranscriptEntryView Entry="..." />` (one `Normal` segment); toolbars, editing, alternatives, and the read cursor
  stay where they are. Done in razor micro-steps with a stronger-model review; the legacy transcript must render
  identically (the reviewer confirms the component's markup equals the removed block for a `Normal` segment; the
  operator checks a legacy session visually at the S2 demo).

## 8. Checklist per kind (I-16; G2 check 7)

For every S2 kind, a reviewer ticks: (1) listed with search and filters, (2) new from template or duplicate, (3) help
and a real example on every field, (4) pickers for every reference, (5) CEL builder with plain-language rendering and
live validation where the kind has CEL, (6) at least the previews named above, (7) validate-before-save with versions,
diff, revert, (8) markdown import / export. `DramaEditorChecklistTests` asserts the mechanical parts (every descriptor
field has help and a resolvable example; every reference field uses a picker; every CEL field uses the CEL editor;
every kind has a template).
