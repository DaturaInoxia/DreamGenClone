# THE SECOND OTHER MAN — what he is for

**Design discussion, 2026-12-04. No code, no content, no ruling taken here.** This note re-plans the second other man
(`other2`) against the operator's stated intention. The model fork is §3, the options for the beat that prompted it are
§4, and the decisions that need a ruling are DQ-A..DQ-F in §7. Until those are ruled, nothing changes.

## 1. The operator's intention (verbatim)

> "Many Other Man - But 'another other man' is not free. The display.* family currently binds only the one other role. A
> second man (other2) is supported by the competition/rivalry family, not by the display acts. So today a second man is not
> a display target at all; making 'she can do it for the other other man' true would require extending the display family
> to other2 - This needs to be re planned and thought through more, my overall intention is that multiple other man do not
> nessacarrily behave any differently from when there is only 1, it may open up new oppurtinuties but limited to
> competition/rivalry family, this is a design and planning discussion not a request for change yet"

Two claims must be kept apart, because they have different answers:

1. **The behaviour model** — is `other2` a different *kind* of character, or the same kind as `other`? The intention:
   *not necessarily different*.
2. **The opportunity model** — what does his presence legitimately add? The intention: *competition/rivalry only*.

The display question sits on both. A display for the second man is either "the same behaviour, another man" (allowed by
1), or "a new opportunity" (limited by 2). The answer to 1 decides which it is.

## 2. What is true today (evidence, not the page)

### 2.1 The cast model is symmetric; the content is not

- `DramaRoles` makes `other`, `other2`, … one **pool** of cast roles (`DramaRoles.cs:6–21, 48–77`). The **binder** assigns
  the Nth other-man character in cast order to the Nth slot, and only that man (`RoleBinder.cs:36–47, 112–143`); with one
  other man, `other2` is **unbound**, so an `other2` beat is ineligible rather than an error (`RoleBinder.cs:117–122`).
- The Party casts **Dean and Sam**, both with role `other`, Dean first
  (`content/drama/ScenarioSetup/a3f6e87d-a6b0-4161-9888-efec7db35039.md`, cast order). So today `other` = Dean and
  `other2` = Sam, always, by construction.
- The pack's families (roles read from `content/drama/Storylet`, 2026-12-04):

  | role set | families |
  |---|---|
  | **one other man** — rows bind `wife`, `other` (+ `husband`) | `act.*`, `finish.*`, `display.*`, `om.*`, `fling.*`, `affair.*`, `stag.*`, `facilitate.*`, `conceal.*`, `cover.*`, `watch.*`, `frame.*`, `facade.*`, `publicfacade.*`, `discovery.*`, `humiliate.*`, `closing.*`, `after.*`, `theme.*` (except competition/collection), most `world.*`, `wife.*` |
  | **`other2` bound** | `compete.*`, `rival.*`, `collect.*`, `group.*`, `theme.competition.*`, `theme.collection.*` |

  **The second man exists only in the two-man families.** Every row in the left column that binds an other man binds
  `other` — never `other2` — so every night between one man and the wife is the first cast-order man's.

### 2.2 The display family specifically

- 19 rows, all generated from one spec table (`DisplayStoryletConverter.cs:194–408`), all with roles **wife, other,
  husband** (`:465–472`).
- Each writes `displayed {a: wife, b: other, what, deniability, aim}` on the **Private** channel (`:592–599`): the wife and
  the bound other man perceive it, the husband present in the room does not (`:8–19, 426–456`).
- The preconditions require `present(wife) and present(other) and together(wife, other) and present(husband)`
  (`:518–576`); the chain is per **pair** (`b: other`), so each man's reveal history is his own.
- **Consequence, two men cast:** every display binds Dean. If Dean is not in her room — or not in the scene at all — no
  display is eligible, *even when Sam is the man with her*. Sam can never be the display target, and the display chain is
  Dean's.

### 2.3 The competition family is one suitor plus one rival, not two peers

This is the deeper finding, and it is why "extend display" is not a display fix:

- `compete.courted` is initiated by `other` and binds `other` + `wife` only: **the first man courts**; the second man has
  no courtship entry (`content/drama/Storylet/compete.courted.md`).
- `compete.chooses` records `chose {a: wife, b: other, unchosen: other2}`: **the choice can only land on `other`**
  (`compete.chooses.md`). The unchosen man is `other2` by construction.
- `rival.*` is the second man's acting family, initiated by `other2` (`rival.one-ups.md`, `rival.status.md`).
- So the designed story is *"one suitor + one rival"*: the second man competes, loses or withdraws, and never becomes the
  man she is with. Even the family that "supports other2" is **slot-asymmetric**.

### 2.4 Why a display row for `other2` alone is a cul-de-sac

- `act.*` (all 120 rows) and `finish.*` bind `other` only; `om.pursue` binds `other` only (`content/drama/Storylet/`
  inventory above; `act.show.him.md` is the reciprocal display and binds `other`).
- A display aimed at Sam would raise Sam's arousal and write Sam's `displayed` fact — and then **no act, finish, or
  pursuit can follow**, because they all bind Dean. The display would be a page beat with no exit.
- This is the answer to "is extending the display family the requirement?" — **no; the display family is the tip of the
  single-man layer.** Making Sam a display target only makes sense if the layer behind the display can also be his.

## 3. The fork: what is the second man for?

| | **M1 — the rival** (formalize today) | **M2 — the peers** (the stated intention) |
|---|---|---|
| **claims** | the first other man is the lover; the second is the rival; the single-man families are the lover's | either man can be the lover; a single-man family binds the man the beat is about; competition/rivalry is the only both-men layer |
| **the nights it produces** | two men court; she chooses the lover; the rival loses or withdraws; she cannot choose the rival and then be with him | she can choose either man and the night follows; either man can be the display target, the pursuer, the man in the act; both-men scenes are competition, not a threesome |
| **cost** | smallest: formalize the current model, author the desired display as competition content (§4 D), no engine change | the whole single-man layer must accept the chosen man — acts, finishes, `om.*`, `fling.*`, the frames, `stag.*` — either pool-aware or duplicated; the choice must be able to land on either man |
| **fits the operator's words** | fits "limited to competition/rivalry" literally, but makes the second man structurally second-class | fits "do not necessarily behave any differently", and keeps the *new* content in competition/rivalry |

**A variant of M2 (M2b, "the night's man"):** bind the single-man layer once per night/arc to the man the night is about,
so a night belongs to one man and the other is the rival. It is less per-beat churn than M2, but it still needs the whole
layer to accept either man, and it cannot express a mid-night switch (which is a competition outcome).

**The one thing the fork is not:** a new "second man" behaviour family. The operator ruled that out, and it would
re-create the problem in a different place.

## 4. Options for the beat that prompted this ("she can do it for the other other man")

| option | mechanism | engine | content | what the player sees | verdict |
|---|---|---|---|---|---|
| **A — formalize M1** | no change; document the second man as the rival | none | one new competition beat (§4 D) | the second man competes; a display for him is a competition move, not an encounter | coherent, cheapest; accepts the second-class role |
| **B — duplicate the display family for `other2`** | the converter emits per-slot variants of all 19 rows | none | ~2× display rows, per-man chain facts | she can display for Sam — but no act, finish, or pursuit follows (they bind Dean) | **dead end as a final state**; a demo only |
| **C — pool-aware single-man binding** | for a beat with exactly one pool slot, bind the man the beat is about (the scene's pair / the man with her), not cast-order slot 1; beats with both slots keep slot order | `RoleBinder` + the scene context must agree; no silent fallback | one row per beat; add "one suitor in the room" gates | the *same* beats, with either man; the night can follow the choice | the principled M2; a program, not a display patch |
| **D — a competition display beat** | a new `compete.*` row: she displays for the rival, both men bound, the rival is the audience, the chosen man watches or is elsewhere | none | one beat + its gate/effects/fact | the desired "she does it for the other other man" as a competition move | **best fit for M1**, and the only option that keeps the new content in competition/rivalry by construction |
| **E — C piloted on display + the shortest act path** | do C for display, `act.show.him` and the act/finish path, so the display is not a cul-de-sac | C | display + the 2x/2c acts + finishes for the bound man | a teaser that can become an encounter with Sam | a real M2 slice, larger than display; the honest first step if M2 is ruled |

## 5. Recommendation

- **If the second man may be the lover** (the likely reading of "not necessarily different"): rule **M2 with C**, phased —
  display + `act.show.him` + the shortest act/finish path first, then the rest of the single-man layer one family per step,
  each with its own test and night. Keep every *new* both-men beat in competition/rivalry. The display for Sam is then not
  a new opportunity; it is the same family, another man, which is exactly the stated intention.
- **If the second man is meant to stay a rival** (the current story): rule **M1 with D** — author the desired display as a
  competition beat and document the display family as the lover's. This is the cheap, coherent answer to the immediate
  question, and it will not scale to "any display for any man", by design.
- **Do not do B**, except as a throwaway demo. It puts cast size into the content, doubles the chains, and produces a
  display with no exit.

**The conceptual unlock:** "multiple other men do not behave differently" and "new opportunities limited to
competition/rivalry" are compatible. The display for the second man is **not** a new opportunity — it is the same
opportunity, bound to a different man. The *new* opportunity is the both-men layer: comparing, competing, choosing,
watching. That is the line to hold.

## 6. State questions that survive either model

1. **The display chain: per man or per night?** Today it is per pair (`b: other`), so each man's first reveal is his own.
   Per-pair is the existing semantics and probably right ("deniability is with the audience"); per-night would say "she
   has already shown herself tonight, whoever is looking". *Recommendation: keep per-pair; it is a fact change, not a
   default.*
2. **Both other men in the room during a single-man family?** If yes, the second man is an uncredited witness and the
   contract's "the other man" becomes ambiguous. *Recommendation: single-man families require exactly one other man
   present; the second man elsewhere. Two men in the room is competition's scene.*
3. **The husband's blindness** is unchanged: the `displayed` fact names the bound man and is Private to wife + him, so
   the husband perceives nothing either way (`DisplayStoryletConverter.cs:8–19`).
4. **Primacy.** Under M1 the first cast-order man is the lover by construction; under M2 there is no primary. If the
   product wants a "primary suitor" (the husband's friend, the couple's chosen bull), it must be **declared**, not
   inferred from cast order.

## 7. Decision queue (operator — outcome language, not implementation)

- **DQ-A — What is the second other man?** (a) a rival: the first man is her lover, the second competes and never becomes
  the lover (M1); (b) a peer: either man can be her lover, and competition is the only both-men layer (M2); (c) a peer for
  one night at a time (M2b). *Recommendation: (b) if "not necessarily different" is the goal; (a) if the cheap, coherent
  rival story is enough.*
- **DQ-B — If peer, how does a single-man beat pick its man?** (a) pool-aware binding — one content row, the beat binds
  the man it is about; (b) per-slot content rows (duplication); (c) both, as a pilot. *Recommendation: (a), piloted;
  never (b) as the final model.*
- **DQ-C — Is the display chain per man or per night?** (a) per man (today); (b) per wife-night. *Recommendation: (a).*
- **DQ-D — May a display happen with both other men in the room?** (a) no — one suitor at a time, two men is competition;
  (b) yes, the second is a witness; (c) yes, she displays to both (new group exposure content). *Recommendation: (a).*
- **DQ-E — Must "the rival wins" be a supported outcome?** Today `compete.chooses` can only land on `other`, so the
  second man cannot be chosen. Under M1 that is by design; under M2 the winner must be able to become the lover. If M2 is
  ruled, "Sam wins and the night follows" is the acceptance test. *Recommendation: yes under M2, no under M1.*
- **DQ-F — Are `collect.*` and `group.*` in scope?** They already bind `other2` and are multiplicity-only (collection,
  threesome). The stated limit is "competition/rivalry". Do they stay as existing exceptions, or are they out of scope
  for now? *Recommendation: keep them as they are (they exist and are tested); add no new ones until the model is ruled.*

## 8. If ruled: the shape of the work (sketch, not a commitment)

**M2/C slice** — one engine rule, then content, then a night:

1. **The binding rule.** For a beat with exactly one pool slot, bind the man the beat is about — the scene's pair (the
   open-scene man, else the man in her room, else ordinal order — the rule already exists at
   `StoryletSelector.cs:162–187`). Beats that declare both slots keep cast-order slot order. A scene whose pair and
   binding disagree fails loudly; no "first available man" fallback (the 2026-11-24 operator correction stands).
2. **The one-suitor gate.** The single-man families require exactly one other man present/with her; two men in the room
   belongs to competition (DQ-D (a)).
3. **The pilot.** Display + `act.show.him` + the shortest act/finish path for the bound man, so the display has an exit;
   the competition choice must be able to land on either man.
4. **Tests.** A two-man night where she displays for Sam and the next act binds Sam; a one-man night unchanged; a
   both-men night refuses the single-man family; the divergence instrument flips Sam's preset and the display/pursuit
   sequence moves.
5. **The acceptance is a night**, not a test (the repo's rule). Then migrate the remaining single-man families one at a
   time, each with its own test and night.

**M1/D slice** — smaller: one `compete.*` beat with both men bound, writing the display fact for the rival (or its own
fact), reading the competition theme; a test and a night. No engine change.

## 9. Non-goals

- No new behaviour species for the second man (no `other2`-only mechanics).
- No new dimensions, no new channels, no per-slot duplication as the final model.
- No change to the husband's blindness machinery, and no silent first-man fallback.
- No change before the rulings in §7; no backlog renumbering.
