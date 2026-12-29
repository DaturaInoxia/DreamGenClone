# D-532 sweep — full storylet scan and the issues identified (2026-12-28)

> The complete scan of all 510 storylets (`content/drama/Storylet/*.md`), three parallel audits, one per defect
> class. Nothing from this scan is applied: the Class B + C engine edits were applied then reverted (see
> [D532-SWEEP-ENGINE-EDITS.md](D532-SWEEP-ENGINE-EDITS.md)); the Class A storylet rewords were never applied.
> Scope decision (recommended, adopted after the operator cancelled the scope question): Class A all 26 clauses,
> Class B both gaps, Class C act-like pair beats only.

## Class A — private interiority sitting in the scene must-include (26 clauses / 24 files)

Same shape as the fixed `finishresolve.return` defect: a clause directs a character's private interiority in the
shared scene must-include, where the scene has no private channel — and on multi-role beats the other rendering
position inherits it. None carry the drop-prefix (`Her private thought` / `The duality is the beat`), so all survive
into the scene prompt.

| File | Clause (abridged) | Roles |
|---|---|---|
| `husband.interrupt-unaware` | "His private thoughts are about the party, the ice and being pleased to have found her - never about her state." | husband#0, wife#1 |
| `conceal.watcher.return` | "He knows exactly what he watched… His private recalls that encounter and its finish while his visible behavior becomes the ordinary man…" | husband#0 |
| `facilitate.give-the-room.eager` | "What he feels is not the loss of the room; it is the thought of the two of them in it." | husband#0 |
| `frame.camera.found.glad` | "The register is glad: … what he feels is compersion … and the arousal he is not going to explain to himself yet." | husband#0 |
| `frame.camera.found.humiliated` | "The register is humiliated: … it is a wound … He has what he wanted; it is worse than not having it." | husband#0 |
| `discovery.someone-notices.wounded` | "The register is wounded: what he feels is the marriage, not the mystery…" | husband#0, wife#1 |
| `frame.near.miss.shaken` | "The register is shaken: … what she feels is how close they came to being seen." | wife#0, other#1 |
| `frame.cover.fail.mortified` | "The register is mortified: … her first thought is what she looks like…" | wife#0, other#1 |
| `reawaken.first-admission` | "…the room does not hear it; nothing follows it but her own knowledge that she said it." | wife#0, other#1 |
| `wife.invites` | "…she knows what he is going to do about it and wants him to do it." + "…no deniability in her own mind, only in the room's." | wife#0, other#1 |
| `display.kneel.daring` | "She knows he is looking, she wants him to, and she does not once pretend it was the way she knelt." | wife#0, other#1 |
| `collect.favourite` | "She gives one man more than the other, and she knows it… Show the preference as hers…" | wife#0, other#1 |
| `collect.*` / `group.gathers-them.*` (13 files: collect.favourite, collect.keeps-them-apart{,.guilty,.practised}, collect.near-meet, collect.one-finds-out, collect.plays-them{,.cruel,.playful}, collect.sees-one-then-the-other, group.gathers-them{,.hesitant,.hungry}) | "She tells herself it is not really cheating… Show the thought forming in her own words - the comparison she makes, the line she says they did not cross - not as a narration of her excuse but as her actually thinking it." | wife#0, other#1 (+other2#2 on the group rows) |
| `compete.compare{,.ashamed,.confident}` | "She is with ONE of them and thinking about both: she compares what this man is like with what the other is like, out loud or in her own head." (+ ashamed/confident variants) | wife#0, other#1 |
| `after.justifies` | "She justifies it to herself, and the page shows the reason again: why she did it, in her own voice, as her thought and not as a speech…" | wife#0 |
| `after.justifies.only-a-handjob` | "She tells herself it does not count, and the page shows the argument in her own voice…" | wife#0 |
| `wife.realizes` | "The realization is hers alone… Let the thought arise from those readings…" | wife#0 |
| `wife.guilty` | "She is alone with what she has done: the pleasure still in her body and the shame arriving behind it, in her own voice and her own words." | wife#0 |
| `finishresolve.body.leave` | "…she feels it cool and dry on her skin and does not wipe it, and the page names where it is and what leaving it means to her." | wife#0, other#1 |
| `finishresolve.pussy.hold` | "…the page names what is inside her and that she is keeping it, and what that means to her." | wife#0, other#1 |
| `finishresolve.ground.leave` | "She looks at it: the mess he left, what it means to see it there, and she leaves it where it landed…" | wife#0, other#1 |
| `conceal.watcher.take.reluctant` | "He watches, and the watching costs him something. He is unseen and he is ashamed of being unseen." | husband#0, wife#1, other#2 |
| `stag.watches` | "Show what it does to him to watch her have this and be glad of it, and show that she knows he is there and is not ashamed." | husband#0, wife#1, other#2 |
| `group.gathers-them.hesitant` | "…the page shows the pause on the stairs and the thing she tells herself before she opens it." | wife#0, other#1, other2#2 |
| `group.gathers-them.hungry` | "…she fetches the second man because she wants the new one in the room… and she does not pretend otherwise to herself." | wife#0, other#1, other2#2 |

Borderline, judged NOT the defect (interiority carried by shown behavior or drop-prefixed): `world.movement.wife-husband-probe` (drop-prefixed), `finishresolve.return` / `brief.return-composed` (must-not only), `conceal.watcher.follow.ashamed`, `husband.covers`, `husband.listens`, `wife.performs-for-him`, `humiliate.watch-not-touch`, `wife.declines`, `awaken.offers-to-give`, `brief.hide-mark.ashamed`, `publicfacade.knows-she-does-not`.

## Class B — cross-family staging without a transition (2 engine gaps)

- **Facial landings** (On Face / Facial Open Mouth / Facial Eyes Closed) from an open oral or penetrative act: `FinishWithdrawalClause` explicitly excludes facials ("not inside **(a Facial)**") and the mouth clause is mouth-only, so nothing tells the writer how the open act becomes the face. Only the storylet's own authored clause in `finish.him.md` covers it.
- **On Hand from open manual 3b** (`act.manual.her`, his hand between her legs): the hand-finish clause asserts "her hand is already on him," which 3b contradicts, with no transition for her hand reaching him.

Everything else in the move×act matrix is covered: mouth landings by `MouthLandingTransitionClause`, body/ground/pull-out by `FinishWithdrawalClause`, Creampie same-configuration (D-413 inherits staging), On Hand from 3a/3c same-configuration; the unreachable pairs (open oral + Creampie/In Ass; In Ass; On Feet) are gated by the move's `Acts:` list.

## Class C — dropped watcher position (156 unbound beats; the act-like subset is the真 gap)

The watcher position is appended only for rung-carrying act beats, finish/resolve beats, and `display:witness` rows.
The genuinely-same-defect set is the act-like unbound no-rung beats where the husband watches an intimate moment and
should be excluded:

- `act.gaze*` / `act.hand-brush*` (16) — the flirt family with no rung code.
- Pair-interaction families where he watches the wife move on the other man: `wife.*` (18), `om.*` (17), `collect.*` (10), `compete.*` (10), `rival.*` (9), `frame.*` (9), `cover.pair.*` (2), `brief.slip-away*` (3), `display.multi-viewer` (1), `reawaken.*` (3), `awaken.*` (9), `after.justifies*` (2), `fling.*` (2), `group.invite-join/leave-early` (2).

NOT the same defect (he is a party guest, not a watching bystander of an act): the world/ambient/campground/bg rows (≈31).

Covered families (not gaps): husband-bound rows (`husband.*`, `affair.*`, `claim`, `closing`, `cuckold`, `discovery`, `facade`, `facilitate`, `humiliate`, `publicfacade`, `stag`, `watch`, and the bound rows inside after/bg/brief/fling/frame/group/om/wife/world); unbound-but-rung rows (all 150 rung-carrying `act.*`, `affair.meets-again`, `fling.first-time`); unbound-but-finish rows (`finish.her`, `finish.him`, all 13 `finishresolve.*`); unbound-but-`display:witness` rows (16); `conceal.*` (bound, WatcherPov path).

Boundary note (different class, not fixed here): bound-but-not-rendered (`husband~`) rows bind him (stance
Participates, `WatcherAgentId` null) and the role loop skips `!Renders`, so he gets no position — bound-role-without-
position, not the unbound-watcher gap.

## Proposed fix (not applied)

- **B:** add the two missing transitions (facial-from-open-act; On Hand from 3b) in `ContractBuilder` — same mechanism as the mouth clause. (Applied then reverted; see the engine-edits doc.)
- **C:** extend the watcher fallback from `IsFinishOrResolveBeat` to the act-like unbound no-rung beats, leaving world/ambient alone. (Applied then reverted.)
- **A:** reword each flagged clause so the scene carries only the public surface and the interiority is left to the character's private channel (the storylet contract has no private field, so this is a content reword, not a move). (Never applied.)