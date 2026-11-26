## D-063 — claim modes: what is in, and what D-064 unblocks

**Design settled with the operator 2026-11-26; the three open questions were answered the same day:**

| question | answer |
|---|---|
| Q1 · `include` gating | **require a `husband-stance{watches\|joins}` fact** — a weight is not permission |
| Q2 · `facade` gating | **the weight alone can plan it** — facade is a her-own-account mode like secret; the theme boosts it, never gates it |
| Q3 · `secret` and concealment | **write `concealed` at commit** — the plan knows she chose secrecy, so discovery risk is computable immediately |

### In (verified)

**`ClaimModes`** (Domain, `Director/ClaimModes.cs`) — the policy class the handoff asked for. It reads her six dimensions,
the arrangement and the live themes, and returns the ordered weights, the planned mode and the one-line disposition note.
The measured evidence is that the two casts already played rank differently from a loyal one, and the policy reproduces the
handoff's own order for each:

| cast | planned | order |
|---|---|---|
| `be1a52d0` Becky (conscience 30.6, attachment 10.8, libido 86.1) | **secret** | secret ≫ facade > include |
| `f04216cc` Becky (conscience 54.6, attachment 5.75) | **secret** | secret > facade > test-him > refuse |
| a loyal cast (conscience 80, boundary 80, attachment 70) | **refuse** (test-him close behind) | refuses or probes; never secrecy |

**Proofs:** `ClaimModesTests` **9 / 9** — the three casts, the disposition notes both ways, `arrangement: none` never zeroing
`permitted`, `include` needing the husband axis, and every mode tag matching the fact vocabulary.

**`decided` extended** — `mode` (required), `place`, `supersededBy`, `reason`. **`husband-stance` added** — seven stances, with
an extraction hint that refuses a general mood.

**Contract hook** — an `om.claim` or `wife.test-him` beat carries the disposition note and a `ClaimModeClause` naming the mode
she should reach, in the same vocabulary the fact uses.

**`om.claim` reworked** — the demand is now **aloneness with a place and a duration**, the answer says what she is doing about
her husband, and both the lands branch and the beat carry *"a demand that requires her to confess, to tell her husband, or to ask
his permission"* on the must-not channel. The plan no longer writes a `decided` fact itself: the mode is hers, so only the
extraction can record it.

### Not yet in

1. **`concealed` at commit for `mode=secret`** (Q3's answer). Small, and the next thing to do.
2. **`wife.test-him`** — the new act from handoff §4.2, with its stance-resolution table (six husband profiles) and the
   supersede-with-reason path.
3. **Downstream reads** — discovery risk from `mode=secret` + `stance=unaware`, theme gates from `watches`/`joins`,
   wife-reawakening from `test-him`, facade material from `mode=facade`.
4. **`WatcherPass` writing `husband-stance{watches}`** when he watches concealed.
5. **The verifier rules** — a `decided` must carry a mode; a `husband-stance` must be one of the seven.

---

## D-064 — the affect model, now a stated dependency of D-063

D-063's modes are planned from her **dimensions**, which are seeded correctly — but the consequences of a mode flow through
**affect**, and the backlog's own measurement says affect is inert: every principal starts at arousal 25 / tension 25 / thrill 30
whatever their stats, act effects are ±1 on a 0–100 scale, and flat decay pulls everything back to 25 every beat. So a mode can be
chosen and still leave no trace in the prose the next beat is written from.

**Operator decisions (2026-11-26):**

- **All four parts plus the writer-words change**, not a subset.
- **Every affect-writing effect in the pack is re-tuned**, not only the D-063 families — one axis, because two scales in one pack
  is its own defect. *(Given as the bare digit `1`; read as option 1. Correct this if it meant something else.)*

Work order, so each part is verifiable on its own:

| # | part | verification |
|---|---|---|
| 1 | seed `arousal₀`/`tension₀`/`thrill₀` from `sex.libido`, `disposition.receptivity`, `disposition.attachment` and the marriage preset | a genesis test: the `be1a52d0` cast starts 55–65 arousal, Ken 15–20 |
| 2 | rescale act effects onto the axis (display +10…+20, agreement +15…+25, refusal a drop), following the `betrayalGravity` ladder | a content test: no affect effect below the axis floor |
| 3 | proportional decay toward a stat-derived resting point (10% of the distance per beat) | a state test: a display's gain survives the next beat |
| 4 | selection reads arousal/attachment/conscience/boundaryFirmness across the wife/other families | a selection test: two casts differ in what is drawn |
| 5 | the prompt describes affect instead of printing a number | a prompt test: no bare `arousal 24` in the scene prompt |

Not started: none of D-064's five parts.
