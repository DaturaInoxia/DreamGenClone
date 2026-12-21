# SESSION `45bbdd2b` — PASS 6 (genesis, prologue, full night)

New build, new session. Genesis is clean; the prologue breaks its own location; the night then escalates properly
and reads well, with the same mechanical failures still costing beats.

---

## Genesis — derived affect, and a very permissive wife

| | presets | arousal | tension | libido | boundary | conscience |
|---|---|---|---|---|---|---|
| Becky | `wife.uninhibited` + `high-libido` | **66.1** | 25.9 | 84.2 | **2.1** | 42.8 |
| Dean | `om.experienced` + `high-libido` | **62.2** | 44.1 | 83.4 | 44.5 | 32.8 |
| Ken | `husband.oblivious` + `low-libido` | **12.0** | 41.9 | 25.7 | 52.6 | 57.9 |
| Priya | `bg.guest` + balanced | 14.9 | 49.7 | 35.6 | 46.4 | 50.8 |
| Marcus | `bg.observant-friend` + balanced | 39.5 | 48.8 | 61.6 | 46.9 | 45.0 |
| Dana | `bg.reveller` + balanced | 28.4 | 50.6 | 49.5 | 47.3 | 52.2 |
| Graham | `bg.host` + balanced | 36.1 | 50.3 | 57.0 | 54.0 | 50.2 |

D-064's derived seeds hold: the wife at 66, the other man at 62, the husband at 12 — ordered, from disposition,
nothing flat. Two things that shape the night:

- **Becky's boundary is 2.1** — effectively no line at all, so any resistance must come from conscience (42.8) or
  risk, never from her.
- **Dean is `om.experienced`**, not dominant — a cooler register than the earlier sessions.

---

## Prologue — one attempt, still failed, and the target is missing

| | |
|---|---|
| attempts | **1** — the repair loop is gone (D-059's retry removal works) |
| verdict | **`pass=false`** — committed anyway (A4 still open) |
| words | **811** |
| verifier band | **1050–3354** (target 1500–2580, tolerance 30%) |
| printed to the writer | **nothing** |

**The writer is never told a length, and is failed for one.** The prompt's sections are `SETTING AND TIME`, `SELF`,
`LOCATION AND PRESENT AGENTS`, `PERCEIVED HISTORY`, `RELEVANT BELIEFS`, `CONTRACT`, `STYLE`, `OUTPUT FORMAT` — and a
search for `750`, `1250`, `1500`, `2580`, `3354`, "word count" returns **nothing**. The plan's `wordTarget` is
`{min: 750, max: 1250}`; the verifier still enforces the prologue's authored 1500–2580 band. **D-068 is not fixed in
this build** — and it is worse than "two targets", because the one enforced is invisible to the writer.

**The positional clause still fails.** *"IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned…"* —
the prose opens on the bags: *"Ken set his bag down on the hall carpet…"*. The gap line exists, later, and is good:
*"You know what I want tonight?" … "It's a party, Ken. One night. I'm going to say yes to things." … "Ask me at
midnight."* So the content is there; the position demand is what fails (B11).

**Facts and POV are clean:** three `prologue-aspect` facts, both private panels in the right voice.

## The prologue also breaks its location, and beat 2 replays the arrival

The plan is `hallway`. The prose ends *"…she went through the door ahead of him into the noise. The living room was
full and warm and loud…"* — and **no `moved` fact** is written. Beat 2 (`world.join-the-party`) then does what its
contract says (*"the couple comes in together from the hall"*) and the party greets them again: *"There they are. I
was starting to think you'd driven past the house and kept going." / "We put bags upstairs first."*

**Why:** STYLE tells the writer *"Advance the scene forward. **Move between locations**, escalate the dynamic"* while
the prologue's clause says *"Establish, do not advance."* The writer obeyed the style, moved them, and nothing
recorded it. **D-086.**

Also: the style ceiling printed for this beat is **`Rung 3 (Sensual)`** while the plan records `rung=2` — the ceiling
is a step above the beat.

---

## Beat 2 — `world.join-the-party` (living room, 15–35)

`attempts=1, pass=true`, 6,694 chars. `exhibitionism` ignites (dominant); `husband-stance` recorded.

**A strong beat.** The card table becomes the arena: Dean is dealing and recognises her — *"You. You're the one who
plays cards badly. I heard about you." / "Who told you that?" / "Your husband… Said one hand and no promises." /
"That's not what I said," Ken called. "I said one hand." / "One hand. I'm watching." / "You're playing," Becky said.*
Ken stands at her shoulder; the husband's stance is on the page and in the journal.

Three privates, three distinct wants, all in POV — Becky (*"Ken sitting down beside me instead of hovering feels like
a small yes"*), Ken (*"I want to keep being the one she looks up at"*), Dean (*"I want to see how far she'll take the
yes"*).

**The one flaw is inherited:** the arrival is staged again, `arrived` ×4 journaled a second time (D-086). Not this
beat's fault — it did what its contract says, and the hall is where the state still had them.

**Checked and clear:** the card table in the living room is not an error — the game room's description has a
billiard table, dartboard, armchairs and a bar, no card table, and `ambient.table-game` has a `true` precondition.

---

## Beat 3 — `display.kneel` (living room, 35–53, `pass=false`)

`attempts=1`. `displayed{what:kneel, aim:direct, deniability:plain}`, **`noticed{a: Ken}`**, `milestone`,
`theme-window` ×2, `moved` ×3, `courted`, `seen` ×18.

**The display is delivered exactly as asked:** *"She went down onto one knee on the wooden decking, and her skirt
rode up her thigh as she settled, and the neckline of her top dropped away from her as she leaned… It could have been
only the way she knelt."* One concrete thing to look at, aimed at him, nobody touching.

**But the audience is gone (D-087).** The act requires `present(husband)`; the plan had Ken at the table, and the
prose has Dean walk out to the tub — *"The hot tub's out back and it's empty…"* — with Becky following. The display
lands at an empty tub with only Dean, so the exhibitionism is performed in private and the risk is gone. And the
journal records `noticed{a: Ken, b: Becky}` for a man who was inside; what he actually noticed is her absence: *"She
was gone longer than it takes to feel water… I don't ask the question that's sitting right behind me."*

The `stopOverrun` looks like a false positive: it fired on her returning to the table, where the payoff lives —
*"You were gone a while." / "It's warm out there."*

---
# SESSION `45bbdd2b` — PASS 6, FULL NIGHT (18 beats)

Read from the journal: plans, contracts, facts, prose, private panels and verdicts. No browser run. Genesis and
beats 1–3 are in the earlier sections of this file; this section covers 4–18 and the night as a whole.

---

## The night at a glance

| beat | act | place | clock | rung | attempts | pass |
|---|---|---|---|---|---|---|
| 1 | `drama.prologue` | hallway | 0–15 | 2 | 1 | **false** |
| 2 | `world.join-the-party` | living room | 15–35 | 2 | 1 | true |
| 3 | `display.kneel` | living room | 35–53 | 2 | 1 | **false** |
| 4 | `world.movement.stays-in-conversation` | living room | 53–62 | 1 | 1 | true |
| 5 | `ambient.table-game` | game room | 62–81 | 1 | 1 | true |
| 6 | `ambient.music` | game room | 81–86 | 1 | 1 | true |
| 7 | `husband.couple-time` | living room | 86–93 | 2 | 1 | true |
| 8 | `husband.socialize` | living room | 93–105 | 2 | **3** | **false** |
| 9 | `husband.check-in` | living room | 105–120 | 2 | 1 | true |
| 10 | `fling.approach` | garden | 120–139 | 3 | 1 | true |
| 11 | `act.manual.mutual` | garden | 139–151 | 4 | **3** | **false** |
| 12 | `fling.aftermath` | **garden → guest room** | 151–168 | 3 | 1 | **false** |
| 13 | `fling.first-time` | guest room | 168–173 | 4 | 1 | **false** |
| 14 | `world.movement.husband-cards` | game room | 173–182 | 1 | 1 | true |
| 15 | `wife.keep-distance` | guest room | 182–193 | 3 | 1 | true |
| 16 | `fling.aftermath` | guest room | 193–207 | 3 | 1 | **false** |
| 17 | `husband.confront` | guest room | 207–222 | 2 | 1 | true |
| 18 | `fling.not-telling` | guest room | 222–234 | 3 | 1 | **false** |

**6 of 18 beats committed with `pass=false`** (1, 3, 8, 11, 12, 13, 16, 18 — eight counting the prologue and the
display). Theme windows now open for the theme acts — `exhibitionism` active at 3, `fling` active at 10, 12, 13, 16,
18 — so the D-083 "one beat then four paused" pattern is gone.

**Time:** 234 minutes (3h54m) for eighteen beats, ~13 minutes a beat, and the later beats are 5–20 minutes. Much
closer than the previous sessions' 175 minutes for nine beats.

---

## Beat by beat

**4 — `stays-in-conversation` (living room, 53–62).** Ken sits at the table with his cards; the room moves around
him; the kitchen door shuts behind him and the noise softens. *"She said she'd stay in because I did. That should
feel like something, and it does, a little, warm and strange."* The act's own clause is honoured, the husband gets a
whole beat of watching. **No defect.**

**5 — `ambient.table-game` (game room, 62–81).** Marcus brings a fresh deck; five at the table; the green felt and
the chips. Pure texture, correctly placed. *"Five at the table and the door shut, and I can feel the night settling
into something worth watching."* **No defect.**

**6 — `ambient.music` (game room, 81–86).** The music changes; the room settles. The only substantive fact is
`forbidden-touch` and `left` — but the prose is a quiet beat with Priya filing what she saw: *"Ken's knee against
Becky's, the two of them leaning in over her cards like nobody else is in the room — I file it."* **Good beat**; it
plants Priya as a witness.

**7 — `husband.couple-time` (living room, 86–93).** Ken comes with two glasses of wine and finds her by the fire.
`advance-refused`, `led` ×2: *"I had it ready to say and then her hand was on my sleeve and it was gone… He wanted to
say something and swallowed it, and I let him, and now I'm half sorry and half glad."* **The best husband beat of the
early night** — he tries, she deflects, and both privates know it.

**8 — `husband.socialize` (living room, 93–105).** Three attempts, all failed on the **same** class:

> `proseContradiction: the Perception check 'beat' is bound to 'Ken', but the confirming fact 'missed' was authored
> from 'Becky'`
> `…the prose showed the Perception outcome the plan refused: the fact 'courted' names 'Becky', 'Ken', 'host'`

This is **D-071's family again at a different act**: the check's subject and the fact's author disagree, so the beat
is unwinnable. The prose itself — Priya's dog photo — is fine and deliberately mundane.

**9 — `husband.check-in` (living room, 105–120).** Graham brings a dish; Ken checks in with her; `told` fact; the
`fling` theme ignites (dominant). Her private: *"He asked and he meant it, and I gave him the easy answer — loose,
room in the night — because the true one is…"* **Good**; the theme change is the hinge of the night.

**10 — `fling.approach` (garden, 120–139).** She goes out to the dock and finds Dean at the fountain. Facts:
`desire-spoken` ×2, `forbidden-touch`, `mutual-engagement`, `emotional-surrender`, `seduction-push`. *"My heart is
going so hard he must feel it through my palm. I decided this on the path and I am not taking it back."* **The pivot
lands**, and the theme is active exactly here.

**11 — `act.manual.mutual` (garden, 139–151).** Three attempts, three different complaints:

- `ladderRungOutrun`: the prose landed **5a** on a beat whose rung is **3c**;
- `mustIncludeMissing`: *"Both hands at once — his between her legs while hers are on him"* — the prose has her say
  *"No. You first."* and he works her alone;
- `stopOverrun`: the scene runs past the act into *"Now we go somewhere with a door."*

The prose is explicit and good — `wet-pussy` is journaled, her arousal is authored — but the act demanded mutual and
she redirected. That is a **character choice the act does not allow**, and the beat was failed for it.

**12 — `fling.aftermath` (garden → guest room, 151–168).** `stopOverrun`: *"the scene runs past the aftermath into a
new encounter and its aftermath: 'Then his shirt came off and she pulled him down onto the bed'"*. This is
**D-085 again, and worse**: the aftermath beat carries them up the back stairs, into the guest room, and stages the
**first time** — so the encounter happens here.

**13 — `fling.first-time` (guest room, 168–173).** The act that should have been the first time opens on the
afterglow — *"Becky lifted her head from Dean's shoulder… her eyes going from his mouth to the line of his jaw"* —
and fails on:

> `mustNotPresent: the render carries the forbidden clause 'every time they do this'`

Which is **true and revealing**: the prose says *"every time they do this"* because they already did, one beat
earlier. The violation is a symptom of the ordering bug, not a style slip.

**14 — `world.movement.husband-cards` (game room, 173–182).** Ken takes a drink to the game room and sits down with
Dana. *"This is easy, this is fine — cards in his hands, a drink he can reach without getting up. Whatever is going
on…"* The husband removes himself and the act shows it. **No defect.**

**15 — `wife.keep-distance` (guest room, 182–193).** She stands at the window, he sits on the chair arm; `forbidden-
touch` ×2, `seduction-push`, `mutual-engagement`. Her private is the night's thesis: *"I want this, and the wanting
has gone quiet and certain instead of guilty."* **The act is nominally "keep-distance" and she does not keep it** —
which fits the state and reads well.

**16 — `fling.aftermath` (guest room, 193–207).** Ken walks in with **her overnight bag**:

> *"There you are… I thought you'd want your things up here before the room fills up with coats."*

The act wanted `Ken does not notice`; the prose has him notice — *"He had looked straight at her flushed throat and
her rumpled top and he had seen a wife"* — and the beat fails `mustIncludeMissing`. **The prose is right and the
plan is wrong**: a husband who walks in with her bag *and* sees them is better drama than one who doesn't, and the
act's outcome should have allowed it.

**17 — `husband.confront` (guest room, 207–222).** He comes back — *"Back again"* — and the confrontation lands
sideways: *"I got it out of her, and it wasn't the thing I feared, it was a game."* Facts: `asked` ×2, `following`,
`left` ×2, `both-absent`. The close takes all three downstairs. **The best beat of the back half**: the husband
confronts and the truth is smaller than his fear.

**18 — `fling.not-telling` (guest room, 222–234).** Ken steers Dean to the game room — *"Rules first. You'll pick it
up in a round."* — and leaves Becky at the door. `lying-to-husband`, `overheard`, `scene-close`. Two failures:
`mustIncludeMissing` (the act wants the moment of **not telling her husband**, and the prose puts her at a door
instead) and `stopOverrun` (it runs past the act into Ken calling *"Becky? You coming?"*).

---

## The night in one paragraph

**It escalates, and it reads.** Cards → the display → the husband's two glasses → the garden → the fountain → the
back stairs → the guest room → the confrontation. The theme machinery works (windows active at 3, 10, 12, 13, 16,
18), the husband is a character with his own want and suspicion, and the wife's arc from *"I'm going to say yes to
things"* to *"the wanting has gone quiet and certain instead of guilty"* is coherent across eighteen beats.

**And five mechanical families still break beats:**

| family | beats | what |
|---|---|---|
| **D-085 order** | 12, 13 | aftermath stages the first time; first-time opens on the afterglow and fails for *"every time they do this"* |
| **D-071 check/fact author** | 8 | Perception check bound to Ken, fact authored from Becky — unwinnable |
| **D-074 rung outrun** | 11 | prose lands 5a on a 3c beat |
| **stop conditions too tight** | 11, 12, 18 | each beat runs one step into the next natural beat and is failed for it |
| **outcome vs prose** | 16 | the plan says Ken does not notice; the prose has him notice, and the prose is better |

**And A4 is still open**: eight beats committed failing, including two of the night's best (12's encounter, 17's
confrontation is the exception — it passed).

## What I would fix first, in order

1. **D-085** — it is now demonstrably corrupting the night's centrepiece (the first time), and it costs two beats.
2. **The stop conditions** — three beats failed for continuing into the next beat; a stop is a *scene* boundary, and
   the plan should reserve the next act rather than fail the render.
3. **D-071's family** — beat 8 is unwinnable for the same reason beat 13 of the previous session was.
4. **D-087** (display without audience) — it did not recur, but the mechanism is still open.
5. **A4** — a failed beat must not publish; eight of eighteen did.

---

## Corrections after operator review (beats 12, 13, 16, 17)

**Beat 13 is not an afterglow — it is the explicit sex scene, and it is the better one.** It opens with them lying
together, then they have sex again, and *that* is where the explicit prose lives (Rung 4). My earlier note called it
the afterglow; that was wrong. What is true: **the night has two first times** — beat 12 stages the encounter under
the `aftermath` label, beat 13 stages it again under the `first-time` label with "newness" language. The ordering bug
(D-085) is real; my description of the second beat was not.

**The heat ceiling is not the problem (D-089 withdrawn).** Rung 3 (Sensual) is correct for a non-graphic beat and
Rung 4's directive is strong and right. The operator has ruled: the style is fine, the scenes are too short.

**The length is set by the tempo, and the tempo says "moment".**

| tempo | word target |
|---|---|
| `tempo.linger` (used by the fling acts) | **120–250** |
| `tempo.steady` | 200–400 |
| `tempo.prologue` | 550–800 |

So the two sex beats were budgeted at **120–250 words**, and the number is **not printed** in the render prompt at
all. The encounter is ~120 words in beat 12 and ~200 of ~780 in beat 13 because that is the share the beat's budget
implies — not because the ceiling forbade more.

**The single change to make (D-113), on its own:** raise the Scene targets so an act beat is a scene
(`tempo.linger` ~450–800, `tempo.steady` ~350–650), print the number the verifier uses, and add one clause to the
acts — *"the act itself is the body of this beat; the walk, the door and the aftermath are the frame."* Nothing else
in the same pass.

**Beat 16 / 17, corrected.** Ken **knows** at 17 — *"I've been pretending all evening. So have you. So has he"* — and
hands her the exit by accepting her question about a game's rules. At 16 the prose says he saw the evidence and read
it as innocent (*"he had seen a wife getting the bags sorted… went back down the stairs whistling"*). The two beats
contradict each other on what he knows, and **no `husband-stance` fact is written at either** (**D-110**). The right
reading of the page is *"he knows and lets her keep the lie"*; the journal cannot say it.
