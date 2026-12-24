# RESEARCH — Reasons a Married Woman Cheats (for the Drama Engine's wife actor)

State: research, not implementation. Created 2026-12-22 for the operator's concept: *the wife actor has a
reason for cheating* — a persistent, authored-or-derived motive that shapes how and why she strays.

Evidence tags: `[web]` = fetched research this session; `[code]` = read in the repo; `[lit]` = established
literature cited from knowledge, not re-fetched this session; `[inference]` = design reasoning, not verified.

---

## 1. What the research says

### 1.1 The headline findings `[web]`

- **Marital dissatisfaction is the #1 reason for both sexes**; for women specifically the dissatisfaction is
  usually **emotional**, not sexual — men cheat more when sexually unsatisfied, women when emotionally
  unsatisfied (Sheppard 1995, via Wikipedia *Infidelity* §Causes).
- Roscoe, Cavanaugh & Kennedy: women's **number one reported reason for infidelity is relationship
  dissatisfaction**; men name lack of communication/understanding/sexual incompatibility instead.
- Glass & Wright: women who have **both** an emotional and a physical affair are the **most dissatisfied**
  of all — the affair type tracks the depth of the marital gap.
- Treas & Glickman (GSS 2000): the predictors are stronger sexual interest, permissive sexual values,
  **lower satisfaction with partner**, **weaker network ties to the partner**, and **greater opportunity** —
  motive AND circumstance together.
- Helen Fisher (anthropologist): people cheat to **supplement the marriage, solve a sex problem, gather
  attention, seek revenge, or add excitement**; biologically, attachment and libido are separate brain
  systems, and a woman can satisfy the love-system without it being aimed at her husband.
- Demographics/opportunity: education, urban living, less religiosity, liberal values, more chances to
  meet potential partners, and age all raise likelihood.
- Timing patterns: women's infidelity likelihood **peaks around the seventh year of marriage**; recent
  generations cheat at higher rates in newer marriages; women with **financial independence and power**
  cheat more; sensation-seeking explains part of the gender gap.

### 1.2 The motive taxonomy (synthesis) `[web]` `[lit]`

Grouped for engine use — each is a distinct **reason family** with its own behavioral signature:

| # | Reason family | What it is | Evidence |
|---|---|---|---|
| R1 | **Emotional neglect / starved** | She feels unseen, unheard, taken for granted; the affair is where she is finally *seen*. | Sheppard 1995; Roscoe et al.; Trost 1995 `[lit]` |
| R2 | **Sexual dissatisfaction** | Desire mismatch, loveless sex, a husband who stopped touching her. | Sheppard 1995; Fisher's "solve a sex problem" `[web]` |
| R3 | **Falling in love with someone else** | Not planned — attraction happens; the affair is love, not protest. | Fisher's attachment/love system `[web]`; Glass & Wright's emotional-affair stage `[lit]` |
| R4 | **Need to feel desired / validation** | Low self-worth inside the marriage; the other man's attention restores her. | Trost 1995; Fisher's "gather more attention" `[web]` |
| R5 | **Revenge / anger** | Punishing the husband for a wrong (neglect, his affair, control). | Fisher's "seek revenge" `[web]`; Trost 1995 `[lit]` |
| R6 | **Novelty / excitement** | The marriage is fine but stale; she wants the aliveness of the new. | Fisher's "more excitement" `[web]`; sensation-seeking finding `[web]` |
| R7 | **Situational / opportunity** | No underlying motive — alcohol, a trip, a separation, a moment; "it just happened." | Treas & Glickman's opportunity factor `[web]` |
| R8 | **Identity / life transition** | Midlife, new motherhood, empty nest — she is not leaving the husband, she is chasing the woman she was. | `[lit]` (life-transition literature) `[inference]` |
| R9 | **Compartmentalized / entitled** | The marriage is fine; the affair is a separate compartment; she never feels she betrayed anything. | Glass & Wright's sex/love separation finding `[web]` |
| R10 | **Loveless marriage / inertia** | Staying for the kids/habit; the affair is the only live thing in her life. | Glass & Wright dissatisfaction gradient `[web]` |
| R11 | **Physical superiority of the other man** | He is genuinely attractive and obviously well-endowed; the husband is small and not good in bed. The comparison is the point — she sees what she is missing. | fantasy-fiction extension §1.3 `[inference]` |
| R12 | **He is pursuing her** | The chase itself is the trigger: he wants her, openly and persistently, and being wanted by a real candidate undoes her loyalty. | fantasy-fiction extension §1.3 `[inference]` |
| R13 | **She wants a good long sex encounter** | Pure appetite: she wants marathon, unhurried, good sex — the thing her husband never gives her — and she goes where it is offered. | fantasy-fiction extension §1.3 `[inference]` |

### 1.3 Fantasy-fiction extension (NSFW, operator-stated 2026-12-23) `[inference]`

The engine is fantasy fiction and NSFW, so the taxonomy is extended with three physically/explicitly-driven
reason families beyond the psychological literature:

- **R11 — the other man is physically superior.** He is really attractive and it is obvious he is well hung;
  the husband is small and not good in bed. The engine should treat this as a *comparison fact* the wife
  holds: his body against hers in memory, the size difference noticed mid-act, the husband's inadequacy
  recalled. This extends R2 (sexual dissatisfaction) from "mismatch" to "she knows exactly what better feels
  like."
- **R12 — he is pursuing her.** Not a vague attraction: an active, visible pursuit — he asks, touches,
  invites, persists. The pursuit beats are the engine's warm-up ladder for this reason; her resistance is
  thin because being wanted by a real candidate is the whole motive.
- **R13 — she wants a good long sex encounter.** Appetite-driven: she wants long, thorough, repeated sex —
  multiple rounds, the long encounter her marriage never provides. The affair is booked on appetite alone,
  no grievance required; the pacing is slow and extended by design, not by neglect.

These three compose: R11+R12 is the classic "he's gorgeous and he's after me" setup; R13 can stand alone
("I just want good sex") or stack on either. Engine hooks: R11/R13 feed the act selection and staging
(long, multi-round encounters; explicit size/quality comparison prose), R12 feeds the OtherMan's beat
schedule (pursuit beats before the crossing), and all three read the same willingness gate — appetite and
comparison raise Desire, which is already the formula's dominant term.

Glass & Wright's stage model `[lit]` matters for pacing: affairs typically open through a **window of
vulnerability** (a stretch of neglect or conflict), turn at a **specific moment** with the other man, then
go **secrete**, then deepen, then face **crisis or exposure**. Women's emotional affairs are reported to
run longer (months) than men's physical ones — the reason family predicts the *duration and depth* curve.

---

## 2. What the repo already has (the four fragments) `[code]`

1. **BetrayalGravity** (`DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/BetrayalGravity.cs`) — the
   cheating gradient: SexThreshold=80, guilt bands, and a **post-act justification clause** ("it was only a
   handjob", `content/drama/FactType/self-justified.md`). This is *after-the-fact* self-justification — the
   closest existing thing to a "reason", but it is generated by the act, not authored beforehand.
2. **Neglect-as-motive term** (`DreamGenClone.Application/RolePlay/WifeWillingnessCalculator.cs`) — the
   willingness formula already carries a neglect input: `50 + (Desire−Loyalty)×0.5 + (SedRecept−BoundFirm)×0.5
   + neglect×0.25`, verdict bands 40/70, ceiling `min(Desire, willingness)`. Neglect is the only *motive*
   term in the whole formula — R1 is already half-implemented as a number.
3. **SeductionArchetypeCatalog** (`DreamGenClone.Domain/StoryAnalysis/SeductionArchetypeCatalog.cs`) — 8
   OtherMan archetypes (B-081). They decide *who* seduces her; nothing yet says *why she lets herself be*
   seduced by that particular kind of man.
4. **Abandoned MotivationScore research** (`specs/001-wife-resistance-motivation/`) — a motivation score
   was designed and never persisted (B-034 defect #2). It is the nearest prior attempt at exactly this
   concept and can be mined for its motive list when the design item starts.

**Verdict:** no explicit "reason for cheating" concept exists anywhere in the code or content. The pieces
above are motives-in-pieces: a neglect number, a post-hoc justification, a who-list. The concept to build is
the *why-list* that binds them.

---

## 3. Design implications for the engine `[inference]`

- **A reason is authored at genesis, not inferred mid-scene.** Genesis (invariant I-19) picks the wife's
  reason family from a pluggable catalog (REQ-X1) — the same way it picks her hard limits — and stores it as
  persistent actor knowledge. The night then *acts out* the reason; it never invents one after the fact
  (the self-justified mechanism stays as the *rationalization layer on top*, not the cause).
- **The reason drives four observable behaviors:**
  1. **Who** — which OtherMan archetype attracts her (R3/R4 → the attentive listener; R6 → the exciting
     stranger; R7 → whoever is present; catalog = SeductionArchetypeCatalog).
  2. **When** — the window of vulnerability (R1/R10 → after a neglect beat; R7 → opportunity beats only).
  3. **How fast / how deep** — R3/R1 run long and emotional; R6/R7 are short and spontaneous.
  4. **After** — the post-reveal stance: guilt and repair (R1/R3), deflection and compartmentalization
     (R9), or blame-the-husband (R5). This is what BetrayalGravity's guilt bands and justification clause
     should be *reading from*, not generating from scratch.
- **Willingness stays the gate, the reason is the flavor.** The WifeWillingnessCalculator verdict bands
  decide *whether* she crosses; the reason decides *how the crossing reads* in prose, choice, and
  consequence. Neglect (R1) already feeds the formula; the other nine reasons feed selection and staging,
  not the number.
- **Operator surface:** the reason should be visible/editable in the genesis/actor editor (no code-only
  defaults — RP engine rule), and scenario data may constrain the allowed reason set per scenario.

---

## 4. How reason and willingness relate (proposed model, operator-approved 2026-12-23) `[inference]`

**Layers, not peers.** Reason is the *authoring* layer (genesis data, persistent actor knowledge).
Willingness is the *gate* layer (computed per beat from stats). Reason never reads the gate; the gate never
reads reason directly.

**Reason feeds the gate's inputs, through stats.** Each reason family maps to the exact terms the formula
already uses `[code]` — `50 + (Desire−Loyalty)×0.5 + (SedRecept−BoundFirm)×0.5 + neglect×0.25`:

| Reason | Feeds |
|---|---|
| R1 neglect | the `neglect` term (already wired) |
| R2 / R11 / R13 (dissatisfaction, comparison, appetite) | raises `Desire` |
| R12 (his pursuit) | raises `SeductionReceptivity` |
| R9 / R10 (compartmentalized, inertia) | lowers `Loyalty` |
| R5 revenge, R8 identity | act-selection pressure, not the number |

So the chain is: **genesis authors reason → reason sets stat tendencies → willingness computes from stats →
bands decide**. One path, no side channel.

**Reason changes the *reading* of the gate, never the bands.** Thresholds stay fixed (40/70, ceiling
`min(Desire, willingness)`) — no per-reason thresholds, no hidden branches (repo rule). What reason decides:
*who* the other man is, *which beat* opens the window, *how* the crossing is staged (length/depth — R13 gets
the long multi-round encounter), and the *after-stance* (guilt/repair vs deflection vs blame), which is what
BetrayalGravity's guilt bands and justification clause read from.

**Stacking.** Reasons compose (R11+R12, R13 over R2). Stat contributions sum; the *dominant* reason picks
the prose and staging, secondaries color the justification clause.

**Determinism and failure.** Same genesis + same night = same outcome (reason is data, not inference).
Missing reason fails fast — no default reason (RP engine rule). Operator edits to reason only take effect
through the replay/rewrite surfaces (REQ-N12/N13), which recompute stats and re-run the gate.

---

## 5. The two-axis model — her drive × his deficit (adopted 2026-12-23) `[inference]`

The engine is fantasy NSFW fiction, so the model is not "bad husband" — it is **every marriage has a
deficit, and the deficit is what the affair supplies**. The husband can be perfect in bed and still fail
somewhere else; that somewhere is the reason. A reason is a *pair*: (her drive, his deficit). The flat
R1–R13 list (§1.2/§1.3) is kept as a cross-reference appendix (§6); the two-axis model is the authority.

### 5.1 Axis A — her drive (what the affair supplies)

| Drive | What she reaches for | Flat cross-ref |
|---|---|---|
| D1 emotional being-seen | to be noticed, heard, wanted emotionally | R1 |
| D2 sexual satisfaction / quality | good sex she is not getting | R2 |
| D3 passion & aliveness | excitement, novelty, feeling alive | R6 |
| D4 validation / feeling desired | to be wanted by someone real | R4 |
| D5 appetite | a good long encounter, multiple rounds | R13 |
| D6 autonomy / self | the woman she was, before the marriage | R8 |
| D7 revenge / balance | punishing a wrong, evening the score | R5 |
| D7' nothing — compartmentalized | the drive is zero by choice; the affair is a separate compartment | R9 |

### 5.2 Axis B — his deficit (the husband's flaw, any domain)

| Deficit | What he is | Notes |
|---|---|---|
| H1 absent / workaholic / neglectful | never there | feeds D1 directly |
| H2 sexually inadequate | small, not good in bed | R11's husband; feeds D2/D5 |
| H3 overly needy / clingy / smothering | neediness that squeezes the air out | feeds D3/D6 |
| H4 jealous / controlling / possessive | monitors, distrusts | feeds D4/D6 |
| H5 emotionally flat / boring / takes her for granted | fine on paper, dead in practice | feeds D1/D3 |
| H6 critical / nagging | walks-on-eggshells | feeds D4/D6 |
| H7 absent in practice | deadbeat dad, out all night | feeds D1/D5 |
| H8 none | he is fine; the deficit is hers | feeds D7'/R10 inertia |

### 5.3 The cell is the reason

A **cell** = (drive, deficit) pair. The cell names the reason and its staging. Examples:

- H3-needy + D3-aliveness → she cheats with the exciting stranger; his neediness smothers the aliveness.
- H4-jealous + D4-validation → she cheats to feel desired by someone who does not monitor her.
- H2 + D2 → the size/quality comparison (R11); the affair is the measurement.
- H1 + D1 → the neglect affair; she goes where she is seen.
- H8 + D7' → no villain; compartmentalized, "the marriage is fine, this is separate."
- H8 + D5 → pure appetite; she just wants a good long encounter and books one.

H8 cells are the "no villain" cases — still a reason, just hers.

### 5.4 Engine consequences

1. **Genesis authors the cell** (drive + deficit), stored as persistent actor knowledge. Total mapping —
   no default cell, fail fast if missing (RP engine rule).
2. **The cell drives stat tendencies** (same feed table as §4) and the after-stance.
3. **The OtherMan archetype is chosen to compensate the deficit** — the 8-archetype catalog maps each
   archetype to the deficits it answers.
4. **Operator edits the cell** in the genesis/actor editor; replays/re-rolls re-run the gate from the new
   cell (REQ-N12/N13).
5. **The cell never replaces the gate** — willingness still computes from stats and fixed bands; the cell
   decides who/when/how-staged/after-stance and the prose.

---

## 6. Sources

- Wikipedia, *Infidelity* — §Incidence, §Causes, §Cultural variation (fetched 2026-12-22): Sheppard 1995;
  Roscoe/Cavanaugh/Kennedy; Glass & Wright; Treas & Glickman 2000 (GSS); Helen Fisher; blow/Hartnett 2005;
  pregnancy/paternal-discrepancy studies cited there.
- `[lit]` (established, not re-fetched): Shirley Glass, *Not Just Friends* (stage model, timing claims);
  Francisco Trost 1995 (women's motive list); Esther Perel (affairs as return to the self); attachment-style
  literature.
- Repo: the four fragments in §2, each named by file.