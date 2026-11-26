# D-063 — CLAIM, MODES AND THE HUSBAND AXIS (implementation handoff)

**Status:** design settled with the operator (2026-11-26). Ready to build.
**Depends on:** **D-064** (the affect model). The mode weights below read her dimensions, and those dimensions barely move
in the current build (`be1a52d0`: arousal 25 → 24.75 across twelve beats). D-063 can ship first, but the night
will not *feel* the stats until D-064 makes arousal swing.
**Backlog item:** D-063 (P0). Related: D-055 (claim demand set), D-044 (consent is a decision),
`OM-FAMILY-DESIGN.md` (the family this belongs to).
**Observed in:** session `be1a52d0` beat 9 — Dean's demand contained *"Ken hears it from you before the coffee's
on"*, while the engine recorded only `decided{answer: agreed, demand: commit}`. The husband axis was never
recorded.

---

## 1. The model: two axes

### Axis A — her choice (on the `decided` fact)

| mode | what she decides |
|---|---|
| **refuse** | no. A loyal wife may also **tell her husband about the advance** and let his reaction inform her |
| **test-him** | mention the advance and watch what he does with it — a *probe*, not a permission ask |
| **secret** | be alone with him, behind Ken's back — her willingness to cheat, on her own account |
| **facade** | tell Ken something true that hides the intent |
| **permitted** | act on an arrangement or a permission he has actually given |
| **include** | bring him in — threesome or cuckold |

### Axis B — his stance (own fact)

| stance | meaning |
|---|---|
| **unaware** | he does not know; nothing granted |
| **suspects** | he has a reading, has not acted |
| **passive-allow** | he knows and gives no sign — permission by silence |
| **prefers-not-to-know** | wants her satisfied, wants no detail and no watching |
| **watches** | wants to see it (openly or secretly) |
| **joins** | threesome / cuckold participation |
| **refuses** | says no, or his reaction stops her |

**Reachability.** `arrangement: none` means **no standing permission**, not that permission is impossible. All
modes are reachable; the *weights* decide. `permitted` and `include` require Axis B to move on the page first.

---

## 2. Weights from state (not from a trope)

Modes are weighted from her dimensions plus the arrangement and the live theme. Worked examples from the two
casts already played:

| | conscience | boundary | attachment | receptivity | exhibitionism | libido | resulting order |
|---|---|---|---|---|---|---|---|
| **`be1a52d0`** Becky | 30.6 | 12.1 | **10.8** | 95.5 | 87.7 | 86.1 | secret ≫ facade > include ≫ test-him > refuse |
| **`f04216cc`** Becky | 54.6 | 9.8 | 5.75 | 80.1 | 89.5 | 71.9 | secret > facade > test-him > refuse |
| a "loyal" cast (`wife.loyal`, conscience ≥ 70, attachment ≥ 60) | high | high | high | — | — | — | refuse/test-him > facade ≫ secret |

**Rules.**
1. `attachment` is the anchor: below ~25 she does not feel the betrayal, and secrecy needs no reason.
2. `boundaryFirmness` and `conscience` gate hesitation: high values open `test-him`/`refuse`; low values do not.
3. `exhibitionism` and `receptivity` decide *what the thrill is*: high → the risk is **being seen**, not guilt.
4. `arrangement: none` sets `permitted` to near-zero but never to zero.
5. A live stag/cuck theme raises `include`; a live facade theme raises `facade`.

**The contract must carry a disposition note** derived from these numbers, one line, addressed to the writer:

> *"She is already willing — do not make her hesitate for permission or guilt. If she hesitates, it is about who
> sees, not about whether it is wrong."*

and for a loyal cast:

> *"She is not willing yet. Her first move is to find out what her husband would think, and his answer decides
> the night."*

---

## 3. Data model

### 3.1 `decided` (existing fact, extended)

```
decided{
  a: other | wife,
  b: wife | other,
  demand: <text or id>,        // Axis A demand that was answered
  answer: agreed | refused | deferred,
  mode:   secret | facade | permitted | include | refuse | test-him,   // NEW
  place?: <location id>,       // NEW — where the aloneness is proposed
  until?: <clock or phrase>,   // NEW — how long
  supersededBy?: <factId>,     // NEW — set when a test-him probe changes her choice
  reason?: <text>              // NEW — why she changed
}
```

### 3.2 `husband-stance` (new fact type)

```
husband-stance{
  a: husband, b: wife,
  stance: unaware | suspects | passive-allow | prefers-not-to-know | watches | joins | refuses,
  source: prose | engine,
  knownToWife: true | false          // he may have decided without her knowing
}
```

Written only when Axis B actually moves: a `test-him` probe outcome, a watching beat (`WatcherPass`), a
conversation in which he says something, or his private turning into action.

### 3.3 Demands of `om.claim` (his axis only)

Allowed: *come to the tub*, *leave with me*, *my room after the party*, *an hour and then back*, *stay until the
house is asleep*. **Never**: a confession, a permission request, "tell him", "ask him".

He may *offer* an option — *"tell him or don't, but decide"* — as flavour, but the demand itself is aloneness.

---

## 4. Content changes

### 4.1 `om.claim` — reworked

- **mustInclude**: one aloneness demand with a place and a duration, and her answer.
- **mustNot**: any clause that requires her to confess or obtain permission.
- **checks**: `lands` → `decided{answer: agreed, mode: <planned mode>}`; `falls-flat` → `decided{answer:
  refused}` or `advance-refused`.
- The plan computes `<planned mode>` from §2 and writes it into the contract as the mode she should reach.

### 4.2 `wife.test-him` — new act

- **when**: her mode weight says `test-him` (loyal cast, or she is unsure), and the husband is reachable.
- **mustInclude**: she mentions the advance (or something close), and **his reaction is shown** — one concrete
  response, not a general mood.
- **checks**: the outcome is a stance, resolved from his dimensions:

| his state | stance |
|---|---|
| attentiveness ≤ 20 | `unaware` (he misses it) |
| compersion ≥ 55 or voyeur preset | `watches` |
| attachment high, jealousy high | `refuses` |
| selfRegard low, compersion moderate | `passive-allow` |
| conscience high, jealousy moderate | `prefers-not-to-know` |
| stag/cuck theme live, compersion high | `joins` |

- **effects**: `husband-stance{a, b, stance, source: engine}`; her `decided` may be superseded with a `reason`.

### 4.3 Downstream reads

| consumer | reads | effect |
|---|---|---|
| discovery risk | `mode=secret` + `stance=unaware` | highest risk |
| discovery risk | `stance=passive-allow` / `prefers-not-to-know` | low risk, no discovery scene |
| theme gates | `stance=watches` | voyeur/stag path opened |
| theme gates | `stance=joins` | threesome path opened |
| wife-reawakening | `mode=test-him` | pays off as her choosing to find out |
| facade | `mode=facade` | the lie she tells is the next beat's material |

---

## 5. Engine changes

1. **`ClaimModes` policy class** (Domain, next to `IntensityRung`/`BetrayalGravity`): input = her dimensions,
   the arrangement, the live themes; output = ordered mode weights + the disposition note + the planned mode.
   Pure, unit-testable.
2. **Contract builder hook**: `om.claim` and `wife.test-him` include the disposition note and the planned mode
   line; no other act needs it.
3. **Fact types**: extend `decided`; add `husband-stance` (payload + validator + extraction hint).
4. **Verifier**:
   - a `decided` fact must carry `mode`;
   - an `om.claim` contract must not contain "tell him"/"permission"/"ask him" in its demand;
   - `husband-stance` must be one of the enumerated stances.
5. **WatcherPass** may write `husband-stance{watches}` when he watches concealed — reuse the existing pass.

---

## 6. Tests

| level | test |
|---|---|
| unit | mode weights for the three cast profiles in §2; `om.claim` demand set rejects a permission clause; `decided` requires a mode |
| unit | stance resolution table for six husband profiles |
| orchestrator (scripted model) | a claim beat → `decided{mode: secret}` for the `be1a52d0` cast; a loyal cast → `mode: test-him` then a `husband-stance` |
| orchestrator | a draft whose claim demand says "tell him" is refused |
| real night | two casts: `wife.uninhibited`+`low attachment` → `secret`; `wife.loyal`+high attachment → `test-him` or `refuse` |
| real night | the mode is visible on the page — one line about what she is doing about Ken |

**Acceptance.**
1. Under a closed marriage with a low-attachment wife, `decided.mode = secret` and the prose does **not** make
   her hesitate for permission.
2. A loyal cast can refuse and tell him; his reaction writes a `husband-stance`, and her next decision may change.
3. No `om.claim` demand ever contains a confession or permission.
4. Every decided fact carries a mode; every `husband-stance` is one of the seven.

---

## 7. Open questions for the operator (answer before build)

1. **`include` gating** — must a `husband-stance{joins, watches}` fact exist before the engine may choose
   `include`, or can a strong stag theme alone make it probable? (Current proposal: require the fact.)
2. **`facade` gating** — must the facade theme be live, or may a low-conscience wife choose it for the thrill?
3. **`secret` and concealment** — should `mode=secret` automatically write a `concealed` fact for the pair, so
   discovery risk is computable, or wait for a beat to stage the hiding?
