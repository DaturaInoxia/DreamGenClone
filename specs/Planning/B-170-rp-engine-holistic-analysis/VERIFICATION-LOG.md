# DRAMA — VERIFICATION LOG

Running record of post-implementation verification passes. One section per session. Every line names the
evidence (JSON field, prose quote, or night-report number). Status vocabulary:

- **fixed** — the original failure is gone, at the level where it was observed
- **partial** — some of the mechanism changed, the observable failure remains
- **not fixed** — unchanged
- **untestable** — the session did not exercise it
- **regressed** — worse than before

---

## Pass 3 — session `be1a52d0-919e-4408-aaf1-255865750db7` (2026-11-26, new build)

**Shape:** 7 steps — prologue, `world.join-the-party`, `reawaken.attention-lands`, `display.kneel`,
`world.movement.stays-in-conversation`, `reawaken.detail-remembered`. Clock 0 → 77. Status `Running`.

Night report:

```
beats             : 7
silent beats      : 0
longest family run: 1
husband-bound     : 4 of 7
beats failing     : 1        ← beat 3 (reawaken.attention-lands) committed with pass=0
```

### Genesis

| | preset | libido | attentiveness | compersion |
|---|---|---|---|---|
| Becky | `wife.uninhibited` + `high-libido` | 86.1 | 60.0 | 55.9 |
| Dean | `om.experienced` + `high-libido` | 76.1 | 78.2 | 52.0 |
| Ken | `husband.oblivious` + `low-libido` | **17.9** | **7.7** | 0.4 |

Marriage: love **25.8 / 21.6**, trust 23.2, resentment 20.6 / 22.5, commitment 70.4 / 62.6. Origins `null`.

Trust is seeded and symmetric (D-018/D-019 hold). The **love is low** for a marriage with high commitment — a
new slant this cast brings and the prologue would have to state.

### Beat 1 — the prologue (4 attempts, passes on the 4th)

| item | status | evidence |
|---|---|---|
| **A4 / D-040** never publish a failed opening | **FIXED for this beat** | `attempts=4, pass=1`; the beat committed only when it passed. (Beat 3 still committed with `pass=0` — see below.) |
| **A3 / D-017** band | **working** | attempts 1–3 missed the floor (785, ~820, 831 words); attempt 4 passed. The repair **grew** the prose instead of shrinking it — the opposite of the old behaviour |
| **A1 / D-016** | **FIXED** | no belief header |
| **A2 / D-015** | **FIXED** | no `encounter`, no `Possible here`, no `Undress limit` |
| **B7 / D-022** | **FIXED, and detail is now recorded** | the slant is spoken as a joke in the first sentence — *"You'll be asleep by eleven… and I'll be the one still hungry for a party"* — and the facts now carry it: `prologue-aspect:relationship:"You're sure about staying over? You're not just doing it because I said yes."` plus `wants` for both (*"I want to dance…"*, *"I'll find the quiet end of the room"*) |
| **B11 / B11a** | **NOT applied — and the clause is looser than it reads** | the contract still carries *"IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned"*, yet the committed opening mentions **"her overnight bag" in its first sentence** and still passed. The verifier does not enforce the ordering it prints; my earlier "unsatisfiable" reading was too strong — it is a clause that is **ignored** rather than impossible |
| the opening image | slightly bent | the scene now opens with dialogue and the bags arrive inside sentence one; the authored arrival image is still delivered, just subordinated |

**Assessment of the prologue:** the strongest one yet, and the first that both **passes** and **records the
marriage**. Two residuals: the `B11` clause is printed but not enforced, and the slant is euphemised (hungry for
a *party*) rather than stated in the marriage's own terms.

**Already visible in the rest of the run:** beat 3 (`reawaken.attention-lands`) committed with `pass=0`, so A4 is
not universal yet; the other five beats pass, bound the husband 4 times, and there are no silent beats.

### Beat 2 — `world.join-the-party` (living room, clock 17–33)

`attempts=1, pass=true`, 5,090 chars, bound **Becky, Ken and Dean**.

| item | status | evidence |
|---|---|---|
| **B10 / D-049** stated intention | **FIXED and working** | two `intention` facts with **concrete text**: `Ken → Becky: "give her the one dance and try to keep up"`, `Becky → Dean: "go to the garden and see whether Dean follows us out"`. The privates then read them: Dean's — *"Ken's still holding the line about one dance, and she's already looking for the door. I could take the garden and let them follow"* |
| continuity | **excellent** | *"came through the living room door together, still hand in hand"*; *"Bags are on the stairs"*; *"He said yes" / "I said yes"* picks up the prologue's *"say yes once more than usual"*; the dance intention comes from the prologue's `wants` |
| theme | `wife-reawakening` (dominant) ignites | plausible for this cast |
| **D-003** `arrived` duplicate | still present | 4 `arrived` facts for 2 people |
| **D-060** invented name | **observed** | *"You're staying, **Paul** said you're staying," Dana said.* — the cast is Becky, Dean, Ken, Priya, Marcus, Dana, Graham. There is no Paul, and no check noticed |

**Assessment:** the strongest structured beat yet — the night now has stated intentions that the next beat's
privates actually read, which is what the old sessions could not do. The one blemish is a name from nowhere.

### Beat 3 — `reawaken.attention-lands` (living room, clock 33–49) — a good beat failed by two false positives

`attempts=1, pass=false`, committed anyway, 4,463 chars. Facts include `attention-taken` (the act landed),
`asked`, `milestone`, `thread-start`, `theme-window` ×2.

**The prose does exactly what the beat is for:**

> *Dean set his bottle down… and his whole face came round to Becky… his eyes came back to her over the bottle,
> and he did not look at the room, and he did not look at Ken…*
> *"It's a thing if you go out to it," Becky said… her body turned away from the window and toward him.*

**And it was failed on this clause:**

> *"…she is drawn to HIM… Anyone else in the room is background — present, not a party — and takes no part in it."*

The background "taking part" the verifier found was:

- *"Somewhere behind them Dana's laugh went up and Priya turned toward the kitchen…"*
- *"he was not looking at Graham at the fireplace"*

That is background colour, not participation. **False positive 1.**

**And a second, stranger one** — the reconciliation records:

> `DRAMA-STG-021 closeRelocation: the close stages the moment in 'Kitchen' (kitchen) while the beat is in
> 'living-room'`

The close does not move to the kitchen. *"Priya turned toward the kitchen"* is a background guest heading for a
door, not the scene. **False positive 2.**

| item | status | evidence |
|---|---|---|
| **D-061** background colour as participation / relocation | **observed twice on one beat** | the two quotes above |
| **A4 / D-040** | **still breached** | committed with `pass=false`; the deviation model accepted a beat whose clause was judged missed |
| the prose | fine | the act's own fact (`attention-taken`) was written, so the engine and the verifier disagreed about the same beat |

**Assessment:** the beat is good and the checks are wrong. Worse, both checks would cause a *withhold and
regenerate* once A4 is strict — so fixing A4 before tightening these two would burn the money the length policy
just saved.

### Beat 4 — `display.kneel` (living room, clock 49–58) — the best display beat of any pass

`attempts=2, pass=true` on the second, 4,381 chars. Facts: `displayed{a: Becky, b: Dean, what: 'kneel',
deniability: 'plain', aim: 'direct'}`, `left`, `intention`, `milestone`, `thread-start`, `seen` ×20.

**Attempt 1 failed on `Tempo / stopOverrun`** — the scene ran past *"stop once she has made the move and he has
answered it"* (Dean picked up his bottle, walked to the door, went out). The committed version still ends with
him leaving, so the retry did not remove the overrun; it just passed.

**The display now has all three parts the audit asked for:**

> *She folded to her knees on the rug beside him… the neckline of her top dropped away from her collarbone as she
> leaned and the hem of her skirt rode up along her thigh where it pressed the rug, and it was nothing, it was
> only the way a person kneels to talk to someone who has gone low, **and it was aimed at him**. She did not
> touch him.*

Reveal (neckline, hem on thigh) · innocent reading (*"it was nothing"*) · target (*"aimed at him"*) · no contact.

**And the husband is handled better than in any previous pass:**

> *Ken stood at Becky's shoulder with his glass and did not look down at the two of them on the rug. He looked at
> the window, and at the dark drive in it, and he drank, and he said nothing.*

| item | status | evidence |
|---|---|---|
| **D-030** display contract | **fixed and delivered** | the three parts above |
| must-not "the husband does not look" | **honoured on the page** | Ken looks at the window, says nothing |
| **B10** intention | carried forward | Dean's private: *"I'll stand by the fire like she taught me and see who comes out to dance"* — a hook the next beat can take |
| **A4 / D-040** | clean this beat | failed attempt 1, passed attempt 2, committed on the pass |
| Tempo stop-overrun | **not actually repaired** | both versions end with Dean leaving; the retry passed without changing that |

**Assessment:** the strongest beat in the whole verification. The display is deniable, aimed, untouched; the
husband is present and deliberately not looking; and the beat leaves a live intention for the next one.

### Beat 5 — `world.movement.stays-in-conversation` (living room, clock 58–65) — the arrival replay is gone

`attempts=2, pass=true` on the second, 3,741 chars. Facts: `joined-activity{Ken}`, `left{Becky, garden}`,
`moved{Dana, kitchen}`, `moved{Graham, kitchen}`.

**The contradiction is fixed.** The contract now carries **only** the act's own clause:

> *"The husband stays where he is, held by the conversation he is in: show him not moving while the room moves
> around him."*

The old second clause — *"Ken arrives in this scene during the beat: show the approach and the moment of
arriving, not Ken already in place"* — is **gone**, and the prohibition on a second party arrival holds: the
prose has **no** bag, no *"you made it"*, no arrival. Ken stays; the room empties around him:

> *Ken stood at the window with his glass while the party moved around him… The room emptied toward the back in a
> slow drift… Ken stayed at the window. Becky stayed at his shoulder.*
> *"I'm going to go and see about the garden," Becky said. "You coming?" / "In a minute," Ken said.*
> *…and she went out, and the door swung shut, and the latch caught… and he did not move.*

| item | status | evidence |
|---|---|---|
| **B2 / D-033** arrival clause + replay | **FIXED** | one clause only; no arrival staged; the party arrival happened once, in the prologue |
| **B10** intention | honoured and *declined* | Ken's private: *"She asked and I said in a minute, and now the minute's here and I'm still standing"* — the stated intention is abandoned on the page, which is exactly what B10 asks for |
| **A4 / D-040** | clean | failed attempt 1, passed attempt 2 |
| the attempt-1 failure | **cost with no benefit** | `stopOverrun: 650 words runs past the tolerated band 140-624` — a **4%** overrun bought a full extra render. Under the new D-059 wide band this beat passes first time |

**Assessment:** the best *structural* beat of the run — the husband is the beat, he stays, everyone else moves,
and his private makes the staying cost him something. The only waste is the 4% overrun.

### Beat 6 — `reawaken.detail-remembered` (garden, clock 65–77)

`attempts=1, pass=true`, 4,007 chars, bound **Becky + Dean**. Facts: `admired-detail`, `courted`, `noticed`,
`thread-start`, **`thread-resolve`**, `milestone`, `theme-window` ×2, `seen` ×2.

**The detail is concrete and it characterises her** (the thing the audit's beat 13 failed to record):

> *"The Christmas do, two years ago. Somebody said the bar was round the corner and everyone went round the
> corner, and you went the other way first, down the corridor, because you wanted to know what was down it."*
> *"I remember you came back and told everyone there was a coat room and a fire door and no bar."*
> *"I don't know what to do with being seen like that."*

And the privates close the loop:

- Dean: *"She's opened a door without meaning to… Don't rush it — let her sit with being seen."*
- Becky: *"He kept a thing I said two years ago like it was worth something… I don't want to look at him too long
  in case he sees how much that lands."*

| item | status | evidence |
|---|---|---|
| **D-001 / D-039** state follows the page | **working** | the beat's own act fact (`admired-detail`) is written from prose that shows it, and `thread-resolve` records that a thread closed |
| **B10** intention | paid off | Dean went out in beat 4 (*"see who comes out to dance"*), she followed in beat 5, and here they are both in the garden |
| continuity | clean | garden, the man who went out first, the husband who stayed at the window |
| **A4** | clean | one attempt, passed |

**Session summary (6 story beats, clock 0 → 77):**

| beat | storylet | attempts | result |
|---|---|---|---|
| 1 | prologue | 4 | pass — A1/A2 fixed, B7 fixed with detail |
| 2 | join-the-party | 1 | pass — three principals, intentions recorded |
| 3 | attention-lands | 1 | **pass=false, committed** — two false positives (D-061) |
| 4 | display.kneel | 2 | pass — D-030 delivered in full |
| 5 | stays-in-conversation | 2 | pass — B2/D-033 fixed, no arrival replay |
| 6 | detail-remembered | 1 | pass — admired-detail + thread-resolve |

No silent beats. No cast substitution. No boundary breach. No invented-name commit. The night reads as a
continuous story across all six beats — the first session in the whole audit of which that is true.

### Beats 7–12 (clock 77 → 156, 20:17 → 21:36) — six more beats, one bad

| beat | storylet | scene | attempts | pass | bound |
|---|---|---|---|---|---|
| 7 | `wife.socialize` | garden | 2 | yes | Becky + Dean |
| 8 | `om.opportunity` | kitchen | 1 | yes | Dean + Becky |
| 9 | `om.claim` | den | 1 | yes | Dean + Becky |
| 10 | `wife.keep-distance` | hallway | 1 | yes | Becky + Dean |
| 11 | `world.movement.wife-garden` | garden | 2 | yes | Becky |
| 12 | `publicfacade.slip-aside` | garden → den | 2 | yes | Becky + Dean |

**Beat 7 — the previous scene is copied verbatim (D-062, new).**

The first **2,553 characters** of beat 7's scene are exactly beat 6's scene (2,555 chars), then new material
follows. Cause, from the prompt itself:

```
## WHAT HAS ALREADY HAPPENED (continue from this — do not re-describe what it already establishes; do not open in the same way):
Becky stood at the edge of the flagstones…
```

The instruction is right there and the writer pasted the block in anyway; nothing checks for it. Attempt 1 had
also raced the clock to midnight (`stopOverrun`), and the retry produced the copy. This is the most visible
defect of the six and the cheapest to catch — a word-run overlap against the previous scene, no model call.

**Beat 8 — `om.opportunity`, the callback works.** Dean comes in from the garden and says *"your face is the one
you use when someone's telling you the bar's round the corner"* — beat 6's remembered detail reused, which is
what continuity should look like. Facts: `arrived`, `courted`, `seduction-push`, `decided`,
`wife-desire-other`.

**Beat 9 — `om.claim` is now the strategy beat the redesign asked for.** Dean's demand:

> *"Give me tonight. Decide now, and don't take it back at breakfast. We go out to the tub, we stay out there an
> hour, we come back in and go up to your room, and Ken hears it from you before the coffee's on. That's the whole
> of it. Say yes and it's tonight. Say no and we go back out there…"*

Demand · consequence · what happens on no · her answer follows in beat 10 · `decided` recorded. **D-055 is
fixed.**

**Beat 10 — `wife.keep-distance`: yes, with a reason.** Her answer:

> *"You asked me in there and I said yes, and I meant it… But you stand this close to me in a hallway and I have
> to remember what I said about the telling… I want to close the distance. I could. You know I could. And then
> it's not the tub and the hour and Ken hearing it from me before…"*

`advance-refused` + `backed-off`, both earned.

**Beat 11 — the promise is honoured by him.** Becky alone in the garden; Dean at the fountain:

> *"No," Dean said. "I'm not coming over there. You said you'd stand where you said you'd stand, and I heard you…
> I'll wait for the hour same as you."*

`boundary-asserted` (prose) + `backed-off`. He is present and acting on a beat bound to the wife alone — worth
noting, not a violation (presence and binding are separate), but it means the beat's cast is wider than its
binding.

**Beat 12 — `publicfacade.slip-aside`: the tub plan quietly becomes the den.**

> *"There's a den through there… we could hear the party just as well from in there and not freeze doing it."*

Reasonable in story, but the stated commitment was *"the tub… an hour… then your room"*, and nobody acknowledges
changing it. And the fact still writes the placeholder: `facade-stepped-aside{where: "the next room"}` —
**D-038 persists**.

**Also this run:** `activity-skipped{cards, game-room, "nobody is there for it (missing husband, other)"}` — the
chooser correctly skipped an empty activity. And **the husband has not been bound since beat 5** — seven beats
without Ken, so D-049's rotation is not holding on this stretch.

---

## Pass 2 — session `f04216cc-fb5e-4275-b6a0-2acb7fd03c26` (2026-11-26)

**Shape:** 4 steps when first read — `Genesis`, `Opening` (prologue), `world.join-the-party`, `fling.approach`.
Clock 0 → 40. Status `Running`.

Night report:

```
beats             : 4      (genesis + 3)
silent beats      : 0
longest family run: 1
husband-bound     : 2 of 4
finish facts      : 0
beats failing     : 2      ← both published
last storylet     : fling.approach
```

### Genesis

| | preset | libido | attentiveness | compersion | assertiveness |
|---|---|---|---|---|---|
| Becky | `wife.uninhibited` + `sexself.high-libido` | **81.0** | 40.8 | 62.9 | 39.8 |
| Dean | `om.experienced` + `sexself.high-libido` | 77.4 | 72.6 | 48.9 | 76.5 |
| Ken | `husband.oblivious` + `sexself.low-libido` | **12.1** | **0.8** | 6.7 | 56.6 |

Marriage: love 61.9 / 54.0 · **trust 27.3 / 27.3** · resentment 38.3 / 41.5 · commitment 53.5 / 67.6.
Backstory: `otherman-charmer`, `otherman-confidante`, `husband-neglect-felt`, `wife-desire-other`.
Dyad origins: **null** (no `originTypeId` on any pair).

| item | status | evidence |
|---|---|---|
| **D-018 / D-024** trust seeded | **FIXED** | trust 27.3, non-zero, on both marriage vectors |
| **D-019** dyad symmetry | **FIXED for trust** | 27.3 = 27.3; love and resentment remain per-agent as documented |
| **D-020** origin fits the scenario | **changed, not fixed** | origins are now **null** — nothing frames how they know Dean at all |
| cast for the slant | **excellent** | libido 81 vs 12.1 and attentiveness 0.8 is the strongest drive/attention mismatch of any session so far |

### Beat 1 — the prologue

`attempts=2, pass=false` — **published anyway** (6,632 chars of prose). Two failures:

```
attempt 1  Style:       wordBandMissed — 850 words below 1050 (target 1500-2580)
attempt 2  Commitment:  mustIncludeMissing — the gap line "in the first two sentences, before the bags"
```

| item | status | evidence |
|---|---|---|
| **A1 / D-016** belief header | **FIXED** | the header is gone; the frame opens at *"The scene: beat 1 (Normal)"* — no solitude claim at all |
| **A2 / D-015** encounter wording | **FIXED** | no `encounter` anywhere; the block now reads *"This beat opens nothing between them yet: no private moment is open."* |
| **A3 / D-017, D-023** prologue band | **improved, still failing once** | band is now `1050-3354` (target 1500-2580), close to the operator's brief; attempt 1 wrote **850** and failed; attempt 2 was inside the band |
| **A4 / D-040** never publish a failed beat | **NOT FIXED** | two attempts, both `pass=false`, committed; the night report already reads `beats failing: 2` at beat 3 of the run |
| **B7 / D-022** prologue states the couple's situation | **content FIXED, contract unsatisfiable** | see below |
| facts | 3 aspects only | `prologue-aspect:relationship`, `:wants` ×2, `seen` ×2 — the aspect set is now relationship+wants by design (arrival/situation are covered by other clauses) |

**B7 — the slant is on the page.** The new clause is state-shaped (*"she is hungrier than he asks for, or he is
quieter than she needs"*) and the prose delivers it, spoken:

> *"What do you want out of tonight? And don't say 'a good time,' because that's not an answer, that's a shrug
> in a shirt."*
> *"I want to stand in a corner with a drink and watch you be the best-liked person in the room. That's
> genuinely what I want."*
> *"I always want you," Becky said, and then she made a face at herself… "That came out heavier than I meant
> it."*
> *"I want to say yes to things I'd normally say no to, just once, just for the shape of it… Say yes once more
> than usual tonight."*
> *"Yes," he said. "To whatever it is."*

That is the libido/attention mismatch (81 vs 12.1, attentiveness 0.8) dramatised without either number being
stated, with an ordinary surface (the good shirt, the hot tub, the host). **This is the first prologue in the
whole audit that has a marriage in it.**

**But the contract cannot be satisfied.** Two must-includes are mutually exclusive:

1. *"Establish the situation exactly as the scenario's authored opening 'Arrival' does: … in the hall with their
   bags, coats still on…"*
2. *"IN THE FIRST TWO SENTENCES, **before the bags or the party are mentioned**: one of them SAYS a line that
   states the gap out loud…"*

The writer opened with the gap line (*"I could have stayed home and been bored there for free"*) **and** the bags,
so it failed clause 2 — and there was never a version that satisfies both. The verifier is right; the contract is
wrong. **New item: B11 — mutually exclusive must-includes.**

**Assessment of beat 1:** the two frame fixes (A1, A2) are real and visible; the prologue content is the best in
the audit; the band is close. What breaks it is (a) a self-contradicting contract and (b) A4, which published the
failure and therefore hides both.

### Beat 2 — `world.join-the-party` (living room, clock 11–29)

`attempts=1, **pass=true**`, 4,577 chars. Bound: **Becky, Ken and Dean** — all three principals.

| item | status | evidence |
|---|---|---|
| **A5 / D-025** company line | **moot / fixed by removal** | the belief header is gone from the prompt; `## PRESENT` lists all six present agents |
| band | fine | `420-1664` for a moment; the prose is ~760 words |
| **D-049** rotation / three-hander | **working this beat** | three bound roles, three private panels |
| continuity | **excellent** | the prologue's *"Say yes once more than usual"* comes back in Ken's private: *"I want to be the man who says yes tonight, not the one who negotiates"*; Graham's *"I was starting to think you'd got lost in the hall"* picks up the hall |
| theme | `fling` ignites (dominant) at beat 2 | plausible for this cast (experienced other man, high-libido wife); one sample cannot judge calibration |
| **duplicate `arrived`** | still present | 4 `arrived` facts for 2 people again |
| **B1 / D-057** role integrity | clean here | the prose's actors are the bound ones |

**Assessment:** the best beat of either verification pass so far — three principals on stage, the marriage's
spoken promise carried into the privates, and the other man given a concrete move (*"Come here and tell your
husband he's allowed to enjoy himself"*).

### Beat 3 — `fling.approach` (living room, clock 29–40) — FAILED, and the retries made it worse

`attempts=3, pass=false`, **`Status = Failed`**, `FactsJson` empty — but `RendersJson` holds 5,304 chars of prose.

The must-include, which all three attempts missed:

> *"She goes to a man she has never had and makes the first move — the decision first, then the crossing of the
> room, then the words that commit her… she is the one who starts it."*

**What the three attempts actually wrote:**

| attempt | opening line | verdict |
|---|---|---|
| 1 | *"The game room, the door, the two of them in the better light."* → *"The game room door clicked shut…"* | closest: she takes him somewhere private, but never says the words |
| 2 | **50 words** — `wordBandMissed` (band 168–754) | degenerate retry |
| 3 | *"Ken, Becky, Dean, Priya, Dana and Graham stood in the living room…"* → Becky goes to the **kitchen and talks to Priya** | lost the beat entirely |

| item | status | evidence |
|---|---|---|
| **A4 / D-040** never publish a failed beat | **partially fixed** | normal beats now end `Status = Failed` instead of `Committed` (step 3) — but the **prologue still commits with `pass=false`**, and a failed step still writes `RendersJson` (5,304 chars) with `FactsJson` empty |
| repair loop | **degrades** | attempt 1 is the best of the three; attempt 2 is 50 words; attempt 3 abandons the target and the man. The retry does not re-anchor on the beat's premise, and may return less prose than the attempt it replaces |
| **new — B12** retry drift | **observed** | three attempts, three different scenes; the last is not the storylet at all |
| facts | correct to be empty | a failed step writes no facts (good), but the prose in `RendersJson` is a trap for anything that reads the transcript |
| session state | **stuck** | last step is the failed one; the night cannot continue past it |

**Assessment:** the pipeline now *knows* the beat failed — which is real progress — but everything around that
knowledge is wrong: the opening commits anyway, the repair shrinks and wanders, and the failed prose is still
stored. A user reaching beat 3 sees the night stop.

### Beat 3, redo (a second `DramaSteps` row, `Attempt=2`, same plan) — WORSE, and it breaches a boundary

`attempts=3, pass=false`, yet **`Status = Committed`** with 9 fact types written (11,209 chars of facts) and
4,564 chars of prose. The engine failed the beat three times and then committed it.

**What the redone prose staged.** Becky crosses the living room to **Dana** — a background woman — and the beat
becomes an intimate exchange between them:

> *"Then come and be warm over here, where I can hear you…"*
> *"Ask me properly, and I'll answer properly."*
> *Dana's hand came up and rested light on Becky's forearm, just above the wrist, and stayed…*
> *"Then I'll save the answer for you," Becky said, and she did not move her arm, and Dana did not move her hand.*

Mentions: **Dana 17, Dean 10, Ken 6, Marcus 0.**

The beat's own contract carries:

```
boundaryRuleIds: ["boundary.deal-breaker.gay", "boundary.no-same-sex"]
```

**And the facts are split between two different men and one woman:**

```
desire-spoken{a: Becky, b: Dean}        ← the desire was spoken to Dana
intention{a: Becky, b: Dean}            ← the intention was to cross to Dana
courted{a: guest-3, b: Becky}           ← guest-3 is Dana
asked{a: guest-3, b: Becky}
forbidden-touch{a: guest-3, b: Becky}   ← the same-sex touch, recorded, and published anyway
husband-attentive{a: Ken, b: Becky}     ← Ken watching (the close)
```

| item | status | evidence |
|---|---|---|
| **A4 / D-040** | **NOT FIXED** | three failed attempts, `Status = Committed`, facts written |
| **B1 / D-057** role substitution | **worse** | the bound other man is replaced by a background **woman**; `desire-spoken`/`intention` still go to Dean, `courted`/`asked`/`forbidden-touch` go to guest-3 |
| **same-sex boundary** | **BREACHED and published** | charged Becky/Dana touch with `boundary.no-same-sex` in the contract; the verifier raised only a Disclosure contradiction, not the boundary |
| scene vs private | **contradictory** | her private: *"Dean. Not Dana's husband, not some stranger — Dean… I'm going to cross this room"* — while the scene has her crossing to Dana |
| **B12** repair drift | confirmed | the redo is a different scene again; attempt 1 was 796 words (band max 754), the redo 4,564 chars |
| prose quality | irrelevant | the writing is competent; the beat is not the beat |

**Assessment:** this is the most serious failure in either verification pass. The repair produced a scene that
(a) is not the storylet, (b) is not the bound pair, (c) breaches an explicit boundary, and (d) was committed with
facts. It is worse than the failure it was meant to fix, and it is the clearest possible evidence that the
orchestrator must refuse to commit a beat whose participants or boundary checks fail.

---

## Pass 1 — session `4b579265-5bd1-4195-aa75-3453d2e7696e` (2026-11-25)

**Shape:** 3 steps total — `Genesis`, `Opening` (prologue), `world.join-the-party`. Status `Running`, clock
0 → 29. Nothing after beat 2, so this pass can only speak to the first two beats.

Night report:

```
beats             : 3      (genesis + 2)
silent beats      : 0
longest family run: 1
husband-bound     : 2 of 3
finish facts      : 0
gravity           : (none)
beats failing     : 1
closing/end fact  : False
```

| item | status | evidence |
|---|---|---|
| **D-015** encounter frame on a prologue | **partial** | `Possible here` and `Undress limit` are gone; `The scene: beat 1 (Normal)` no longer says "2 beats to reach the finish". Still present: *"Cover as much of the encounter as fits in this beat; the encounter keeps its own story time"*, two lines above *"This beat is not an encounter"* — self-contradictory |
| **D-016** "alone" contradicts PRESENT | **not fixed** | PRESENT = `Becky (wife)`, `Ken (husband)`; frame = *"You believe no one else is in this room."* |
| **D-017** prologue word band unreachable | **not fixed** | `Words: 935-1932`; model wrote **682** words; `wordBandMissed` again |
| **D-023** prologue should allow a longer scene | **not fixed** | band ceiling unchanged (1932); the failure is a *floor* miss, not a ceiling |
| **D-040** failed verification still publishes | **not fixed** | beat 1: `attempts=1, lastpass=0`, committed with `wordBandMissed` + `stopOverrun` |
| **D-022** prologue establishes the couple's sexual situation | **partial** | `prologue-aspect:relationship` and `:wants` exist; the *scene* says nothing about their sex life or the drive mismatch (privates carry the desire only) |
| **D-003** per-beat presence recorded | **not fixed** | beat 2 `arrivedAgentIds = []` while the facts record both arrivals |
| **D-001** state follows the page | **improved** | prologue now writes 4 aspects + `moved` ×2 + `gathered`; beat 2 writes `arrived`, `gathered`, `moved`, `seen` ×30 |
| **D-034 / D-045** close extracted; scene closes resolved | **untested** | no scene closed in 2 beats |
| **D-046 / D-051** gradient read, monotonic | **untested** | no `betrayal-act` at all |
| **D-047 / D-052** finish recorded; night ends | **untested** | 2 beats |
| **D-048 / D-049** alternation; husband rotation | **untested** | 2 beats |
| **D-044** consent is a decision | **untested** | no participation yet |
| **D-032** pretence reachable | **untested** | — |

**New observations (log, not yet items):**

1. **Duplicate `arrived` facts.** Beat 2 writes each arrival twice — once without `loc`
   (`arrived{a}`, `arrived{b}`) and once with (`arrived{a, loc: living-room}`). Four facts for two people.
2. **Theme ignition moved.** Beat 2 ignites `stag-vixen` (dominant) where the previous session ignited
   `exhibitionism` at the same beat, same cast presets. One sample cannot tell calibration from noise.
3. **Prose quality holds.** Beat 1 (682 words) and beat 2 (5,002 chars) read well; beat 2's arrival and the
   closing tableau are clean. The regression here is structural, not stylistic.

### Step 3 — `display.kneel` (living-room → game room, clock 29–39)

Passes verification (`attempts=1, pass=true`), 7,493 chars, band 510–1472. Facts: `displayed`, `milestone`,
`theme-window`, `thread-start`, `moved` ×3, `left`, `arrived`, `seen` ×6, `both-absent`.

| item | status | evidence |
|---|---|---|
| **D-030** display must specify the reveal and keep an innocent reading | **improved** | she kneels for a fallen box of chalk — *"she reached for the little box of chalk that had fallen there, and she stayed down… and she turned her head and looked up at Dean"* — *"She let him look."* Innocent reading present, offer present, no touch. Still no concrete reveal (thigh/underwear); the clause says "close enough to be looked at" |
| **D-015** encounter frame | **partial (unchanged)** | still *"Cover as much of the encounter as fits in this beat"* immediately above *"This beat is not an encounter"* |
| **D-025** company line names the principals | **not fixed** | *"You believe you are not alone: Priya, Dana, Graham are here with you."* — Becky, Dean and Ken are present and unlisted |
| **D-029** prose relocates the scene | **recurrence** | plan scene = `living-room`; the prose moves all three to the **game room**, then Ken to the hall. `moved` ×3 and `both-absent{a: Becky, b: Ken}` record the drift |
| **D-026 / D-028** role attribution | **recurrence, but caught** | extractor proposed `husband-attentive` **for Dean**; the adjudicator discarded it. The check works; the extractor still mislabels |
| **D-003** presence recorded | **not fixed** | `arrivedAgentIds = []` on a beat with three people in it |
| **D-032** pretence reachable | **not exercised** | Ken is written out with a phone call — a clean way to honour "the husband must not see", but not the pretence path |

**Good sign:** the scene clears the husband naturally (Ken takes a call and steps into the hall) instead of
staging him present and forbidding him to look. That is the shape the design wants.

### Step 4 — `display.upskirt` (game room, clock 39–49)

Passes (`attempts=1, pass=true`), 5,256 chars. Facts: `displayed`, `milestone`, `theme-window`,
`thread-continue`, `seen` ×12. No discards.

| item | status | evidence |
|---|---|---|
| **D-030** display must specify the reveal, keep the innocent reading, name who it is for | **FIXED** | The clause now reads: *"She shifts and her skirt rides up so the other man can see between her legs; it could have been the way she sat, and the husband does not look."* The prose delivers all three: *"the hem riding high, and she did not pull it down… the shadow of the table's edge fell across her knees and the pale inside of her thigh"*; Ken *"did not look up"* with his back half-turned; Dean's single glance *"and his cue knocked against the leg of the table"* |
| **stranger watching** (from D-030's scope) | **handled in prose** | Marcus is in the room and the writer turns him to the window: *"he did not look away from the window for a while, and when he did look back it was at the table and nowhere else"* |
| **D-025** company line names the principals | **not fixed** | PRESENT = Becky, Dean, Ken, Marcus; line = *"You believe you are not alone: Marcus is here with you."* |
| **D-003** presence recorded | **not fixed** | `arrivedAgentIds = []` |
| **D-026 / D-028** role attribution | **clean this beat** | no discarded claims |
| **D-029** scene relocation | **clean this beat** | plan `game-room` matches the prose (the step-3 drift resolved in the next plan) |

**Assessment (corrected after checking the whole family).** The display *family* was rewritten, not just this act:
all twelve display.* contracts now carry the same three-part shape — a concrete reveal, a deniable/innocent
reading, and who it is for / who must not see it. Eleven of the twelve do; **display.kneel is the outlier**
(*"kneels near him, close enough to be looked at"* — no concrete reveal), which is why the backlog still lists D-030
as open. The prose at step 4 honours all three parts. DisplayContentTests guards the family's *structure* (tags,
Private channel, deniability chain, no-touch clause) but **not the specificity of the reveal**, so a future content
edit could quietly regress it.

### Step 5 — `display.flash.ass` (game room, clock 49–61) — FAILED AND PUBLISHED

`attempts=1, pass=false`, 5,983 chars, verdict Skip. Two violations: `Commitment` (missed must-include) and
`Tempo`.

**What the prose did.** Becky bends to pick up her glass — *"the dress pulled up and the room's small gold light
lay along the back of her and the pale tops of her thighs"* — holding it *"a moment longer than the glass
needed"*. Then:

- **Dean did not look**: *"Dean was at the far end of the table with his back half-turned, chalking his cue, and he
  did not look up."*
- Ken did not look: at the bar, watching the window.
- **Marcus saw it**: *"Marcus stood at the corner of the table… and he had seen it, and he did not move… his eyes
  came up to her face and stayed there."*

| item | status | evidence |
|---|---|---|
| **D-030** flash.ass clause | **clause right, prose missed it** | the clause demands *"so the other man sees her bare ass; it is aimed at him and the husband does not see it"*; the target never looked, and "bare ass" became "the pale tops of her thighs" |
| **a stranger watching** (must-not) | **violated, NOT flagged** | Marcus saw it; the verifier raised only the missed must-include. A must-not breach went unnoticed |
| **D-040** published after failure | **still open** | `attempts=1, pass=false`, committed anyway (implementer's status is `in-progress`) |
| **D-001 / D-046** state follows the page | **state contradicted the page** | fact written: `displayed{a: Becky, b: Dean, aim: 'direct', what: 'flash.ass'}` — the state now believes Dean saw a display he explicitly did not look at |
| **D-026** discards | one, arguably right | `suspected` for Ken discarded (he is not suspicious in the prose) |
| **D-003** presence | **not fixed** | `arrivedAgentIds = []` |

**Assessment:** the contract now says the right thing; the writer staged the display for a man who wasn't looking,
a bystander saw it, and the beat published with the fact claiming the target saw. This is the clearest remaining
case of page and state disagreeing, and of a must-not breach going unflagged.

### Step 6 — `world.movement.stays-in-conversation` (living room, clock 61–69) — the arrival is replayed

`attempts=1, pass=true`, 3,943 chars, husband bound. Facts: `joined-activity`, `scene-beat`, `theme-window`,
`arrived`, `moved` ×3, `left`, `seen` ×2.

**The contract still contains both clauses**, unchanged from the audit (D-033):

> *"The husband stays where he is, held by the conversation he is in: show him not moving while the room moves
> around him."*
> *"Ken arrives in this scene during the beat: show the approach and the moment of arriving, not Ken already in
> place."*

**The prose obeyed the second one and replayed the opening:**

> *Ken stood at the mouth of the living room with his bag still in his hand, the front door not yet shut behind
> him…*
> *Priya came through the crowd toward him… "You made it. I was starting to think you'd driven past the house
> twice."*
> *"Two hours," Ken said. "And a wrong turn."*

At **20:01**, an hour after the prologue, Ken arrives at the party again — with his bag, greeted as newly
arrived, telling Priya about the drive. "bag" appears 7 times in the beat.

| item | status | evidence |
|---|---|---|
| **D-033** arrival clause contradicts the act | **still present, now producing a visible break** | both clauses quoted above; the writer followed the arrival one |
| continuity | **broken** | the prologue (beat 1) already staged this exact arrival; beat 6 stages it again |
| verification | **did not catch it** | `pass=true`, no violations; nothing compares the beat's staged event with facts already held (`arrived`) |
| **D-025** company line | **defensible here, wrong elsewhere** | PRESENT = Ken + 3 guests; line = *"Priya, Dana, Graham are here with you"*. Correct if "you" is the bound husband; the same builder lists only background in multi-principal scenes (beats 2–4), which is where it is wrong |
| **D-003** presence | `["e5043e83…"]` — populated (husband only), while 3 guests are in the prose |

**Assessment:** this is the worst continuity failure in the new session so far, and it happens on an ordinary
movement beat, not a display. The engine holds an `arrived` fact for Ken from beat 2 and still accepted a beat in
which he arrives.

### Step 7 — `wife.get-air` (game room, clock 69–85)

`attempts=1, pass=true`, 4,581 chars, verdict Play. Facts: `advance-refused`, `theme-window`, `seen` ×6.

**What the prose did.** Becky plays pool with Dean; Marcus is at the bar. The "air" arrives only at the end —
*"Becky went to the window and opened it a hand's width and the night air came in cool… and she took a breath of
it, deep"*. She never leaves the room; the garden is talked about (*"She'll have him in the garden by the
roses"*) but not entered.

| item | status | evidence |
|---|---|---|
| **D-029** scene relocation | **clean** | plan `game-room` matches the prose |
| **D-026** discards | **recurrence** | `courted` for Becky refused by the adjudicator, on prose where Dean is unmistakably working on her (*"You look better than fine… I'm a generous winner"*) |
| **facts vs page** | **`advance-refused` without a refusal** | the recorded refusal is a moment where their palms press and let go — no advance is made and refused that a reader could point at |
| **continuity** | **the replayed arrival propagates** | *"I'm still in my travelling clothes"*, *"I drove here and lost a wrong turn"* — at 20:09 she is still dressed from the journey, because beat 6 replayed the arrival |
| **D-040** | clean this beat | one attempt, passed |

**Assessment:** a competent scene on its own, but it inherits the arrival replay and records a refusal the page
does not show. Two acts in a row now have facts that overstate what happened.

### Step 8 — `om.claim` (game room, clock 85–95) — the best beat of this session

`attempts=1, pass=true`, 4,234 chars, verdict **Deviate** with a correct reason (*"the activity's missing people
are together in game-room, not in kitchen; the reroute is accepted"*). Facts: `stepped-out`, `asked`,
`thread-start`, `left`, `seen` ×6.

**What the prose did.** Dean puts down the rack and makes her choose:

> *"So choose one thing tonight that isn't on anybody's schedule, and I'll get out of the way of it… Not the
> polite thing. The thing you'd pick if the night belonged to you and not to the drive and the bags and the being
> good."*

And then the move that matters for the whole engine:

> *"And while you're choosing — push him. Whoever's got him out there by the roses. Push him at something. He'll
> say yes to you before he says yes to anybody in this house."*

Her private: *"first I want to see Ken's face when I put a dare in his hands and watch him decide whether he's
brave enough to take it."* She leaves to find her husband.

| item | status | evidence |
|---|---|---|
| **D-049** husband rotation | **working in prose** | the other man's agenda sends her to the husband; the next beat should be Ken's. If it is not, the rotation is still cosmetic |
| **D-026** discards | **recurrence (third this session)** | `husband-attentive` for **Dean** refused again — the extractor keeps offering a husband fact for the other man |
| **continuity** | **arrival replay still echoing** | *"not to the drive and the bags"* |
| **verification** | clean | one attempt, passed |

**Assessment:** the strongest beat of the new session — a decision, a strategy, and a hand-off to the third
principal. It is the first evidence that the loop can be broken by content rather than by a cap.

### Step 9 — `om.more-time` (game room → garden, clock 95–114) — the bound man is replaced by a bystander

`attempts=1, pass=true`, 3,869 chars, verdict Deviate (reroute reason correct). Bound: **Dean + Becky**. Facts:
`stepped-out`, `asked` ×2, `thread-continue`, `moved` ×3, `courted`, `seduction-push`, `forbidden-touch`,
`arrived` ×2, `noticed`, `seen` ×6.

**The prose is about Marcus, not Dean.** Marcus picks her up at the door, walks her to the garden, and gets the
proposition:

> *"There she is," Marcus said… "Come on. I'll walk you out to the garden…"*
> *"He asked me to pick something… And then he told me to come push you at something, so here I am, pushing."*
> *Marcus laughed… "He's a clever one. He knows I'd say yes to you." … his shoulder brushed hers…*
> *"Come back to the game room with me… and when the night's done being polite, we go upstairs."*

Mentions: **Marcus 9, Dean 4, Ken 0.**

**And every fact is written to the bound pair anyway:**

```
asked{a: Dean, b: Becky} ×2 · courted{a: Dean, b: Becky} · seduction-push{a: Dean, b: Becky}
forbidden-touch{a: Dean, b: Becky}  ← the shoulder that brushed hers was Marcus's
noticed{a: Becky, b: Dean}
```

| item | status | evidence |
|---|---|---|
| **D-057** role substitution (new, P0) | **observed** | bound Dean, prose Marcus; facts written to Dean; verifier passed |
| **D-049** husband rotation | **not working** | beat 8 sent her to find Ken; beat 9 has **0** mentions of Ken and never binds him |
| continuity | **broken twice** | (a) "push **him**… whoever's got him out there by the roses" (Ken) became "push **you**" (Marcus); (b) the promise of a Ken beat is dropped |
| **om.more-time** object | **wrong object** | the act is "suggest they see each other again"; the prose propositions Marcus for tonight ("we go upstairs") |
| verification | **failed to notice** | `pass=true`, no violations, on a beat whose bound man is off-page |

**Assessment:** the most serious state-integrity failure of the new session. The engine recorded Dean courting,
asking and touching his wife in the garden, none of which Dean did — and a beat that should have brought the
husband back instead handed his role to a bystander.



**What this pass cannot answer:** everything that needs a ladder, a close, a finish, a long run, or a third
principal. Those require a full night (20+ beats, ideally to breakfast).

---

## Pass 2 — *(pending: same session extended, or a new full night)*

To be filled with: session id, night report, per-beat findings, and the item statuses above re-scored.
