# The theme model

**Status: proposed.** This replaces the eight migrated legacy themes with a coherent set derived from
what the night is actually about. Nothing here is implemented; it is the model to build to.

---

## 1. Principles

1. **A theme is the kind of night it is**, not a phase, chain or lock. It biases which situations are
   likely (D-06, A-39). It never makes an act impossible.
2. **The engine picks the theme, emergently.** No keyhole at session start. Each beat, every theme's
   spark is tested against the *live* state; whichever catches governs while it lasts; when it releases,
   another can catch. The cast's numbers decide, and they move during the night.
3. **Every theme needs both a wife component and a husband component**, multiplied — neither side alone
   can produce it. The one exception is **Awakening**, where his component is the *cause* (neglect) and
   he then becomes irrelevant.
4. **Discovery is not a theme.** It is the branch where the husband finds out, and it belongs to
   whichever theme was running.
5. **Scenarios supply conditions; other-man profiles supply history; themes supply the shape.**

---

## 1b. Implemented ids — the pack uses these names (2026-11-27)

The nine themes below are implemented in the pack. **Four carry a legacy id**: the migration kept the bundle, spark, acts and
ignition and did not rename the strings, and nothing in the engine compares an id to this document. Read the right-hand column
as the real name when you are looking at content, tests or facts.

| # | theme (this document) | implemented id |
|---|---|---|
| 1 | Exhibitionism | `exhibitionism` |
| 2 | Under his nose | **`public-facade`** |
| 3 | The Affair | `affair` |
| 4 | The Fling | `fling` |
| 5 | Awakening | **`wife-reawakening`** — **disabled in the pack** (`"disabled": true`, D-087) |
| 6 | Stag | **`stag-vixen`** |
| 7 | Cuckold | **`threesome-exclusion`** — its ten acts are the `humiliate.*` family |
| 8 | Competition | `competition` |
| 9 | The Collection | `collection` |

**A rename is cosmetic and is NOT planned.** It would touch ~331 test files and 223 content files to change strings the engine
never compares. The one substantive item is a *separate* threesome theme (a threesome that may or may not take the cuckold path),
which is new content, not a rename.

---
## 2. The nine themes

| # | theme | what it is | wife component | husband component | he knows | lean |
|---|---|---|---|---|---|---|
| 1 | **Exhibitionism** | she displays to entice him — the flash, the bend, the deliberate show | exhibitionism, thrill, self-regard | inattention — present, not looking | no | W 80 / H 20 |
| 2 | **Under his nose** | the act itself with him present and unaware — concealed in plain sight, or briefly aside | nerve, thrill, appetite for danger | presence without attention | no — until discovery | W 60 / H 40 |
| 3 | **The Affair** | they have done it before — prior intimacy, a routine, an excuse that already works | appetite + willingness to lie, and the habit of it | his absence **or** his inattention; his suspicion if it grows | no, until the pattern shows | W 65 / H 35 |
| 4 | **The Fling** | the **first** time with this man — no history, no routine, nothing to fall back on | freedom, novelty, disinhibition | present, absent, or indifferent — he isn't what makes it possible | no | W 80 / H 20 |
| 5 | **Awakening** | good sex rewrites her: inhibitions fall, risks appeal, her standards drop, and she wants sex — and to make men come — more than she wants anything else | receptivity + a skilled lover; then self-reinforcing | neglect, or poor sex, as the **cause** | no, or too late | W 90 / H 10 |
| 6 | **Stag** | she is with another man with his blessing, and it pleases him — he joins, or watches and enjoys it | openness, trust, appetite | **compersion + encouragement** | yes, and he wants it | W 40 / H 60 |
| 7 | **Cuckold** | she takes another man and **excludes** him — made to watch, wait, listen, or be told afterwards | assertiveness, coldness, appetite for power | **humiliation desire** | yes, and it's the point | W 50 / H 50 |
| 8 | **Competition** | two or three men courting her at once — she hasn't chosen | appetite, attention need, indecision | unaware, or amused, or threatened | no | W 70 / H 30 |
| 9 | **The Collection** | she has more than one lover and juggles them | appetite, nerve, organisational coldness | unaware, or knowing and unable to stop it | maybe | W 75 / H 25 |

**Group is not a theme — it is a scene shape.** Three or more in the room is something *Stag*, *Cuckold*,
*Awakening* or *Competition* can escalate into. Cuckold does not need a group at all: two people in a bed
and the husband in the hall is the purest form of it, and so is her telling him about it afterwards.
Whether he joins, watches or is excluded is decided by his numbers and the situation, inside whichever
theme is running.

### Awakening's transformation — what actually moves

Awakening is the only theme that **permanently changes who she is**. Each genuinely good encounter moves a
set of her numbers, and the numbers decide what she will do next.

| her number | direction | what it means in play |
|---|---|---|
| `boundaryFirmness` | **down** | what she would not do, she now might |
| `conscience` / `guiltProneness` | **down** | the guilt stops arriving before the act |
| `riskTolerance` | **up** | the husband nearby stops being a reason not to |
| **standards** (her selectivity in a partner) | **down** | men she would have refused become acceptable — the stranger, the plain one, the friend |
| `need.sexual` | **up** | she initiates rather than allows |
| **her need to come** (`need.climax`) | **up** | she seeks her own orgasm, asks for it, directs him |
| **her need to make men come** (`need.toGive`) | **up** | giving pleasure becomes its own appetite — the blowjob she offers, not offers to give |
| `need.novelty` | **up** | one man isn't enough; the new one is the point |
| `disposition.exhibitionism` | **up** | being seen stops being a risk and becomes a pleasure |

The ladder of what it unlocks: **one good lover → she wants it again → she initiates → she takes a stranger
→ she takes two** (the last needs the multiple-others slice). The transformation is what turns a *fling*
into *the collection*, and it is the one theme whose state outlives the night.

Two of those numbers do not exist yet — **standards/selectivity**, **need to come**, **need to make him
come** — and they are what make the later stages expressible; the rest exist and only need the drift.



- **Under his nose → Discovery**: he notices, investigates, confronts. Same theme, different ending.
- **The Affair → Discovery**: the alibi breaks; the friend talks; the receipt.
- **Awakening → Collection**: one good lover becomes two, then three.
- **Competition → Collection**: she chooses, and then another one arrives.
- **Stag → Cuckold** (and back): his enjoyment sours, or his humiliation becomes the point — the same
  night can move between them as his numbers move.
- **Awakening → The Collection**: one good lover is not enough, and the standards that kept her to one
  are gone. The night after an awakening is a different woman's night.

---

## 2b. The husband's side — disposition, knowledge, acceptance

Every theme reads two things about him: **what he wants** and **what he knows**. Neither is a single
flag — both are states that move during a night, and they combine.

### His disposition (six numbers)

| dimension | what it does |
|---|---|
| **voyeurism** | he wants to *see it*: the watching, the doorway, the recording, being told in detail |
| **compersion** | her pleasure pleases him — no shame, no humiliation, just glad she's happy |
| **humiliation** | he wants to be *degraded* by it — compared, made to wait, made to serve, dismissed |
| **encouragement** | he actively makes it happen: suggests, arranges, gives them the room, says yes |
| **jealousy** | he fears losing her — the force that makes discovery a threat rather than a game |
| **attentiveness / perceptiveness** | whether he *notices* at all — the oblivious husband is a disposition, not a plot device |

These are independent: a husband can be voyeur and not humiliated, humiliating and not voyeur,
compersive and not voyeur (happy for her, no interest in the details), or jealous and nothing else.

### His knowledge — and hers about his

Four states each, and the *combination* is the story:

| his knowledge | her knowledge of his knowledge | what it is |
|---|---|---|
| **unaware** | — | the classic oblivious husband |
| **suspects** | she doesn't know | he is investigating; she is being careful |
| **knows** | she **doesn't know** he knows | he watches/accepts/arranges in secret — she thinks she's getting away with it |
| **knows** | she **knows** he knows | the open arrangement: sanctioned, shared, or humiliating by agreement |
| **pretends not to know** | she thinks he's clueless | the hidden watcher: he sees everything and gives no sign |
| **pretends not to know** | she knows he's pretending | the game is mutual — the performance *is* the point |

### What the combination produces, per theme

| theme | base knowledge | the variant that changes it |
|---|---|---|
| **Exhibitionism** | he's unaware or inattentive | a **voyeur** husband who watches unseen turns the display into a private show she doesn't know she's giving |
| **Under his nose** | unaware | **pretends not to know** — he sees, gives no sign; or **knows and she doesn't**, which makes the concealment a performance for an audience of one |
| **The Affair** | unaware or suspecting | he **suspects** and investigates: the discovery branch runs from his side |
| **The Fling** | unaware | a voyeur who *lets* her go — encouragement, not ignorance |
| **Awakening** | unaware, or knowingly unable to stop it | compersion can make it tender; jealousy makes it a wound |
| **Stag** | **knows**, she knows he knows | requires compersion + encouragement; voyeurism decides whether he watches or joins |
| **Cuckold** | **knows** | humiliation decides the register; if she **doesn't know he knows**, she humiliates him by accident — a different, crueller scene |
| **Competition** | unaware, or amused | a voyeur husband who enjoys the chase will not intervene; a jealous one will |
| **The Collection** | unaware, or knowing | knowing and ashamed vs knowing and compersive are different marriages |

### The acceptance ladder

Between "he doesn't know" and "he arranges it" there are steps, and the engine should move along them
rather than jump:

```
unaware → suspects → knows (shocked) → knows (tolerates) → knows (accepts) → encourages → arranges
```

Movement is caused by what happens: a near-miss moves him up one; a confrontation moves him several; his
disposition decides how far he can go (a jealous husband stops at "suspects"; a compersive one can reach
"arranges"). This is how a night about a husband discovering an affair becomes a night about a husband
joining one — the same theme, moved by his numbers.

### Facts the engine needs

`noticed`, `evidence-found`, `suspected`, `discovered`, `hides-knows` (exists) · `knows-she-does-not`
(new) · `accepted` (new) · `encouraged`, `facilitated` (exists) · `watched` (new) · `humiliated` (exists).
The coupling — *she knows he knows* — is its own fact pair, so neither side's knowledge is inferred.

---

## 3. The scenarios

**A scenario is rooms + a clock + a cast. Themes are independent of it.**

There are two scenarios today — **The Party** (one night) and **Campground** (many days) — and they are the
same engine with different declarations. The campground is not a different kind of story; it is the same
stories **given more time**.

| span | themes it can produce |
|---|---|
| **One night** (the Party) | a **fling** (first time, resolvable before dawn), **under his nose**, **exhibitionism**, **stag**, **cuckold** — all situational |
| **Many days** (Campground) | the above, **plus** the **affair** (a routine forms), **awakening** (a transformation takes days), **collection** (juggling across days), **competition** (suitors accumulate) |

So a fling cannot *become* an affair inside one night — there is no time. At the campground, night one is a
fling and night nine is an affair, and the engine's job is to notice that the dyad's history changed.

**The Fling and the Affair are the same situation seen from different histories**: no prior intimacy versus
prior intimacy. Neither needs the husband to be away — he is occupied, looking the other way, or not there
yet.

A scenario also declares **what its rooms allow**: the Party can stage a group scene (guests, a hot tub);
the Campground has its own rooms (trailers, bathhouse, beach, fire-pit) and a fourteen-day clock.

---

## 4. The other men

### Profiles (who he is)

| profile | what he adds | themes |
|---|---|---|
| `om.charmer` | easy seduction, the stranger | 1, 4, 8 |
| `om.experienced` | **skill** — makes Awakening possible | 5 |
| `om.coworker` | the alibi, the commute, the after-work drink | 3 |
| `om.old-flame` | history — nostalgia, the body she knew, the road not taken | 3, 5 |
| `om.friend` | the husband's friend — betrayal squared, discovery from inside | 3, 7, 9 |
| `om.dominant` | takes charge — display, exclusion | 1, 7 |
| `om.rival` | the competitor — the other suitor in Competition | 8 |
| `om.vulnerable` | the shy one — the slow burn | 5 |

### The multiple-other model (the structural change)

- **Cast capacity**: `other`, `other2`, `other3` — two, three, more. Each is a principal with his own
  body, skill, dyad to her, and **rivalry dyads to the other men**.
- **Role binding from a pool**: a storylet declares `other`; the engine binds whichever eligible other
  man fits. A group or competition storylet declares `other` *and* `other2`, and both must be present.
- **Competition is not a threesome.** Two men courting her is a pair of one-on-one situations plus
  rivalry beats (one watches, one interrupts, one makes a move while the other is fetching drinks).
  The engine needs the rivals **co-present** without a group act.
- **Rivalry affects selection**: each suitor's interest and probability depends on his own dyad and on
  what the other just did (jealousy, one-upmanship, withdrawal).

---

## 5. The mechanics this model requires

| mechanic | why | state |
|---|---|---|
| **Emergent theme sparks** | theme must follow the cast and change during the night | **built** (1.6.11) — 8 sparks/beat, W×H, empty list works |
| **Wife×husband spark probability** | neither side alone can produce a theme | **built** (1.6.11) |
| **Multiple `other` roles + pool binding** | Competition, Collection | **not built** |
| **Rivalry dyads + rivalry beats** | Competition | **not built** |
| **Group scenes (3+ participants)** | the group *shape* that Stag, Cuckold and Awakening can escalate into | **not built** — contracts/positions are per pair today |
| **Awakening drift** | the self-reinforcing escalation | **not built** — needs permanent stat movement |
| **Awakening's missing dimensions** — `standards` (selectivity), `need.climax`, `need.toGive` | "the stranger becomes acceptable", "she wants to come", "she wants to make him come" are not expressible without them | **not built** |
| **History (prior intimacy in the dyad)** | distinguishes the Fling (first time) from the Affair (continuing) | partial — intimacy facts exist, no per-dyad "before tonight" read |
| **Absence as a mode of the Affair** (`away`) | the double life, not a requirement: at a party the excuse is social | **not built** |
| **The alibi** (`alibi` fact, broken by evidence) | the Affair's cover story | **not built** |
| **Suspicion loop** (his investigation) | The Affair's discovery branch | partial (`suspected`, `hunted`) |
| **Activities as concurrent arenas** (the timetable's first form) | the Party's nine rooms; a venue, not a schedule | **in progress** (step 1) |
| **Span and chapters** (days, multi-night) | the Campground's fourteen days; what lets a fling become an affair | designed, not built |

---

## 6. Mapping from the current pack

| current theme | becomes |
|---|---|
| `exhibitionism` | 1 |
| `public-facade` | 2 |
| `brief-disappearance` | mode of 2 (adjacent space) or of 3 |
| `public-facade-exhibition` | **deleted** — display + concealment in one night is 1 and 2, no combo needed |
| `public-discovery` | **not a theme** — the discovery branch of 2, 3 or 9 |
| `wife-reawakening` | 5 (redefined as transformation) |
| `threesome-exclusion` | **7 Cuckold** — its own theme, not a group mode |
| `stag-vixen` | **6 Stag** |
| — | **new**: 3 The Affair, 4 The Fling, 8 Competition, 9 The Collection |

---

## 7. Open questions

1. **Competition vs Collection** — can a night be both (two suitors, one already a lover)? I assume yes.
2. **Group size ceiling** — two other men and her? Three? Does the husband count in the three?
3. **Awakening ceiling** — she can come back down ("yes to both"), but what brings her down: the affair
   ending, the husband's discovery, or a long enough gap? I'd say the end of the affair plus time.
4. **Does a suitor who loses stay in the cast** — as a rival, a friend, a risk? I assume yes; he remains
   a discovery risk.
5. **The husband's awareness** — is he one state per night, or can it move (oblivious → suspicious →
   knowing) inside a night? I assume it moves, and that is how discovery branches.
