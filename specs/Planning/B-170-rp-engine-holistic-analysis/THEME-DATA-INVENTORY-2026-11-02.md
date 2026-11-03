# B-170 - Theme Data Inventory (2026-11-02)

| Field | Value |
|---|---|
| Source | Live dev DB (`DreamGenClone.Web/data/dreamgenclone.dev.db`), queried via `helpers/dbq.ps1` (read-only) |
| Purpose | Ground the "what happens to themes" question in the actual theme data before the tendency-model redesign |
| Companion | `README.md` Part 6, `DESIGN-QUESTIONS-2026-11-02.md` section F |

## 1. Theme roster (17 total, 13 enabled, all Category=Power)

| Id | Label | Weight | Enabled |
|---|---|---|---|
| exhibitionism | Exhibitionism | 4 | yes |
| exhibitionism-v2 | Exhibitionism V2 | 4 | no |
| exhibitionism-v3 | Exhibitionism V3 | 4 | yes |
| infidelity-brief-disappearance | Infidelity with Brief Disappearance | 3 | yes |
| infidelity-brief-disappearance-v2 | ... V2 | 3 | no |
| infidelity-brief-disappearance-v3 | ... V3 | 3 | yes |
| infidelity-public-discovery | Infidelity with Public Discovery | 3 | yes |
| infidelity-public-facade-v3 | Infidelity with Public Facade V3 | 3 | yes |
| infidelity-public-facade-v4 | ... V4 | 3 | yes |
| infidelity-public-facade-exhibition | Infidelity: Public Facade & Exhibition | 4 | yes |
| ntr-open-world | NTR Open World | 1 | yes |
| threesome-spontaneous-exclusion | Threesome with Spontaneous Exclusion | 3 | no |
| threesome-spontaneous-exclusion-v2 | ... V2 | 3 | no |
| threesome-spontaneous-exclusion-v3 | ... V3 | 3 | yes |
| threesome-spontaneous-exclusion-v4 | ... V4 | 3 | yes |
| threesome-stag-vixen | Stag & Vixen Threesome | 1 | yes |
| wife-reawakening | The Wife's Reawakening | 4 | yes |

The v2/v3/v4 pattern is itself evidence of the current authoring loop the operator dislikes:
themes are edited by cloning versions instead of changing behavior through data.

## 2. What the theme data actually contains (measured)

| Dataset | Count | Notes |
|---|---|---|
| Themes | 17 (13 enabled) | All Category=Power |
| Phase guidance rows | 85 | All 17 themes have BuildUp/Committed/Approaching/Climax/Reset guidance (NO Opening phase - opening is scenario-driven) |
| Themes with guidance markers | 5 | `[Pacing:*]` in 3 themes, `[ClimaxMode:*]` in 3 themes, 0 directive markers |
| Keywords | 1,701 in 42 groups | Detection signals for stat/theme scoring |
| Stat affinities | 85 | All 17 themes carry all 5 stats (Desire, Restraint, Dominance, Loyalty, SelfRespect) |
| Fit rules | 27 rules / 109 clauses | Character-alignment scoring for theme selection |
| Narrative gate rules | 210 | ~12 per theme; the retired gate machinery's burden is real |
| AI guidance notes | 336 across 9 sections | Prose hints per theme |
| Guidance points | 18 | Emphasis/avoidance markers |
| Stat decay overrides | 63 | Reset-phase decay tuning per theme |
| Successor links | 8 | Causality boosts between themes |
| Machine definitions | 2 (10 states, 8 transitions) | Only 2 themes use the state machine |
| Semantic event mappings | 226 | ~48-event taxonomy feeding theme scores |
| Semantic stat mappings | 230 | Event -> stat deltas (Desire 88, Restraint 55, Loyalty 46, SelfRespect 30, Dominance 7, Tension 4) |

## 3. The semantic event taxonomy (~48 events)

Core escalation (12 mappings each): emotional-surrender, excuse-cover, focus-shift,
forbidden-touch, tension-spike, desire-spoken, near-discovery, resistance-breaks,
seduction-push, exclusion-felt.

OtherMan seduction tropes (mapped 1:1 from `SeductionArchetypeCatalog`): otherman-charmer,
otherman-competent, otherman-confidante, otherman-dominant, otherman-mysterious,
otherman-protector, otherman-situational, otherman-tease.

Wife/husband reaction events: husband-attentive, husband-neglect-felt, lying-to-husband,
guilt-recommitment, guilt-suppressed, choosing-husband, boundary-asserted, loyalty-reaffirmed,
deep-regret, self-reclamation, emotional-transference, betrayal-committed, wife-desire-other,
wife-desire-others.

Explicit acts: orgasm, wife-orgasm, sexual-release, cum-on-face, wet-pussy, cock-reveal,
dual-stimulation, shared-pleasure, mutual-engagement, turn-taking, consensual-contact,
consensual-corruption, degraded. Plus encounter-completed.

**The gap:** there are NO motivation/why-she-cheats events. The taxonomy describes WHAT happens
(surrender, resistance breaks) and husband reactions, but not WHY she crosses. The plausibility
dimension the operator demands has no data home. `husband-neglect-felt` is the closest existing
signal.

## 4. Adjacent config surfaces (measured)

- Narrative gate profiles: 2. Husband awareness profiles: 4 (seed config for the stance model,
  design doc F.8). Willingness profiles: 1, Resistance profiles: 1 (seed config for wife stance
  authoring, design doc F.9).
  Character profiles: 46. Background character profiles: 0.
  Role definitions: 4. Theme-profile assignments: 18, all Tier=Neutral.
- The B-034 "wife willingness" machinery is config-thin (1 profile each) - the plausibility
  model has an obvious place to grow.
- ROUND-4 note (2026-11-03): `HusbandAwarenessProfile` is an obsolete type
  (`[Obsolete("Replaced by CharacterProfile - B-042")]`); Drama Engine agent priors are seeded from
  `CharacterProfiles`, not from the awareness/willingness/resistance tables (finding L1).

## 4b. Character-profile coverage (queried 2026-11-03)

| Role | Count | Archetypes |
|---|---|---|
| Husband | 17 | caring, controlling, cuckold, fantasy-driven/hotwife, hidden voyeur, oblivious (x2), proud hotwife partner, resentful/bitter, shocked/confused, stag/confident, suspicious, swinger (x2), trying-to-recover, workaholic, young/inexperienced |
| Wife | 16 | cheating, curious/exploring, drifting, dutiful/asexual, empowered, loyal, neglected, manipulative/calculated, nympho, prude, religious/guilt-ridden, shy/reserved, hotwife, trapped/financially-dependent, trophy/status-conscious, vixen |
| OtherMan | 13 | boss/authority, bull, charmer, cocky, coworker, ex-boyfriend, experienced older, jedi master, nerd, nice guy, rival, vulnerable/needy, young eager |
| Background | 0 | EMPTY - supporting cast (friends/family) has no profiles yet; must be authored for requirement 6 |

Mapping: the Husband set maps onto the F.8 stance axes; the Wife set onto the F.9 axes + W9
reason catalog; the OtherMan set onto the F.5 seduction tropes + the new pursuer-vs-opportunist
strategy axis. Gaps: (a) no relationship-origin field anywhere (best friend / acquaintance /
coworker / friend's husband / random - new scenario character data, W10); (b) no background
profiles; (c) no explicit strategy axis on OtherMan profiles. `BaseStatProfiles` is EMPTY
(legacy); `CharacterProfiles.CharacterStatsJson` is the live stat store.

## 5. Decomposition: how each theme dataset survives the retirement

> **ROUND-4b (2026-11-03): SUPERSEDED** by the fate map in `CONTENT-MIGRATION-PLAN.md` section 4, which covers every
> legacy content type (not only theme data) and names the conversion method and slice for each. "Purge" and "retired"
> below apply to formats and mechanisms, never to the knowledge they hold: guidance prose, AI notes, gate rules, and
> machine beats are mined into storylets, contracts, boundaries, and arc recognizers (round 4c). The counts in this
> document came from the dev database on 2026-11-02; the round-4b snapshot inventory differs for some tables (for
> example, semantic event mappings: 165 rows over 48 event ids). `CONTENT-MIGRATION-PLAN.md` section 3 has the
> snapshot counts, and the migration re-runs the `b170-*.sql` queries against the working database.

| Current dataset | Fate in the tendency model |
|---|---|
| Theme identity (label, weight, category) | Survives as tendency identity + weight |
| Phase guidance/directive prose (85 rows, the script) | REPLACED by a per-theme escalation curve (see design doc F.2): milestones on a normalized arc + tempo; the gradual-build property lives here |
| Keywords (42 groups) | Survive as tendency detection signals + event vocabulary |
| Stat affinities (85) | Survive as tendency stat pressures |
| Fit rules (27/109) | RETIRED as a mechanism; their function (does this tendency fit THIS character's state) is absorbed by W9 reason-fit + W10 compatibility - keeping them would duplicate those models |
| Narrative gate rules (210) | RETIRED with gates; replaced by escalation-curve milestones + plausibility gate |
| AI guidance notes (336) | Rewritten as tendency guidance or dropped (purge OK) |
| Semantic event/stat mappings (~456 rows) | Survive; taxonomy EXTENDED with motivation/reason events |
| Successor links (8) | Survive as tendency-transition boosts |
| Machine definitions (2) | Retired; valuable beats become event templates |
| Stat decay overrides (63) | Survive (decay re-keyed to arc resolution) |
| Seduction archetypes (8, catalog + events) | Survive as per-other-man trope profiles (design doc F.5) |

## 6. Internal research corpus (specs/v2/ThemeDefinitaions/)

- seduction.md: full seduction dynamics (slow burn, catalyst, push-pull), keyword groups,
  stat affinities, fit logic. This is the "why/how she crosses" seed material.
- character-stat-presets.md: stat presets per archetype.
- infidelity-*.md (4 variants), threesome-*.md, theme-template.md: the authoring format
  currently imported via `RPThemeService.ImportFromMarkdownAsync`.
- suggested-themes.md in specs/Planning: additional theme ideas.

These documents are the authoring corpus for the tendency/motivation catalogs.

## 7. Non-theme scripting surfaces (ROUND-4, verified 2026-11-03)

Theme data is not the only script. These surfaces also dictate behavior, survive a theme-only retirement, and are on
the cutover inventory (`ARCHITECTURE-V2.md` section 22.3, backlog B-191). The Drama Engine never ports them.

| Surface | Where | What it scripts |
|---|---|---|
| Global episodic Climax beat sheet | `ClimaxBeatEntry` rows (stages 1-8, sub-beats such as "First Kiss"); cursor in `RolePlayEngineService.cs:5143`, `:5158-5197`; opted in by the `[BeatStyle:episodic]` guidance marker (not counted in section 2) | A fixed sexual-escalation ladder 1a -> 8g advanced by turn counters (`MinTurnsBeforeAdvance`) for every episodic theme |
| Primer mandates | `SystemPrimerSlot.cs:44-47`, `:76`, `:81`, `:87` | The other man must "execute the assigned seduction behaviors in this response"; "Your actions should serve this theme's arc"; "short, explicit beats to execute this turn"; a fixed meals/chores/recreation/sleep routine |
| Default opening | `ScenarioGuidanceSlot.cs:24`, used at `:61-63` when a scenario has no opening text | Hardcodes "a settled, long-established couple with a sex life that matches their stats" |
| Steer-option generator | `SteerGenerationJobHandler.cs:200` | "Every option must clearly align with the active theme and this phase guidance" |
| Derived formulas | `RolePlayDerivedFormulaEvaluator.cs` | 13 behavioral formulas in code (incl. willingness), missing dimensions default to 50 |
| Encounter-completed definition | `RolePlayEngineService.cs:5796` | The event description used by sync encounter detection is hardcoded in code, not config |
