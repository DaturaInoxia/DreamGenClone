# F-004 - Ungrounded references and filler talk (hedge round, window metaphor, the bend)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 2, 9, 10 | Status: stub — investigating

## Prose evidence (quotes, step numbers)

**The hedge round** (reader-feedback addendum, step 4, L026): the operator — reading exactly like a fresh reader —
could not tell what "the hedge round" was at all. The prose invented a ritual nickname ("the hedge thing" / "hedge
round" / "doing the hedge" / "the punch") used across three steps without ever grounding it in one concrete image
(tray, glass, faces after, who pours). By s4 the unexplained nickname is load-bearing for the seduction ("That's a
woman who'd do the hedge… You're a shed-light woman"). Generator rule proposed by the analyzer: "invent the
nickname, but show the ritual once, concretely, before the nickname has to mean anything."

**The window metaphor** (step 9 addendum, L049, corrected): Ken's "like a man who's just walked into a room and
found the window open" — (1) the window was never established as open (s7/s8 say only "grey with moonlight"), (2)
an open window is not a sign of a sex act, (3) Becky's retort ("They're all open") voids it in any reading. The
step's discovery image is ornamental, ungrounded, and collapses under a fresh reader's scrutiny.

**The bend** (step 10 addendum, L056): Priya's road story — "the drop and the water… this is how it goes" — fatal
bend/drop/water conjured by small talk with no world grounding, and Ken *invests* in it ("Go on, then. The bend.
What happens after the bend?") with no marked purpose (avoidance being the only charitable reading — which the
v1.2 no-interpretive-charity rule forbids). Also s10's drive-lore runner (Priya s2 → Dana s4/s5 → Priya s10) is
the session's most reliable background runner — but each beat is ungrounded invention.

Minor instance: s5, issue 3 — "the garden's got that smell it gets" — "evocative but empty; the one vague prop
note in a step whose prop discipline is otherwise exemplary."

Instructive contrast (step 8, issue 4): the fire pit appears — "but properly *introduced as news* by Ken, which
is exactly how the s2 hedge round should have been handled. One right, one wrong; the contrast is instructive."

## Mechanism trace (code + spec citations, probes run)

To trace (per the kickoff's suspected area — render prompt construction + content pack grounding; possibly model
behavior — test with Prompt Tester before blaming the prompt):

- What grounding does the render prompt carry for the scenario's world (premise, setting anchor, location
  descriptions, established facts)? `EstablishedFactDetails` (DramaStepOrchestrator) feeds the observation guard —
  does the SCENE prompt ever receive the session's established fact spans as "what is already true here"?
- Is there any world-facts channel for scenery beyond the recorded location (the road, the bend, the drive) —
  i.e., can the engine ground or forbid invented geography? (S5 world objects again; also §12.3's section list.)
- Whether the nickname problem is a prompt-construction issue (no instruction to ground a coined nickname in one
  concrete image before use), a CONTENT issue (the scenario/style pack could carry such a rule), or model behavior
  (Prompt Tester probe with and without a grounding instruction).
- Check the "style.sultry" style entry and the engine settings for repetition/grounding directives.

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Not yet classified — stub.

## Blast radius (components, callers, spec sections, migrations, tests)

Not yet established — stub.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not yet routed — stub.

## Decision request (what the operator must approve or decide)

None yet — investigation pending.

## Outcome

(filled after the operator decides; forward-only — never delete history)
