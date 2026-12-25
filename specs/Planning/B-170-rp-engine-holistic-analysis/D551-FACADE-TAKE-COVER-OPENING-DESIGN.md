# D-551 — the facade take-cover opening is a wife/other move like a flirt: design brief

**Status:** OPEN DESIGN DIRECTION — no implementation; flow questions pending operator confirmation. Backlog **D-551**.
D-545 acceptance remains owed; D-549 (old Open/0 vs Public+Covered) remains open; D-546 is parked (D-548) and not part
of this.

**Operator direction (near-verbatim).** "D-545 covered-facade cover location Still not exercised; acceptance owed
because this fix or change prevented them from happening, so now the issue is why do facade encounter not start, the
facde.take-cover should be a move by wife or other man almost like the flirt, it is the opening, the other actor can
then follow."

**What the data says.** The D-545 contract-placement fix did **not** block facade starts: the first facade encounter at
session `21984a4b` step 5 started with `actKind facade`, the hidden frame and the long-couch `FacadeCoverClause` (the
page was behind the couch, no watch frame). The second encounter at steps 25-26 did not start as a covered facade
because its **plan was the old `Open/0`** while its frame was `policy.public.covered.brief` (D-549); the D-545 clause
was not in that plan. So the missing piece is not the D-545 clause itself: it is the **take-cover opening move**.

**The current take-cover beats are not openings.**

- `frame.cover.take` ("Take cover") is a **world/frame** beat; preconditions require an open encounter
  (`count(scene-open) > count(scene-close)`) and concealment <= 33. It cannot start a facade.
- `cover.pair.take` ("Get out of sight together") is **wife-initiated** but requires `exists(fact('intimacy-step',
  {a: wife, b: other}))`; it is post-first-act and tagged `content:route`/`agenda:conceal`.
- There is no pre-encounter, wife-or-other-initiated "take cover" move analogous to `wife.flirt`/`om.flirt` (which need
  only `present`/`together`). [content: `content/drama/Storylet/frame.cover.take.md`,
  `content/drama/Storylet/cover.pair.take.md`, `content/drama/Storylet/wife.flirt.md`, `om.flirt.md`]

**Design questions (need the operator's confirmation before coding).**

1. **Encounter opening.** Does the take-cover move **itself open** the facade encounter (scene-open at the take-cover,
   the follow/act after), or is it a **pre-encounter** opening move like the flirt with the **following act** opening
   the encounter? The operator's "it is the opening, the other actor can then follow" can be read either way; confirm.
2. **The follow.** Is the other actor's "follow" a separate follow beat (`om.follow-her`/`wife.follow-him`-style) or the
   other actor's act? Does the follow open the encounter if the take-cover did not?
3. **Cover kind/zone.** Does the take-cover establish the **room cover/zone** (the long couch, the bar) or a generic
   cover (`table` like the existing beats)? How do D-521's auto-cover and D-545's contract placement interact — replace,
   become fallback, or coexist? The D-545 case wants the pair at the authored cover; a pre-encounter take-cover should
   not create a second, contradictory cover.
4. **Initiators.** Mirrored wife/other content (like `wife.flirt`/`om.flirt`) or one storylet with either initiator? The
   operator said "a move by wife or other man"; either may initiate, and the other can follow.
5. **Naming/IDs.** New `facade.take-cover` (and perhaps `facade.take-cover.other`/follow mirrors), or convert the
   existing `cover.pair.take`/`frame.cover.take`? The existing beats may still be needed post-open; do not silently
   repurpose them.
6. **Old Open.** D-549 is still open: the v2 second encounter used old `Open/0` despite a Public+Covered frame. The new
   take-cover opening must not simply coexist with the old Open path; confirm whether the take-cover should make the
   following act a covered facade and whether old Open is removed from v2.

**Proposed default (pending confirmation).** Mirrored pre-encounter `facade.take-cover` moves by wife or other, like the
flirts, that establish the room cover; the other actor can follow with the act (or a follow beat), and the encounter
opens at the following true act. Keep D-521 auto-cover as fallback if no take-cover was played; keep D-545 placement
for the act; retire old Open from the v2 path (D-549). No universal pre-encounter gate; D-441/D-442 remain closed;
D-447 accepted-advance remains the rule.

**Acceptance (once designed).** A new session: wife or other takes cover like a flirt; the other follows; the following
act is a **facade** at the authored cover (not old Open), the page is hidden/covered (or exhibitionism, if the policy is
Public+Exposed), and D-545 can finally be observed. D-546 is parked and not judged.

## Operator answers (2026-12-24; recorded, no implementation)

**Operator (verbatim).** "take-cover should preceed it i think, and yes it places the pair at the covered zone, or one
goes to zone it is the offer with a gaze, or a 'come over here I want to show you something', 'lets grab a drink', eg
lets get cover"

**Ruled direction.** (1) The take-cover **precedes the encounter** — it is the pre-encounter offer; the following act
opens the encounter. (2) It **places the pair at the covered zone** (the authored room cover). (3) One may go to the
zone to make the offer — a look, or a line such as "come over here, I want to show you something", "let's grab a
drink", "let's get cover" — and the other follows.

**Still open (design):** whether one or both move to the cover; how the cover fact/zone is chosen and how D-521
auto-cover and D-545 placement interact; wife/other mirrors and naming; the thread class; whether old Open is retired
from the v2 path (D-549). The D-545 placement clause is the existing contract place that must apply to the new
take-cover/offer beat. No code/content change yet; D-546 parked; D-545 acceptance still owed.
