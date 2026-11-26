# DRAMA — VERIFICATION LOG

Running record of post-implementation verification passes. One section per session. Every line names the
evidence (JSON field, prose quote, or night-report number). Status vocabulary:

- **fixed** — the original failure is gone, at the level where it was observed
- **partial** — some of the mechanism changed, the observable failure remains
- **not fixed** — unchanged
- **untestable** — the session did not exercise it
- **regressed** — worse than before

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
