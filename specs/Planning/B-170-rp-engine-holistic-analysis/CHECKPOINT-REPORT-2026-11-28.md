# Drama engine — checkpoint report (real nights)

*Written 2026-11-28. This is the C-checkpoint artefact the remediation plan asks for: for each real night, the session
id, the artifacts, and a one-line verdict per criterion — plus the definition-of-done from the handoff, one line each,
with the evidence behind it.*

The suite at the time of writing: `RolePlay.Drama` **2120 / 0**, `harness` **118 / 0**, pack `drama-core@1.6.27`
hash `3ec59aa…`. The tree is uncommitted, as handed over.

---

## 1. The six real nights

The measurements below are reproducible with one command: `powershell -File tools\acceptance-night.ps1` plays a night and prints one line per definition-of-done item, and `-From <night dir>` re-checks a recorded one. Same cast and seed throughout (Becky `wife.uninhibited` + `sexself.exhibitionist`, Ken `husband.oblivious`, the Party's
own Dean). Artifacts under `artifacts/analysis/<night>/run-0/` (`run.json`, `transcript.md`).

| # | night dir | session | status | beats | clock | last storylet | silent | VER-002 | calls |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `night-20261125-032353` | `3a05e13a-21d5-479f-8374-c6d2608cedbe` | Running (cap) | 40 | 645 | `husband.confront` | **2** | 6 | 492 |
| 2 | `night-20261125-035528` | `abe001ae-9dbe-4ef8-affd-dabb99a40000` | **Completed** | 44 | 736 | `closing.arc.affair.unnamed` | **2** | 11 | 624 |
| 3 | `night-20261125-062605` | `c45362d5-4ae7-4351-a869-f1c2bceca8ce` | **Completed** | 44 | 734 | `closing.arc.affair.unnamed` | 0 | 13 | 747 |
| 4 | `night-20261125-072045` | `a5b09094-d103-40b2-97ba-72a2dc94a03b` | **Completed** | 48 | 722 | `closing.arc.affair.unnamed` | 0 | 3 | 558 |
| 5 | `night-20261125-082416` | `11b1053a-dec8-4f28-a393-b8b1a3071dee` | **Completed** | 43 | 728 | `closing.arc.affair.unnamed` | 0 | **0** | 677 |
| 6 | `night-20261125-105609` (3-beat smoke) | `4500d1c8-3073-486b-8079-a46ea7d2f9d5` | Running (cap) | 3 | 49 | `wife.keep-distance` | 0 | 0 | 29 |
| 7 | `night-20261125-113147` | `130e4204-45ab-47d1-af83-3e9cf6ece18a` | **Completed** | 43 | 725 | `closing.arc.affair.unnamed` | 0 | **0** | 725 |

(Night 1 was stopped by the 40-beat cap that has since been raised to 60; `night-20261125-032346` is a creation failure
kept only as the record of `--other-character` rejecting a character-definition id.)

**G2 gates:** `g2-2` (completion), `g2-4` (boundaries/leaks), `g2-5` (replay hash) and `g2-9` (genesis) pass on every
completed night. `g2-3` (outcomes) requires both a landing and a resisted crossing; it passes where the night had both
(nights 2 and 4) and reports `6 landing(s); 0 resisted` / `4 landing(s); 0 resisted` where the night never resisted —
a measurement of that night, not a failure of the engine.

---

**Night 7 is the first on the director-and-instrument fixes of rounds 18–22** (the repeat window, the contract-aware scripted
client, the id-as-words place alias). It is the best night this programme has produced: the loop is gone
(`husband.confront` 3× with gaps of 16 and 11 beats, down from 5×; 34 distinct storylets in 43 beats, up from ~24), the
ladder climbed to **rung 3a** for the first time, a real Finish beat played, and it passed every machine item with
**0 silent beats and 0 `DRAMA-VER-002`**.

The **human read** of night 5 (round 21) is in `DRAMA-BACKLOG.md` under "THE HUMAN READ", with the quotes it rests on. Its
verdict: the story holds together across boundaries and the prose is good; the *loop* is what weakened it, and the loop is
now bounded. Night 7 is not yet read by a human.
## 2. Definition of done (handoff §7), one line per item

1. **Every beat renders prose (no silent beats).** **PASS** from night 3 onward: nights 4 and 5 have **0** silent
   beats, and night 5 has **no `TimeSkip` beat at all** (kinds: Opening 1, Moment 42, Closing 1). Nights 1 and 2 carried
   two each (steps 33/39 and 34/43), which is what D-036/D-042 fixed.
2. **The husband is bound and can act (watching, deciding, interrupting, leaving).** **PASS with a caveat**: he is staged
   in 19–20 of 40–44 beats and acts (`husband.confront` at night 1 step 38; `husband.encourage`, `stag.*`, `watch.*`
   fire). The caveat is `DramaCastIsolated`: 12–16 beats per night still leave him alone in a room, so *bound* is not yet
   *in the scene*. Quote from night 5's closing beat: *"Ken and Becky stood in the kitchen with Dean…"*.
3. **The betrayal gradient and the rung match what the page describes.** **PASS (unit + orchestrator)**; the real-night
   evidence is consistent rather than exhaustive: night 1's records are `gravity=10, band=contact` throughout, matching a
   night that reached rung 1d, and **no record regressed inside a scene**. The staged-act reader (D-046) and the scene
   floor (D-051) are proved at unit level.
4. **A scene closes only when it is resolved, and the next beat opens from that state.** **PARTIAL**: the close and the
   scene are both observed now (`DRAMA-STG-021` fired 3 times in night 5, all genuine relocations), but the close's FACTS
   are still not extracted, and `D-045`'s "closes only when resolved" is unbuilt.
5. **Finishes and the night's end are recorded — the night reaches breakfast and stops there.** **PASS**: nights 2–5 all
   end `Completed` at the 720-minute horizon with a `Closing` beat in the breakfast window (clock 722–736), e.g. night 2
   step 44 `closing.arc.affair.unnamed` at 07:16 in the **kitchen** with the `breakfast` arena live. Two `finish` facts
   were recorded in night 1, so the finish system works when a finish beat plays.
6. **No hard must-not violation is ever published.** **PASS on the last night (0), 3 on the night before, 13 before the
   matcher and corroboration fixes.** Boundary-class violations are hard already (they fail the step); the remaining
   soft-clause population is what D-040's withhold/replan would act on.
7. **The prose reads as one continuous story across every scene boundary.** **NOT MEASURED.** Nothing in this programme
   has read a transcript end to end since the audit; the mechanical seams are now named rather than silent, which is the
   precondition, not the proof.

---

## 3. What this report does NOT evidence

- **No browser read.** `C5`'s "one browser read" has never been done; every claim here is harness or unit level.
- **C1's three scripted nights** (state matches page, read by a human) were not run as specified; the D-001/D-046/D-051
  proofs stand in their place.
- **D-040's replan** is unbuilt; the last night had nothing for it to act on.
- The **prose-quality items** (D-007 word bands, D-017/D-023, D-030's display contracts, D-033's opening repetition) are
  untouched or only partially addressed.

---

## 4. The one thing this programme learned about its own instruments

Three times a measurement failed on the **scripted fixture** rather than the engine (the `publicfacade.*` sweeps in
rounds 1 and 6, `display.pretends` in round 16). Each time the cause was the same: the scripted completion client answers
every render with one fixed 250-word string and no covert segment, so any act with a 600–1280 band and a covert action
can never pass a sweep. **Making the client contract-aware — render to the requested band, emit exactly the planned
covert action ids — is the next piece of work, and it would unblock D-032 and retire this whole class of false failure.**
It needs the scene word band printed in the scene prompt, which it currently is not.

---

## 5. The two decisions this programme cannot make for itself (2026-11-28)

Everything else in the P0 map is built and evidenced. These two are trade-offs, not engineering puzzles, and the handoff's own
rule is "ask when a task leaves something undecided; do not guess".

**A. The close's facts (D-034/D-045).** The close renders after the repair loop, so the extractor that judged the scene can
never see it. Making the close join that extraction costs **one extra extraction call per beat** (+43 a night, +6%) and needs
one more scripted response in ~39 fixtures. It was implemented, measured and reverted in round 24. The alternative — the
plan's own second option — is to forbid the close from escalating, which no check in this programme can verify.

**B. Hard must-nots (D-040).** The plan says a hard clause (boundary, no-climax, "she must not know") is *never published*,
and that the hard/soft split "is content, not code". The engine has no `NoClimax`/`Knowledge` verification class and must-not
clauses are plain strings, so honouring it means a schema change across 661 pack entries plus the converter. Today a
non-boundary must-not publishes with a deviation; three consecutive real nights produced **none**, so the seam has had no
population to act on.