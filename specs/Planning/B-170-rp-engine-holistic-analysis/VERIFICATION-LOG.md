> **Note (2026-11-26):** the running beat-by-beat record for session `a0be8977-df7d-4a8c-a98a-929337854a2f`
> (Pass 4) now lives in **`SESSION-a0be8977-PASS4.md`**. This file keeps the earlier passes and the corrections
> made during Pass 4; where they disagree, the session file is authoritative for Pass 4.
# DRAMA — VERIFICATION LOG

Running record of post-implementation verification passes. One section per session. Every line names the
evidence (JSON field, prose quote, or night-report number). Status vocabulary:

- **fixed** — the original failure is gone, at the level where it was observed
- **partial** — some of the mechanism changed, the observable failure remains
- **not fixed** — unchanged
- **untestable** — the session did not exercise it
- **regressed** — worse than before

---

## Pass 4 — session `a0be8977-df7d-4a8c-a98a-929337854a2f` (2026-11-26, post-D-063/D-064)

**Genesis — D-064 part 1 verified in a real session:**

| | presets | arousal | tension | thrill | libido | boundary | conscience |
|---|---|---|---|---|---|---|---|
| Becky | uninhibited + high-libido | **64.8** | 39.2 | 41.7 | 81.2 | 13.2 | 81.1 |
| Dean | dominant + high-libido | 64.9 | 40.7 | 14.9 | 87.5 | 37.3 | 20.0 |
| Ken | oblivious + low-libido | **12.0** | 40.5 | 7.6 | 28.8 | 68.2 | 44.2 |

Marriage: love 92.5 / 82.0 · trust 62.3 · resentment 13.7 / 7.0 · commitment 78.3 / 82.7. The warmest marriage
audited so far — and the affect is derived, ordered and plausible.

### Prologue — good prose, seven attempts, committed failing

`attempts=7, pass=false`, `Status = Committed`, 4,857 chars (~880 words).

| item | status | evidence |
|---|---|---|
| **A2 / D-015** | fixed | no `encounter`, no `Possible here`, no `Undress limit` |
| **A5 / D-025** | fixed | no belief/company line at all |
| **A4 / D-040** | **still broken** | seven attempts, all failed, committed anyway |
| **D-059** length policy | **not implemented** | band still printed as `1050-3354; 1050 is a floor (target 1500-2580, tolerance 30%)`; length still retried |
| **D-068** two word targets | **new, and the cause** | contract `wordTarget = {min: 750, max: 1250}` while the printed/enforced band is 1050–3354; every attempt wrote 759–802 words, i.e. inside its own contract |
| **B11** positional clause | still present, still unenforced | *"IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned"*; the prose opens with *"Becky shifted her overnight bag…"* and passed |
| **B7 / D-022** | **working** | `prologue-aspect:relationship` and `:wants` carry detail; both wants are spoken: hers *"one evening where he's the one who comes looking"*, his *"I'll be in the corner by the snacks by nine"* |
| **Part 5** words not numbers | **working** | *"under her coat she was already warm, the drive and the anticipation of it settling low in her"* — arousal 64.8 shown, not stated |
| extraction | minor | `relationship` and `wants` share the same detail string (one quote reused for two aspects) |

**The prose itself is the best prologue yet for *this* marriage** — warm, teasing, and specific:

> *"You know I'm going to be the one working the room while you find a wall, and I'll be hungrier for the night
> than you'll ever be for the snacks."*
> *"I'll be in the corner by the snacks by nine and you'll have to come pry me out."*
> *"You could be more interesting than the coffee. It's not a high bar. The coffee here is terrible."*

She put her tongue ring in; he puts his hand over hers. The gap is stated as a joke, both wants are audible, and
the warmth of a high-love marriage is on the page.

**Assessment:** content and state are now doing what they should. The failure is purely mechanical — two word
counts that disagree and a repair loop that retries length seven times instead of accepting a good short scene.

---
### Beat 2 — `world.join-the-party` (living room, 17–28)

`attempts=1, pass=true`, 5,705 chars, bound **Becky, Ken and Dean**. Facts: `arrived` ×4, `gathered`, `moved`,
`theme-ignited` (**fling**, dominant), `seen` ×30.

- **Continuity is clean**: *"Graham… 'I was starting to think you'd driven past the house and kept going.' / 'We
  stopped for the bags'"* — picks up the prologue; the party's interior matches the prologue's description.
- The three principals are on stage and the room has a life of its own (Priya, Dana, Graham banter).
- **Observation:** no `intention` facts at all in this session, where the previous build's join beat produced two
  ("give her the one dance"; "go to the garden and see whether Dean follows us out"). Either those came from prose
  claims the extractor no longer catches, or the content no longer states them. Worth a check, not yet an item.

### Beat 3 — `fling.approach` (living room, 28–41)

`attempts=1, pass=true`, 4,098 chars, bound **Becky + Dean**. Facts: `desire-spoken`, `asked`, `courted`,
`thread-start`, `theme-window`.

**The act is mostly delivered**: Dean's private confirms the crossing — *"She picked me out of this whole room and
walked over"* — she asks a leading question (*"You said you were good at remembering. What else…"*), Ken's
shoulder turns to the window, and the room keeps going around the two of them.

**But the commitment has no object.** The close reads:

> *…she was the stone now, and the fire was hot on her cheek, and she leaned the half-inch closer and **said the
> where**.*

No place is named anywhere in the beat (the only "garden" is Graham talking about the lights). So the beat commits
her to *something* a reader cannot hold, and the journal records `asked`/`courted` but no place either. **New item:
D-069.**

**Assessment of the two beats:** the night is now behaving like a story — arrival, a room with people, the other
man's attention, the wife crossing to him. The remaining problems are objects and counts, not behaviour.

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
|---
### Beat 4 — `om.leading-question` (living room, 41–55) — the new act fires, and its wiring is broken

`attempts=2, pass=false`, `Status = Committed`, 3,329 chars, bound Becky + Dean. (The step also survived a
**360-second hung verifier call** — provider stall, cancelled by timeout, then retried.)

**The prose delivers the idea.** Dean, plainly: *"You've been thinking about something all evening."* She
answers in her own words: *"I've been thinking about how I never do this… I don't want to be that tonight."* Then
he turns it into a proposition — *"I want you to come upstairs with me tonight"* — which the act forbids.

| item | status | evidence |
|---|---|---|
| **D-071** check/fact mismatch | **new, P0** | the Disclosure check is `subjectRole: other`, but its lands-fact is `desire-spoken{a: wife}` → `proseContradiction: the check is bound to Dean, but the confirming fact was authored from Becky`, on **every** attempt |
| **D-070** register vs clause | **new, P1** | the clause demands *"He asks ONE question… His question is not a proposition and names no act"* while the register adds *"declarative: he says the thing plainly… no question mark where a statement belongs."* The writer obeyed the register — no question, and a named act — and the verifier failed the question |
| **A4 / D-040** | still broken | committed with `pass=false` after two attempts |
| **D-056** the new act exists | **working** | `om.leading-question` was selected and its clause is the one we designed |
| the prose | good until it overreaches | her disclosure is real; the "come upstairs" proposition is the drift the register invites |

**Assessment:** the act is a real improvement in vocabulary and its failure is mechanical — a check bound to the
wrong speaker and a register that tells the writer *not* to ask the question the act requires. Both are small,
local fixes; neither is a behaviour problem.

|---
### Beat 5 — `ladder.1a` (living room, 55–68) — the rung is broken, recorded, and published

`attempts=1, pass=false`, `Status = Committed`, 4,342 chars, bound Becky + Dean. Facts: `intimacy-step`,
`forbidden-touch{a: Dean, b: Becky}`, `boundary-asserted{a: Becky, b: Ken}`, `courted`, `activity-skipped`.

**What the prose does well.** Ken reaches for her collar; she catches his wrist and puts his hand back down —
*"I'm not cold, I'm just not done with my coat yet"* — and he laughs and drifts off to the story about the
lights. That is `boundary-asserted{a: Becky, b: Ken}`, extracted correctly, and the oblivious husband used well.

**And what breaks the rung.** The beat's clause is *"Bodies close without touching — the charged air between
them"*, and the prose gives the opposite:

> *Dean… came back with two glasses and gave her one, and his fingers were around the glass below hers when she
> took it, so that for a moment their ha[nds…]*

The extraction writes `forbidden-touch{a: Dean, b: Becky}` — so the engine **saw** the contact. It committed
anyway. The verifier's only complaint was the *missing* clause:

> `mustIncludeMissing: Noticing each other's breathing, proximity, warmth — the prose instead: 'their hands were
> on the same cold piece of glass' with no rendering of breathing or warmth`

| item | status | evidence |
|---|---|---|
| **A4 / D-040** | still broken | `pass=false`, committed |
| **B13** must-not enforcement | **recurring** | a `forbidden-touch` fact at a no-touch rung is recorded and published; the verifier flagged the missing must-include instead |
| **D-001** rung vs page | **recurring** | the plan said "no touching", the page touched, the journal kept both |
| extraction | working | both the contact and the boundary are recorded accurately |
| prose | strong | the glass hand-off is a genuinely good beat — which is the problem: it is the right scene for a later rung |

**Assessment (corrected).** This passage is **not wrong**. Ken's hand toward her collar, her easy deflection
(*"I'm not cold, I'm just not done with my coat yet"*), his laugh and drift to the lights — that is an
affectionate, oblivious husband being handled gently. Dean's glass hand-off — *"his fingers were around the glass
below hers… and did not move her hand, and he did not move his, and the ice knocked once"* — is the most deniable
contact possible: object-mediated, unreadable as intent, in plain sight. And Ken then removes himself to fetch
towels, which is the husband handing them the opportunity out of his own character rather than a contrivance, while
Dana plants the hot tub.

The failures are the checkers', not the prose's:

1. `forbidden-touch` fired for an **object-mediated brush**. The fact model needs `incidental-contact` (a hand-off,
   a steadying hand, a shared glass) separate from `intimate-contact` (holding, caress, skin). Only the second
   belongs at a no-touch rung.
2. The must-include failed on a **word list** (*breathing, proximity, warmth*) although the prose renders nearness
   and stillness better than stating them. The clause should accept evidence — breath, heat, stillness, the
   deliberate effort not to move — rather than require specific nouns.

Pacing note, not a rule: if 1a wants "no touching" as a hard line, the first **intimate** touch must be reserved for
1b. Object-mediated contact should count as proximity, so this scene stays legal at 1a and 1b still has its
milestone.

|---
### Beat 6 — `world.movement.stays-in-conversation` (living room → garden, 68–104) — the husband gets a real interior

`attempts=1, pass=true`, 4,028 chars, bound **Ken alone**. Facts: `joined-activity`, `moved` ×4 (Becky, Dean, Dana,
**and Ken** → garden), `courted`, `overheard`, `activity-skipped`, `gathered`.

**The contract is now only the act's own clause** — *"The husband stays where he is, held by the conversation he is
in"* — and the arrival replay of B2 is gone. The prose obeys it: Ken stands at the garden door with a towel,
arguing about the hot-tub lid and the timer while Becky and Dean slip past him into the garden. **And the towel is
a callback**: at the end of beat 5 he said *"There's a stack of them in the room upstairs… I'll bring the lot
down"*, and here he is holding one. That is the tightest continuity of any beat in the audit.

**The close is the best husband writing so far:**

> *He thought how she used to look at him like that at parties, years ago, before the talking about lids and timers
> had become the whole of what he had to offer. He wanted to say something that wasn't about the filter. The words
> were there, somewhere under the noise he'd been making all night…*

and his private: *"I want her to look at me the way she just looked at the garden — like there's nowhere else she'd
rather be. I don't know how to ask for that without sounding like I'm keeping score."*

| item | status | evidence |
|---|---|---|
| **B2 / D-033** arrival replay | **stays fixed** | one clause; no bag, no "you made it" |
| **D-049** husband rotation | **working** | Ken bound alone; first time since beat 2 |
| continuity | **excellent** | the towel from beat 5; Dana brings the towels she was asked for |
| the act | delivered | he stays; the room moves around him; he follows only in the close |
| minor | 36-minute span | a "moment" covering 68–104 minutes of clock |

**Assessment:** the strongest beat of this session. The husband stops being furniture: he has a want, a regret and
a thing he cannot say, and the act that gave him the beat was *staying still*.

|---
### Beat 7 — `wife.keep-distance.witnessed` (garden, 104–124) — the erosion is on the page

`attempts=1, pass=true`, 5,806 chars, bound **Becky, Dean and Ken**. Facts: `tension-spike`, `moved` ×2,
`intention` ×2 (**intentions are back**), `arrived`, `seen` ×2, `both-absent`.

**The contract is the eroded version of the old gate:**

> *"She chooses to close the distance without letting Ken see it: she wants him, the reasons she keeps away have
> gone quiet, and nothing shows."*

**And the prose renders that erosion almost verbatim** — the thing D-064 was built for:

> *…the reasons she kept her distance had gone quiet, all of them, one after another, like a radio turned down in
> another room.*

Then she steps in and puts her hand flat on his chest, over the coat, feels his heart going; Dean says her name;
she says *"Don't"* — and the witness **acts**:

> *From the deck past the bamboo, Ken's voice came clear: "Becky, the water's perfect, get in here."*
> *Becky's hand slid down Dean's coat and away, and she stepped back… "Coming," … and then, to Dean, in a voice
> that was even and ordinary, "You too."*

| item | status | evidence |
|---|---|---|
| **D-064** erosion / transient resistance | **visible in the prose** | "the reasons she kept her distance had gone quiet… like a radio turned down" |
| the act | delivered exactly | she closes the distance, the husband is present, nothing shows, and she withdraws when he calls |
| **B10** intentions | **recording again** | two `intention` facts this beat, absent in beats 2–3 |
| **D-049** rotation | working | three bound roles, husband included |
| continuity | strong | the towels, the lid, Dana already in the water |

**Assessment:** the best *construction* of the session — the act's meaning, the character's state and the
husband's presence all land in one scene, and the concealment is tested by the witness speaking rather than
merely existing.

|---
### Beat 8 — `ladder.1b` (hot tub, 124–141) — three attempts, and the contract is hotter than the step

`attempts=3, pass=false`, `Status = Committed`, 7,861 chars. Bound Becky + Dean. Facts: `intimacy-step`
(code **1b**), `forbidden-touch`, `seduction-push`, `desire-spoken`, `missed`, `betrayal-act{gravity: 10,
what: "a touch through clothes"}`, `self-justified`, `left` ×2.

**Every attempt failed on the same thing — length:**

```
A1  stopOverrun: 1268 words against the band 280-1144
A2  stopOverrun: 1309 words
A3  stopOverrun: 1280 words  (+ a missed must-include)
```

while the plan's own `contract.wordTarget` is **{min: 200, max: 400}**. That is the D-068 pattern again, with a
different pair of numbers: the plan says 200–400, the verifier enforces 280–1144, the writer produces ~1,280.

**And the contract is a rung ahead of the step (new item D-072).** `ladder.1b`'s per-rung map is:

```
"1"/"2": deliberate hand brush · cupping the face · tension of the first intentional touch through fabric
"3":     hands on bare skin · breath against a throat · his weight pressing her back · buttons, straps and
         hooks giving way
```

The plan recorded **`rung = 3`**, so the writer was given the hot set — on a beat whose `intimacy-step` fact says
**1b** and whose `betrayal-act` says *"a touch through clothes", gravity 10*. The prose duly delivered more than
1b: *"Becky's pulse beat in her throat where his mouth had been"* — a mouth at her throat — while the journal
recorded a clothed touch.

| item | status | evidence |
|---|---|---|
| **D-072** intensity rung vs ladder step | **new, P0** | `rung=3` selects the hot clause set for a `1b` beat; journal records the mild act |
| **D-068** two word targets | **recurrence** | plan 200–400 vs band 280–1144 |
| **A4 / D-040** | still broken | three failed attempts, committed |
| prose | strong | the tub geometry (Ken on her left pouring wine, Dean opposite) and *"his eyes came around — a brief, level look that had nothing of the heat in it and everything of a question answered"* |

**Assessment:** the scene is well written and well staged, but the engine cannot say how far it went: the contract
asked for undressing, the page delivered a mouth at her throat, and the journal recorded a touch through clothes.
That is the D-001 family at its most concrete — three different answers to "what happened in this beat".
**Corrections to the above (2026-11-26, operator review).**

1. **POV error, missed by me — new item D-073.** Dean's private panel at beat 8 reads:

   > *"**He** pulled back so fast it stung, and now **he** sits there like a stranger while Ken pours wine six
   > feet away. I want **him** to look at me once, just once…"*

   That is **Becky's interior filed under Dean's agent id**. I read the scene prose, the facts and the checks each
   beat, but I was skimming the private panels for content rather than checking whose head they were in. From now
   on every panel is read for POV agreement: the panel must be in the agent's own voice, must not refer to the
   agent in the third person, and its object pronouns must fit the other participant.

2. **Length is overruled — the beat was in bounds.** The operator's reading: the prose *"read well, it used what
   it needed"* — Dean asserting the moment it was clear, Becky not saying no, the interruption, the awkwardness
   after, and the sense it would have escalated had Ken not come back. A 1,280-word scene against a 280–1144 band
   is not a defect of the writing; it is the model's natural length and the band's problem. **D-059 stands as
   written:** length never causes a rejection.

3. **D-072 withdrawn — the journal was right.** Nothing went under clothes and nothing came off: his hand on her
   chest **over the coat**, her hand on his chest **over the coat**, a kiss at her throat. `betrayal-act{gravity:
   10, what: "a touch through clothes"}` describes exactly that. My "the record lags the page" reading was wrong;
   the only remaining beat-8 defects are the POV swap (D-073) and the length rejection (overruled).

|
| Becky | `wife.uninhibited` + `high-libido` | 86.1 | 60.0 | 55.9 |
| Dean | `om.experienced` + `high-libido` | 76.1 | 78.2 | 52.0 |
| Ken | `husband.oblivious` + `low-libido` | **17.9** | **7.7** | 0.4 |

Marriage: love **25.8 / 21.6**, trust 23.2, resentment 20.6 / 22.5, commitment 70.4 / 62.6. Origins `null`.

Trust is seeded and symmetric (D-018/D-019 hold). The **love is low** for a marriage with high commitment — a
new slant this cast brings and the prologue would have to state.

### Beat 1 — the prologue (4 attempts, passes on the 4th)

| item | status | evidence |
|---

### Beat 9 — `ladder.1c` (hot tub, 141–175) — the contract asks for what the verifier rejects

`attempts=3, pass=false`, **`rung = 4`** with an act labelled **`1c`**, committed, 6,472 chars. Bound Becky + Dean.
Facts: `theme-ignited`, `forbidden-touch`, `boundary-asserted`, `seduction-push`, **`near-discovery`**,
`backed-off`, `intention`, **`husband-arousal`**, `wife-desire-other`, `scene-close`.

**The staging is good.** Ken pours, hands out glasses and leaves for the game room — *"Don't be long"* — and the
beat's own best line is the near-miss: *"That was close." / "Very close."* The kiss is held *"a breath away, barely
touching… questioning"*, Dean says *"Tell me,"* against her mouth. Both private panels are in the **right POV**
this time (D-073 clean).

**And the checks fight each other.**

| attempt | check | what it said |
|---|---|---|
| 1 | `ladderRungOutrun` | *the prose landed rung '5a' on a beat whose own rung is '1c'* — because his fingers reached the edge of her suit |
| 2 | `mustIncludeMissing` | *"What the act is, in plain words — his hand between her legs, the wet of her"* — because the prose had not gone far enough |
| 3 | same | same |

The contract itself contains the intensity-4 clauses (*"his hand between her legs"*, *"her fingers closed round the
hard length of him"*, *"no fade and no cut away"*) — so attempt 1 is failed **for obeying the contract**, and
attempts 2–3 are failed for a *different* clause the same contract contains. No draft can satisfy both.

**New item: D-074** — the contract text is chosen by the plan's intensity (`rung = 4`) while the verifier judges
against the act's ladder code (`1c`). One source of truth is needed; the acceptance is that a beat's contract can
never contain a clause its own verifier rejects.

**Assessment:** the prose is in bounds and well staged; the engine's two rungs make the beat impossible. This is
the clearest case in the whole audit of a beat failing for the engine's contradiction rather than the writing.
**Operator review of beats 8–9 (the repetition).**

The two beats are the same beat. Same place (hot tub), same pair, same shape — the husband nearby, the two of them
close because they are alone, the husband returning or almost returning — and the clock gives them **17 + 34 = 51
minutes** for a conversation, a near-kiss and a kiss. It reads as five minutes, and the second beat feels like the
first.

The prose itself says so: Dean's private at beat 9 — *"Ken's gone twice now and come back twice, and the third
time he won't."* A character is commenting on a repetition the engine produced.

Logged as **D-075**: a place/scene budget (no two consecutive beats in the same place with the same pair and the
same interruption), beat duration derived from the prose (D-006), and no consecutive near-misses.

Also found while checking: at beat 9 the facts record `moved{Dean → game-room}` and `moved{Becky → garden}` while
the close has them both still in the tub — *"Not here," she said, and her hand… found him hard under the water*.
D-029/D-001 recurrence.
|---

### Beat 10 — `world.movement.wife-garden` (garden, 175–200) — the breath beat

`attempts=1, pass=true`, 2,350 chars (**~250 words**), bound **Becky alone**. Facts: `joined-activity`,
`left-activity`, `scene-beat`, `theme-window`, `moved`.

**The contract is delivered exactly:** *"She leaves the room she was in and goes out into the garden for the air:
show the leaving and the cold outside, and that nobody follows her out at once."* She crosses the flagstones in a
towel, the cold hits the wet of her shoulders, the garden door stays shut, and the footsteps go *away* toward the
house. The solo private is in the right POV and is the best line of the beat:

> *"I came out here to be followed, and nobody came. That should sting more than it does — but the cold on my skin
> is honest, and I want one more minute of it before I have to decide what kind of night this is."*

| item | status | evidence |
|---|---|---|
| the act | delivered | leaving, cold, nobody follows; a genuine breath after the near-miss |
| **D-073** POV | clean | one panel, Becky's own voice |
| rotation | working | solo beat, no pair, no husband — the cast breathes |
| **length** | **passes** | ~250 words inside its own target 200–400, accepted on attempt 1 — the short path is not punished |
| **D-006** time | **worse evidence** | **25 minutes** of clock for a walk to a fountain and three minutes of standing still |

**Assessment:** a good, quiet beat that does what a movement act should — changes the room, gives the character a
private moment, and lets the night breathe. It also sharpens D-006: this is the clearest case of an advance with
nothing to justify it (the prose stages perhaps three minutes; the clock gives twenty-five).
**Continuity check against beats 8–9 (operator prompt — my earlier read was in isolation).**

The beat satisfies its own contract but **contradicts the previous beat's close**, which I had not checked:

| beat | last line / fact |
|---|---|
| 9 close | *"…she turned and went along the boards toward the far gate with her towel clutched against her… and she did not look back to see if he followed, because the water running off her legs and the gravel under her feet and **the sound of his steps behind her on the boards** told her everything she needed."* |
| 9 facts | `moved{Dean → game-room}`, `moved{Becky → garden}` — **the journal says Dean went to the game room**, while the close has him following her out |
| 10 opening | *"Behind her the garden door stayed shut. **Nobody came out after her.**"* |
| 10 facts | `moved{Becky → garden}`; the footsteps at the end go *away* toward the house |

So the reader is told in one beat that he is behind her, and in the next that nobody followed — with no bridge. Either
he followed as far as the trellis and stopped, or she told him not to, and the beat must say so. **D-076** is the
guard for this: a beat must reconcile with the previous beat's close (who was where, who was following whom), and
the journal's movement facts must agree with the close they came from (D-029 recurrence at beat 9).
|---|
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

---

## D-142 (spec v2) — built, tested, and one real night (2026-11-29)

**Session ids:** `368f2886-64bc-4c7d-9952-2dfbc1d0131b` (night 1, unpinned, 40 beats, seed 51, The Party,
wife.uninhibited + sexself.exhibitionist, husband.oblivious). Failed pinned attempts: `7c1d437e-f998-4d9c-93db-635da21666ec`,
`artifacts/analysis/d142-night-brief2`, `artifacts/analysis/d142-night-cover`.

| item | status | evidence |
|---|---|---|
| the scene kind is derived per beat and all four kinds occur | **fixed / working** | night 1: facade 17, brief 4, private 8, open 6 of 40 beats; each beat's plan carries `brief.actKind` and `brief.actBudget` (private 3, brief 2, facade/open 0) |
| an act's own "one act per beat" rule is replaced while an act is open | **working (unit + orchestrator)** | `OpenAct_SuppressesTheOneActClause_AndReplacesIt`; `D142ActRecordIntegrationTests` on the real pack — `act.kiss` then `act.neck` gives `act-in-progress 1d` after `act-closed 1c how=escalated`, and the second contract has no one-act clause and carries the continuity clause naming "a kiss" |
| the husband's position never receives the act's name | **working (unit)** | `HusbandPosition_NeverReceivesTheNamedAct` |
| the act budget promotes the matching finish | **working (unit)** | `BudgetSpent_PromotesTheMatchingFinish`: the eligible finish keeps 10 × 3 × 1.5 = 45 and outranks the rung, below the ceiling |
| the exemption is once per scene | **working (unit)** | `BudgetFinishExemption_IsOncePerScene` |
| a budget-spent beat with no eligible finish promotes nothing | **working (unit)** | `BudgetSpent_NoEligibleFinish_ClosesWithTheReturn` |
| §11 brief acceptance (1–2 acts, then a finish) | **untestable in a night on this build** | night 1 selected **zero acts** in 40 beats; three pinned attempts to force one failed on `presence:other` (twice) and on the public-facade spark (once). Act selection is D-139/D-140/D-141 |
| §11 private acceptance (3–6 acts then a finish) | **untestable, same cause** | night 1's 8 private beats played display/om/fling prose, no `intimacy-step` |
| §11 facade acceptance (no finish, husband present) | **passes by construction** | night 1's 17 facade beats: zero acts, zero finishes |
| §11 open acceptance (contact only, no finish) | **passes by construction** | night 1's 6 open beats: zero acts, zero finishes |

**Honest reading of the night:** the new machinery is correct where it can be exercised (unit and orchestrator on the real
pack), and the derivation is visible on every beat of a real night. The one thing the night cannot show is the thing the
spec's acceptance is about — an act actually being played — because on this build the selector still does not choose one.
That claim is unchanged by D-142 and remains the P0 the backlog already carries.

---

## D-142, second pass — the act chain starts (2026-11-29)

**Sessions:** `368f2886-64bc-4c7d-9952-2dfbc1d0131b` (before), `75af4199-185d-4eb5-beb6-bd05984ebdd0` (6 beats, act drawn),
`316170b2-3ad9-4529-ad45-16a602355592` (40 beats, chain running), `0a8b2607-ffa7-42ec-b87c-8d7fdb07941c` (40 beats, final build).

| claim | status | evidence |
|---|---|---|
| an unpinned night draws no act | **observed (before)** | `368f2886`: 29 act candidates on every beat, eligible on 1, **drawable on 0**; `thread:exposure` (step 6), `theme:reserved:public-facade` on all 11 entry acts (step 8) |
| the thread may not exclude the ladder with no scene open | **fixed** | `EscalationIsNeverExcludedTests.ALiveSceneThread_NeverExcludesAnEligibleAct`; in-scene Stage 2 behaviour unchanged |
| a live theme may not exclude the ladder with no scene open | **fixed** | `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`; `ThemeLivenessTests` in-scene precedence unchanged; both theme sweeps green |
| acts are drawn and played in a real night | **fixed, observed** | `316170b2`: 15 act/finish beats, 12 rungs, 3 finishes; `0a8b2607` (final build): 8 act beats, 5 rungs, 2 finishes |
| the act record follows the rung | **fixed** | `act-in-progress`/`act-closed` emitted at the commit, gated on `rungEarned` (night `75af4199` had shown `scene=0` on a beat with no rung) |
| a finish inside an act closes it `finished` | **fixed (unit)** | `SceneBoundary` reads the step's own `finish` fact first; not re-nighted yet |
| every act beat earns its rung | **not fixed** | 3 of 8 act beats in `0a8b2607` and 3 of 15 in `316170b2` earned none; `ladderRungOutrun` and the Commitment clause miss are D-122 change 3 |
| the scene kind ends its brief window | **content gap** | `0a8b2607`: `slipped-away` was never superseded, so the kind stayed `brief` for 22 beats |

**Honest reading:** the act chain now starts, climbs and finishes in a real night on the shipped build. Two things remain
named rather than fixed: the over-performing prose (the page goes further than the recorded rung, so some beats take 7
attempts and some earn no rung — D-122 change 3), and the return beat not being reachable after a long brief (content).

---

## The operator's session 8df71e24 — acts fire, then fail on a walk they never needed (2026-11-29)

**Session:** `8df71e24-d0af-4d33-a698-ed8bd1361054` (9 beats at the time of reading; its plans carry `brief.actKind`, so it
is on the D-142 build). It contains **one act beat**: step 3, `act.touch.clothed` (kind `private`, plan place `den`).

**Why it did not read as an act.** The beat committed with `attempts=1, pass=false` on one violation:
`mustIncludeMissing: "Becky leaves where this beat started and goes to The Den — Other Man's Overnight Room during it: show the leaving, the walk and the moment of arriving there"`.
No `intimacy-step` and no `act-in-progress` fact exists for the session, so the rung was withheld (D-122 change 4) and no
scene opened — the night played on as non-act beats. The clause came from the act's authored
`relocation: private-if-needed`: a **clothed touch** relocated the pair from the living room to the den, and the contract
then required the writer to stage the walk.

**Cause, and the rule that fixes it:** an act must relocate **if and only if its own precondition needs the window**
(`cover` / `slipped-away` / `privacy >= 50`). The 3x+ acts carry that arm — relocating them is how a private act becomes
legal — but six warm-ups carried `relocation: private-if-needed` with no window arm: `act.bare-skin`, `act.breast`,
`act.grind.clothed`, `act.grind.naked`, `act.touch.clothed`, `act.undress`. Their relocation is removed; the 3x+ acts keep
theirs. Pack `drama-core@1.7.1`, hash `09492271…`, 6 entries upgraded.

**Tests:** `ActRelocationTests` 2/2 (relocation <=> the act's own window arm; the six warm-ups stay in the room and the
private acts still relocate), `FinishFollowsTheActTests` 3/3 (the finish family is restricted to the finish that ends the
OPEN act), `PackValidityTests` 4/4 — 9/9.

**Not yet observed:** a night on 1.7.1. The operator runs it.

---

## She refused, the encounter ends — the lock at session 25b8846b (2026-11-29)

**Session:** `25b8846b-25e6-47c6-9943-fedf925ec472` (18 beats). The act chain worked (1d → 1e → 1f, three scenes' worth of
records), then at step 11 a `boundary-asserted` fact landed and **every act became ineligible for the rest of the night**:
from step 11 to 18, all 29 act candidates failed `preconditions`, so no act could open the next encounter. The night only
restarted when `fling.first-time` (not a ladder act) happened to write a rung at step 15 and bump `world.scene.number`.

**Cause.** The acts' guard is `not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))`, and
`world.scene.number` is the count of scene OPENS. Closing the encounter does not advance that number, so the assertion from
the closed scene kept matching every later beat — and acts are the only thing that can open a new scene. A closed loop.

**Fix (operator's ruling: "she refused, the encounter ends"):**

1. `SceneBoundary.CloseReason` now closes the pair's encounter as `declared` when the step commits a `boundary-asserted`
   or an `advance-refused` naming that pair — the refusal ends the encounter in the same step (and ends the open act record
   `how: scene-closed`).
2. The 41 `boundary-asserted` guards and the 12 `advance-refused` guards in the pack are now scoped to an OPEN encounter:
   `(count(scene-open{pair}) <= count(scene-close{pair}) or not exists(...))`. The refusal bites inside the scene she
   refused; once that scene is closed it is spent, so the next act may open the next encounter.

Pack `drama-core@1.7.2`, hash `5c374d0b…`, 41 entries upgraded.

**Tests (targeted):** `SceneBoundaryTests` 18/18 (`ABoundaryAssertion_ClosesTheEncounterAsDeclared`: a boundary assertion
and a refused advance each close with reason `declared`, and the open act record closes `scene-closed`),
`RefusalEndsTheEncounterTests` 2/2 on the real pack's own preconditions (the act is blocked while the encounter is open and
legal again once it is closed; the same for a finish with `advance-refused`), `PackValidityTests` 4/4.

**Not yet observed:** a night on 1.7.2. Expected: after a refusal the next beat can draw an act again, and the encounter
that follows is a NEW scene (number advanced), so its ladder may open at any code.

### 11. FIFTH PASS (2026-11-29) — the display now has an answer (`act.show.him`), the ladder lets it play, and a display costs her something

Operator directions, implemented:

1. **`act.show.him`, a rung at `2c`** — the empty slot between her bare skin (2a) and her breasts (2d). Initiated by the
   other man, gated on `exists(fact(displayed, {a: wife, b: other, what: flash.pussy}))` — only the pussy flash — and it
   writes `intimacy-step 2c` plus `displayed{a: other, b: wife, what: cock}`. Content: he takes it out, strokes it, she
   watches / touches herself / puts her hand or mouth to him. No relocation: it plays where they are.
2. **A display costs her something.** All nine `display.*` acts now write `wife-desire-others{a: wife, b: other}` as an
   engine effect, so the fact's own drift (`libido +2, conscience −2, selfRegard −2`) lands deterministically instead of
   being withheld as a prose-decided interpretation. (The extraction rule is unchanged: prose still cannot decide a reading;
   the engine now decides it because the engine chose the display.)
3. **No private room, no scene-close for a display** — dropped, per the operator: the place is fine, the encounter begins
   where they are.
4. **The ladder exception**: a rung tagged `display-answer` may play from ANY anchor while the display it answers is in
   force (`LadderPolicy.Deny(..., displayAnswer: true)`), because a display is not a rung and the answer would otherwise
   have to wait for the code order. A scene a finish closed still refuses it.

Pack `drama-core@1.7.3`, hash `d604f3d3…`, 682 entries (`inserted=1`, `upgraded=9`).

**Tests (targeted):** `DisplayAnswerTests` 3/3 (`act.show.him` exists at 2c with the tag and reads only the flash; the
ladder allows it from any anchor but never after a finish; the selector offers it only when she has flashed him),
`PackValidityTests` 4/4, `PackCatalogValidationTests` 4/4, `LadderPolicyTests` + `RefusalEndsTheEncounterTests` green — 21/21.

**Named for the next pass:** after `act.show.him` (2c) the ladder continues to 2d/2e/3a, so "she goes down on him" still
needs those codes first; if the operator wants the hand/mouth directly from the answer, the next step is a second
display-answer rung (e.g. 3c or 5b) conditioned on `displayed{what: cock}`.

---

## THE LADDER IS A GUIDE, NOT A SCRIPT (2026-11-29, operator clarification)

**What the operator said:** the ladder was never a strict flow to be followed by every sex scene. It is a guide so the
writers have the full picture of a typical scene (so models do not all write the same thing), with links to stats so an
inhibited character does not jump into acts she is not comfortable with.

**What the engine did:** `LadderPolicy` required exactly the NEXT implemented code in a scene, no skips (D-122 change 5 /
D-139). That is how his display (`2c`) was answered by "his mouth on your breast" (`2d`) instead of "your hand on his
cock" (`3a`): the natural answer was not the next code.

**What changed:** the code order now ORDERS a scene instead of dictating it.

| rule | before | now |
|---|---|---|
| skip forward | refused (`ladder:not-next (anchor 1e, expected 1f)`) | **allowed** (`2c` → `3a`, `1c` → `5b`) — the act's own arousal/boundary gate is the comfort rule |
| jump back | refused | refused (`ladder:backwards (anchor 2a)`) — going back reads as a reset (session 65f7ef4d) |
| same code twice | refused | refused (`ladder:repeat (anchor 2a)`) |
| finish closes the ladder | yes | yes |
| any act opens a scene | yes | yes |

The strict signature (`Deny(..., implementedCodes)`) is kept as a delegating overload so callers/tests need no churn; the
implemented set is no longer consulted. The `display-answer` special case added an hour earlier is deleted — a forward skip
is now legal for every act, which is the same rule without the exception.

**Tests (targeted):** `LadderPolicyTests` 8/8 (skips legal, backwards/repeat refused, anchor is the deepest code, finish
closes, holes no longer matter), `DisplayAnswerTests` 3/3, orchestrator suite green, `PackValidityTests` 4/4 — 74/74 in the
targeted set. The one red in the wider targeted run is the pre-existing `ActCycleTests.APublicPlace_AllowsTheActsOnlyInsideAWindow`
(content drift, unrelated).

**Risk to watch in a night:** with skips legal and D-140's `+ tier*8` interest term, the deepest eligible act can win early,
which could make scenes jump to penetration and become samey in a new way. If a night shows that, the tuning knob is a
next-rung interest preference (e.g. the next code keeps ×1.0 and a skip ×0.75) — a guide that guides the draw, not a gate.

## D-134 / operator ruling B — the Asset Manager is the single author of a Drama place (2026-11-30)

**The change:** `DramaLocationsProjector` reads the six place affordances and the owner role from the asset row (one
shared rule set, `PayloadSchemaValidator.ValidatePlaceAffordanceSet`, fail-fast `DRAMA-CFG-002` naming the node); the
`AuthoredLocation` lookup and the S2-19 authored-place gate are deleted (sub-rooms project like linked places);
`SceneAssets` gained `DramaSurfacesJson`/`DramaUndressLimit`/`DramaFacilitiesJson`/`DramaSound`/`DramaWalkIn`/
`DramaOpportunity`/`DramaOwnerRole` with Location Studio editors; the pack's `locations[]` is drama-only only (both
shipped setups `[]`) and the arena/presence place checks moved into the projection; a one-time idempotent
`drama-location-affordances` DbQuery command valued the 18 linked rows (15 sub-rooms inherited their nearest complete
ancestor; backup taken; re-run verified 0 changes); the pack regenerated with a new `pack-manifest` command that
rebuilds `pack.json` from the directory (the pack is converter output plus 55 authored entries; the 1.8.1 manifest had
been hand-maintained) — `drama-core@1.9.0`.

**Verified:** `DramaLocationsProjectorTests` 9/9 (asset-sourced affordances; sub-room projection without setup
authoring — fails on the pre-ruling code; named failures for a missing surface and an activity naming an unknown
place; drama-only retention; privacy derivation; owner from the asset row). `ScenarioSetupConverterTests` asserts the
empty locations. `B168LocationNodePersistenceTests` round-trips all seven columns and survives an ordinary upsert.
Solution build 0 errors. Dev DB inspection: all 12 Party rows and 9 Campground rows carry values; the bunkies inherit
`none`/`full`/`[lock]`/`muffled`/`long`; the one unvalued Drama-included row is unlinked and inert. Targeted suite
(projector, converter, validator, catalog, B168, pack seeding, session creation): 134/134.

**Not proven / open:** (1) the content-test migration — ~35 real-pack test files read the pack setup directly or create
snapshot-less sessions; under B they must run the projection the app runs (`DramaPartyAssets` helper built; ~40 such
failures in the 2026-11-30 full run, alongside the concurrent D-146 session's own in-flight reds and its mid-flight
`SceneBriefBuilder` test migration, which briefly broke the test build and then cleared); a night on the new build is
still due (the running app is on the pre-ruling build until the operator's next `publish-and-run`). (2) The in-session
set-dressing decision (D-134 fix part 3) is an operator call, not implemented. (3) The dev DB's active catalog still
seeds pack 1.6.27; the 1.9.0 pack reaches it at the app's next restart (deliberately not force-seeded, so the running
old app is not broken mid-session).
## D-147 - the brief-family slip-away becomes an engine-authored move (2026-11-30, operator ruling "do 1")

**What changed:** `brief.slip-away` declares `relocation: "private-if-needed"`; the must-include drops
"the corridor (or stair, or garden)" for "the place she stops in is quiet and empty". `ActSpec` gained a `Relocation`
field in `ThemeFocusActConverter` (null for every other focus act - `return-composed` and `hide-mark` intentionally
unchanged: they gate on co-presence with the husband and order no departure). No engine code changed - the placement,
suppressed-relocation gather, arrival and contract-relocation machinery is the ladder's existing tested path.

**Verified:** the regenerated pack entry carries `"relocation":"private-if-needed"` and the reworded must-include;
`ThemeFocusActTests.SlipAway_IsAnEngineAuthoredMove_PrivateIfNeededAndNoInventedArchitecture` pins the policy, the
absent `location` and the must-include's freedom from corridor/stair/door; the ThemeFocusAct table and the
`RelocationTests` suite green (54/54 targeted, 0 failed). Pack `drama-core@1.9.1` seeded into the dev catalog
(`upgraded=1, unchanged=703, pruned=0`) - new sessions from the running build get the new payload without a restart,
because the relocation machinery it exercises already ships in that build.

**Still due:** a night - the acceptance is that a new session's slip-away carries the engine-authored destination in
its plan (arrival recorded) and the prose invents no door, lock or partition. The original defect was measured in
session `5e926fee` step 4, whose prose wrote a living-room door the place record does not have.
---

## G1 — the four-flip acceptance table (recorded 2026-12-01, deterministic runs)

**What this is.** The program's completion criterion: one scenario, four reruns, each flipping exactly ONE thing, with the
four divergence columns recorded. The table below is the **deterministic** evidence (the divergence instrument suite,
seed `20261118`, the real pack `drama-core@1.9.8`); the **night** — the same four flips played with a live model so the
prose can be read — is the one step still owed to the operator, and it is called out per row.

| flip | what changed | measured column | red / green | evidence |
|---|---|---|---|---|
| **W — the wife's preset** | `wife.uninhibited`+`sexself.high-libido` vs `wife.curious`+`sexself.balanced` vs `wife.reserved`+`sexself.low-libido` (same seed, same scenario) | opening: stat distance 0 / 509.5 / 1099.5; end-state 0 / **616.9** / **1188.46**; changed beats 0 → **5/6** → **5/6**. Mid-scene: 0 / **458.6** / **993.42**; changed 0 → **4/4** → **4/4** | **GREEN** (monotone; trajectory moves) | `ProfileDrivenDivergenceTests.TwoProfiles_SameScenarioAndSeed_DivergeEarly`, `DoseResponse_*` |
| **H — the husband's preset** | `husband.oblivious`+low-libido vs `husband.observer`+low-libido, same seed, noticing beat pinned | `husband.watchful` propensity **0.1000 → 0.8500**; at draw 0.4422 the branch is **`falls-flat` vs `lands`** (`husband.games` 0.1833 → 0.7000) | **GREEN** (the drama/knowledge moves) | `HusbandDivergence_MeasuresTheNoticingChannel`, `HusbandDivergence_NoticingOutcomesDiverge` |
| **OM — the other man's preset** | `om.nice-guy` vs `om.dominant` (Dean, balanced libido held), same seed | mechanism: `om.flirt`/`om.pursue` **0.4818 → 0.2901**, `om.claim` **0.60 → 0.925**; **sequence identical** on the acceptance seed (the +1 pool means the acting man can change) | **MECHANISM GREEN / SEQUENCE RED** (B3; the red is the +1 lever E2's pool content addresses) | `OtherManDivergence_MeasuresHisChannel`, `OtherManDivergence_HisOwnBeatsDiverge` |
| **+1 — the topology** | one other man vs two (Dean + Sam, both proper Party characters) | with one man the `other2`-bound acts (`compete.compare`) are **ineligible by name**; with two the same act is reachable. Flipping **Sam's** own preset changes the beats **he** initiates | **GREEN at unit level**; the night-level same-seed comparison still needs the one-suitor session harness | `MultiOtherMenCompleteTests.E4_OneOtherManCannotReachTheOther2Acts_AndTwoCan`, `SecondOtherManDivergence_HisOwnBeatsDiverge` |

**Reading the table.** Three of the four columns are green as measured, and the fourth (OM) is green on its mechanism
with its *sequence* red for a cause the +1 flip itself explains: with two suitors the man who acts can change, so the
pair-level sequence is not the right unit. The night claim — the prose each flip produces — is not in this table and
cannot be: it needs live sessions and the operator's read, exactly as the plan's G1 says.


## D-153 / D-154 implementation pass (2026-12-01, session analysis `882f9755`, pack `drama-core@1.9.10`)

**What was verified, and where:**

| change | verification | status | evidence |
|---|---|---|---|
| both claim beats retire once the arrangement is accepted (`om.claim` v7, `claim.test-him` v2) | static pack test reads the ACTIVE payloads and asserts the `not exists(fact('accepted', {a: husband, b: wife}))` gate on both | **fixed** (unit; night pending) | `PackValidityTests.Pack_ClaimBeats_RetireOnceTheArrangementIsAccepted`; `drama-seed` `upgraded=5 pack=drama-core@1.9.10` |
| `om.claim` declares the husband (non-rendering; the placement gate requires him in the beat's room) | the D-152 role-name guard walks every CEL field of every storylet against its declared roles | **fixed** (unit) | `Pack_StoryletExpressions_NameOnlyTheRolesTheStoryletDeclares` green with the new binding; active payload roles `[other, wife, husband(renders:false)]` |
| the claim-mode live-theme flags read the journal (`theme-ignited {theme}` via `ClaimModes.ThemeLive`) | table-driven unit tests over journaled facts; the old `theme.`-dot scan is deleted, so one decision path remains | **fixed** (unit) | `ClaimModesTests.ThemeLive_ReadsTheJournaledIgnitionFact`, `ThemeLive_MatchesTheFamilyNotThePresenceOfAnyThemeFact` |
| the extraction states the every-walker relocation rule (system + user prompt + `moved`/`following`/`arrived` hints) | prompt-shape test asserts the rule text in both messages; the pack validates and reseeded | **fixed** (prompt; night pending) | `PresenceLocationVocabularyTests.ExtractionPrompt_RelocationRuleNamesEveryWalker`; `drama-seed --check` `707 entries` |
| pack/manifest integrity after the hand-patched entries | the manifest/round-trip/hash tests over all 707 entries | **fixed** | `Pack_ManifestAndEntryFiles_Agree`, `Pack_ManifestHash_MatchesTheEntryPayloads`; `pack.json` `1.9.10` hash `e8f69429...` |

**Targeted suite:** 33/33 green (PackValidity + ClaimModes + PresenceLocationVocabulary), re-run after the one
line-wrap assertion fix in the relocation test.

**Full suite:** 94 pre-existing failures, all attributed to other in-flight work and NONE to this change - the
`char.sam`/GEN-011 family (the documented E1 removal, D-150), the operator's dev-DB setup opening at `hallway`
against the pack's declared locations, the missing `finish.penetrative.her.md` (D-146's finish rework),
`rival-status` fact type added without its observability row, and the `DramaNightView`/`FinishMoveSelector`/drift
edits of the parallel cast-parity sessions. No failure message names any file or entry this pass touched, and the
one blast-radius family (`DisclosureSubjectRoleTests`) fails on `om.brag`/`om.pursue`/`theme.wife-reawakening.*`
- `om.claim` writes `asked`, which that test's confirming set does not even read.

**Night owed:** one real session on the re-pinned/new catalog: after a group walk-out the next beat's map must hold
every walker in the new place with `stag.joins`/`stag.watches`/`facilitate.arrange-to-watch`/`group.husband-joins`
eligible; and once `accepted` is journaled no `om.claim`/`claim.test-him` may draw.


## D-156 implementation pass (2026-12-01, the sanctioned ask; pack `drama-core@1.9.11`)

| change | verification | status | evidence |
|---|---|---|---|
| the two offer acts exist and ask HIM once the couple has accepted | pack payloads parsed through the schema validator; the D-152 role-name guard walks their CEL | **fixed** (unit) | `StagOfferTests.TheOfferActs_Exist_AndAskHimOnceTheCoupleHasAccepted` |
| his answer is the decided uncertainty, from HIS numbers | the check's subject/class/propensity and both branch facts asserted on the real payloads | **fixed** (unit) | `StagOfferTests.HisAnswer_IsDecidedFromHisOwnNumbers` |
| the ask is reachable from the accepted state, before any intimacy, and only once | real-CEL eligibility before/after the knowledge pair and after each answer | **fixed** (unit) | `StagOfferTests.TheAsk_IsReachableFromTheAcceptedState_AndOnlyOnce` |
| the four sanctioned modes wait for his yes | a real before/after over the pack's CEL: refused with everything else in place and no answer; live with one journaled yes (watch and join proved in their own mutually-exclusive bands) | **fixed** (unit) | `StagOfferTests.TheSanctionedModes_WaitForHisYes` |
| his decline closes the family without breaking anything | every mode stays refused on the declined answer | **fixed** (unit) | `StagOfferTests.HisDecline_ClosesTheFamilyWithoutBreakingAnything` |
| the family's existing proofs stay honest | `StagCompleteTests.GateState`/`StagFacts` and `GroupCollectionCompleteTests.StageState` carry the answered proposition by default; no assertion weakened | **fixed** | `StagCompleteTests` 37/38 (the 1 red is the pre-existing `TheActsAreReachableInThePartysArenas` arena failure, same message as the 94-baseline); `GroupCollectionCompleteTests` green |
| pack/manifest integrity with the 3 new entries | manifest round-trip/hash over all 678 kind-folder entries; `drama-seed --check` 678; dev DB at 1.9.11 with the new rows Active | **fixed** | `Pack_ManifestAndEntryFiles_Agree`, `Pack_ManifestHash_MatchesTheEntryPayloads`; `drama-seed` unchanged=677 pack 1.9.11 |

**Full suite:** 96 failures vs the 94-baseline. The delta is the two `ProfileDrivenDivergenceTests.DoseResponse_*`
instruments, both newly pinned at `@s0b1`/"scene 0 beat 1 (facade)" repeating - the scene-identity symptom of the
parallel session's D-157/D-158 `SceneBriefBuilder` work that landed between the two runs (attribution evidence and the
residual caveat are recorded in the cast-parity program's SESSION LOG). No failure names any file, entry, or beat this
pass touched; the offer acts are ineligible in those nights (no `accepted`, no live stag theme) and `om.claim`'s pool
eligibility in the party room is unchanged.

**Night owed:** after `stag.propose`/`stag.ask-her` accept, the offer act must draw and say the ask plainly; his
journaled answer must open (or close) `stag.watches`/`stag.joins`/`facilitate.arrange-to-watch`/`group.husband-joins`;
and no `om.claim` may fire once `accepted` exists (D-154). Existing sessions must re-pin or be recreated to see 1.9.11.

## D-147 closed done-done (2026-12-02, operator ruling)

The operator closed D-147 without a further night: the reproduction (session `5e926fee` step 4 - the invented
living-room door) remains the observed evidence, the pin test and the seeded `drama-core@1.9.1` payload are the
recorded proof, and the relocation machinery the beat now exercises is the ladder`s own tested path. Reopen only on NEW
night evidence of invented architecture.