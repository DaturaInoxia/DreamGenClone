# B4 — the other-man wiring audit (read-only, 2026-12-01)

**The plan step.** `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §4 Phase B, step **B4** (*"one table: for origin, entanglement,
discretion, pursuit, persistence — which storylets read each. Scopes C5."*).

**What this is.** A static audit of the content pack and the catalog at commit `671450d3`, pack `drama-core@1.9.1`
(704 entries, 89 `DimensionDefinition`s, 288 storylets). For each of the five named dimensions it answers: does the
dimension exist, and which storylets READ it for the other man? "Read" means the storylet's `preconditions`, `interest`
or a check `propensity` references it — the paths that can change eligibility, salience or an outcome. Effects are
reported separately ("write") because a writer that no reader consumes moves nothing. No engine or content was changed.

**How to reproduce.** For each `content/drama/Storylet/*.md`: parse the payload, and match
`agent(wife|husband|other|other2|background).<path>` in preconditions + interest + check propensities (reads) and in
effects (writes).

## The table

| dimension | where it exists | READ for the other man? | storylets that read it | verdict |
|---|---|---|---|---|
| **origin** | `OriginType` catalog (**15** entries), `ScenarioSetup.pairs[].originTypeId`, `DyadSeed.OriginTypeId` — genesis seed and its backstory facts only | **no** — 0 storylets reference `origin` at all (any role) | — | **dead label.** Origin reaches genesis (which origin a pair has) and the seed's backstory, and no selection, check or beat reads it. A best friend and a random man are the same night once genesis is over. |
| **entanglement** | **nowhere** — no `DimensionDefinition` is named entanglement; 0 hits in code and 0 in content | **no** — it does not exist | — | **missing dimension.** There is nothing to read and nothing to write. |
| **discretion** | `disposition.discretion` (registry; `om.nice-guy` ranges 65–85, `om.dominant` 5–30) | **no** — 0 readers for `agent(other).disposition.discretion`; the 6 readers are 4 for the WIFE and 2 for the HUSBAND | `affair.cover-story`, `affair.double-life`, `affair.familiarity`, `affair.near-miss` (wife); `facilitate.ask-for-it`, `frame.camera.plant` (husband) | **not wired for him.** His discretion never decides whether he keeps or leaks the affair; only hers and the husband's do. |
| **pursuit** | `drive.pursuit` (registry; `om.nice-guy` 25–45, `om.dominant` 70–90) | **yes, partially** — 9 readers: 7 for `agent(other)` and 2 for `agent(other2)`; one WRITE | reads: `compete.courted`, `compete.courted-again`, `theme.wife-reawakening.spark/pattern/risk/peak/after` (other); `rival.one-ups`, `rival.opportunity` (other2). write: `facilitate.encourage-him` adds to `agent(other).drive.pursuit` | **partially wired.** It moves the *interest/eligibility* of the competition and reawakening families; none of his own `om.*` checks reads it, so it changes which beats he is offered, not how his own beats resolve. |
| **persistence** | `drive.persistence` (registry; `om.nice-guy` 0–20, `om.dominant` 65–95) | **yes, once** — `agent(other2)` only | `rival.withdraws` (its interest) | **nearly dead.** Only the two-man rivalry family, and only salience: a persistent pursuit never survives a refusal, never returns after a set-back, and never wears her down outside that one beat. |

### What his character *does* reach (for contrast)

His *personality* is not entirely unwired: his own `om.*` checks read `disposition.assertiveness`,
`disposition.conscience`, `disposition.impulseControl`, `disposition.selfRegard` and `sex.libido` (B3 measures
`om.flirt`/`om.pursue`/`om.claim` moving: 0.4818 → 0.2901 and 0.60 → 0.925 on the acceptance seed). So the defect is
specific, not total: **his personality moves the *odds* of his own beats; the five named dimensions do not move *what he
does*.**

## What C5 needs, dimension by dimension (scoping, not a design)

- **origin** — the 15 authored origin types exist with backstory facts. C5's proposal is to give them catalog CEL
  effects/readers so a `husband best friend` and a `random man` behave differently (e.g. a hidden-history fact that
  specific beats read). Nothing to build a new vocabulary from: the entries are there.
- **entanglement** — a new dyad dimension plus expression beats (asks for more, possessive, pushes to take her away)
  feeding the arc basins that already exist. This is the one genuinely new state in C5.
- **discretion** — his side never leaks. The wife's disclosure machinery (`affair.*`) and the husband's
  (`frame.camera.plant`) are the model; his needs its own beats (brag, let it slip, be seen with her).
- **pursuit** — already read for *offers*; C5's gap is that his own beats' checks ignore it, so a persistent man and a
  casual one resolve the same asks.
- **persistence** — one salience reader in the rivalry family; no beat survives a refusal. C5's `om.*` breadth work per
  `OM-FAMILY-DESIGN.md` is where this lands.

## Limits of this audit

- Static: it says which paths the *content* references, not how often a beat is selected in a night. B3's instrument is
  the dynamic counterpart.
- It covers the five named dimensions only. The dyad and location paths he also depends on (attraction, privacy) are
  wired and out of scope here.
- It does not judge whether each reader is *well tuned* (a weight can be 0.02 and still be "wired"); it answers "is
  there a reader at all", which is the question C5's scope needs.
