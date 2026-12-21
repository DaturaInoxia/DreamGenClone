# MATRIX — what each wife will do

**Status: authored 2026-11-29 because the matrix did not exist.** The act catalogue (D-088) carried tiers and gates; the
presets carried dimension ranges; nothing mapped one onto the other. This page is that map.

**How to read it.** It is not a script — it is what her dimensions *imply*. The same preset on two nights can land in
different cells (the other man, the husband, the draws); the matrix sets the **reach** and the **preference**, not the
plot.

---

## 1. The driver dimensions

| dimension | what it decides |
|---|---|
| `disposition.exhibitionism` | whether she displays/flashes to entice at all, and how far (facade) |
| `disposition.boundaryFirmness` | how far up the ladder she can go *at all* |
| `disposition.conscience` | guilt, aftermath, confession; raises the cost of each step |
| `disposition.receptivity` | how quickly another man's move lands; the first-act threshold |
| `disposition.attachment` | devotion to the husband — the brake, and what she protects |
| `disposition.riskTolerance` | whether she does it where she can be caught (facade vs private) |
| `sex.libido` (sexual self) | how often she wants it; how early the erotic acts appear |

## 2. The eight wives

| preset | exhib | boundary | conscience | receptivity | attachment | what it means |
|---|---|---|---|---|---|---|
| **uninhibited** | 80–100 | 0–15 | 10–85 | 75–100 | 5–30 | flashing and facade are *natural* to her; an erotic act can be the first thing she does; a brief handjob with no warm-up is in character |
| **confident** | 50–70 | 65–85 | 60–80 | 10–30 | 30–50 | will display deliberately, but *chooses*; will not be led quickly (low receptivity); the act is her decision |
| **calculating** | 35–70 | 25–70 | 25–40 | 25–65 | 15–30 | display as leverage; the act is transactional; pace depends on what she gains |
| **curious** | 10–30 | 45–65 | 55–75 | 30–50 | 50–70 | explores slowly; asks; warm-up matters; rarely the first to escalate |
| **drifting** | 15–35 | 10–30 | 15–35 | 40–60 | 20–40 | low boundary, low guilt — the act is easy *if* someone leads; passive, not initiating |
| **conflicted** | 0–20 | 65–85 | 75–95 | 15–35 | 25–45 | wants it and hates it; **starts, then stops**; the pull-back is the signature |
| **reserved** | 0–10 | 75–100 | 80–100 | 0–15 | 55–75 | almost nothing lands; if it happens it is slow, private, and late |
| **devoted** | **0–15** | 75–95 | 85–100 | 20–28 | 65–85 | cheating is possible but **starts with rubbing over clothes**, not a blowjob; guilt is high; the facade is nearly impossible |

## 3. What she will do first (the first-act preference)

| preset | first act | why |
|---|---|---|
| uninhibited | `act.manual.him` (3a) or `act.oral.him` (5b) — straight to it in a brief escape | receptivity 75–100, boundary ~0, no warm-up needed |
| confident | display first, then `act.kiss` → `act.manual.him` — she sets the pace | low receptivity, high boundary: *she* escalates |
| calculating | display → `act.touch.clothed` → the act she planned | display as leverage |
| curious | `act.kiss` → `act.neck` → `act.touch.clothed` | exploratory, needs the build |
| drifting | whatever he starts: `act.touch.clothed` / `act.grind.clothed` | passive |
| conflicted | `act.kiss` → `act.hold` → **withdraws** | the stop is the character |
| reserved | `act.gaze` → maybe `act.kiss` much later | near-nothing |
| **devoted** | **`act.touch.clothed` (rubbing over clothes) → `act.grind.clothed`**; a handjob only after a long build and with guilt | boundary 75–95, conscience 85–100, receptivity 20–28 |

## 4. Ladder reach (the ceiling per preset)

| preset | highest tier in a night | penetration |
|---|---|---|
| uninhibited | 8 | likely, often |
| confident | 7–8 | her decision, later |
| calculating | 6–7 | transactional |
| curious | 5–6 | rare, late |
| drifting | 5–7 | if led |
| conflicted | 3–4, then withdrawal | rare |
| reserved | 2–3 | very rare |
| devoted | **2–3**, rarely 4 | rare, and costly |

## 5. How the engine should read it

Each preset declares, as data:
- **`reachCeiling`** — the highest tier it can reach (above the ladder, a hard cap);
- **`firstActPreference`** — the acts whose propensity it multiplies;
- **`displayAffinity`** — the multiplier on `display.*` (the facade/flashing family);
- **`pacePerTier`** — how many beats a tier typically takes;
- **`withdrawal`** — the probability of stopping at each tier (conflicted high, uninhibited ~0).

Then the selection is: `propensity(act) = f(her dimensions, his dimensions, state) × displayAffinity × firstAct ×
reachCeiling`. The ladder stays as the *internal* order once a scene is under way; the ceiling comes from her.

## 6. The devoted example, worked

Devoted: exhibitionism **0–15** → `display.*` is essentially never chosen (a 0–15 exhibitionist does not flash a man
to entice him). Boundary 75–95 → the reach ceiling is 2–3; `act.touch.clothed` and `act.grind.clothed` are reachable,
`act.manual.him` is a stretch at the top of the night, `act.oral.him` is out of character. Attachment 65–85 and
conscience 85–100 → after each step the cost rises; the aftermath is guilt, not afterglow.

So a devoted wife **can** cheat in a night — but the session should show *rubbing over clothes*, not a blowjob. That is
the matrix's job, and it is exactly the distinction the current engine cannot make.

## 7. Rulings (2026-11-29)

### 7.1 IT IS ALREADY IMPLEMENTED — the cheating gradient (operator was right)

The willingness model exists in the engine, authored as **`BetrayalGravity`** (`Catalog/Payloads/BetrayalGravity.cs`):

```
act                                   gravity  band
touch through clothes / kiss / groping     10  contact
undressing, bare skin                      15  contact
her hand on him / his hand on her          25  hands
touching each other                        28  hands
grinding naked                             30  hands
fingering                                  35  hands
handjob                                    40  hands
two hands at once                          42  hands
oral (giving or receiving)               45-50  mouth
intercourse (penetration)                  80  sex
group act (any)                         85-95  sex
```

- **Per-act willingness ceiling:** an act is ineligible at or above its own threshold, so *"she may allow a handjob and
  refuse intercourse in the same night"* — one gate per act, never one gate for the whole ladder.
- **`SexThreshold = 80`:** at/above it the act **is** sex, self-justification is unavailable and guilt lands in full;
  below it `BetrayalPass` writes `self-justified` and dampened guilt, and the clause *"it was only a handjob"* must be
  on the page.
- **The resistance curve** (`CeilingSpan = 0.225`): intercourse (80) shuts at 0.62, a blowjob (45) stays eligible to
  **0.69875**, a handjob (40) to 0.71. (That 0.69875 is the number in `DesireAcceptanceTests` — it is the blowjob
  threshold, not a bug.)
- The legacy `WifeWillingnessCalculator` (`Application/RolePlay`) already computes the willingness to cheat from
  desire/loyalty/seduction-receptivity/boundary/attentiveness/intimacy-availability, resolves **NO / MAYBE / YES**
  (40/70) and a **ceiling bounded by desire**.

**So the model is not missing. The input is.** Verified on the active pack:

```
act.* with a betrayalGravity : 0 of 29   ← all MISSING
other storylets with one     : collect.* and the retired ladder
```

`BetrayalGravity.cs` says it itself: *"A missing weight on an intimate act is a conversion error, not a zero."* The
conversion from the retired ladder rungs to the 29 acts dropped the weights, so the per-act ceiling has nothing to
compare, `BetrayalPass` has nothing to write, gravity never accumulates, and the gates fall back to "every act
reachable for every seed" (D-088). That is why the cast does not shape the night — not a missing design.

**The fix is content, not design:** author `betrayalGravity` + `betrayalWhat` on the 29 acts from the table above, and
keep the existing per-act ceiling. Then a devoted wife's resistance decides that she allows the handjob and refuses
intercourse, and the same code shows it on the page.

### 7.2 Pace vs ceiling — different axes (proposed)

`pace = f(libido, arousal, receptivity)`; `ceiling = f(boundaryFirmness, conscience)`; `withdrawal = f(conscience,
attachment)`. Devoted + high-libido is coherent: she wants it fast and stops at 4.

### 7.3 Desires and fantasies — weight, not permission (proposed)

A fantasy may add **+1 to the ceiling while it is active**, and only when the base already allows it; it never
bypasses boundary. It is a motive, not a key.

### 7.4 Husband and other man — separate matrices (proposed)

- **Other man:** assertiveness → how fast he leads; experience → how far he pushes; appeal → whether her receptivity
  threshold is met.
- **Husband:** perceptiveness + attentiveness → interruption and noticing (F-003: `husband.watchful` uses libido only
  today); compersion → encouragement; jealousy → confrontation.
## 7. Open questions (the user's call)

1. Is the **reach ceiling** a hard cap (devoted can *never* reach 5) or a soft one (possible but rare)?
2. Does `sexself` (libido) or the personality preset own the **pace**, when they disagree (devoted + high-libido)?
3. Should a preset's `desires`/`fantasies` override the matrix when they name an act (e.g. a devoted wife whose fantasy
   is exhibitionism)?
4. Do the husband and the other man get their own column (his perceptiveness → interruption; his assertiveness →
   how fast he leads)?
