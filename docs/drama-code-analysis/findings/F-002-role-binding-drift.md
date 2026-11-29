# F-002 - Role-binding drift: Dean carries host markers against an established host (Graham)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 4, 5 (unresolved since) | Status: stub — investigating

## Prose evidence (quotes, step numbers)

Step 4 notes, issue 1 (MAJOR): **"Dean claims to own the house."** — "It's my house and I'm a poor host if I'm not
in the punch." The host is Graham — established three times: "Graham's got the grill going" (s2), "something Graham
made in the kitchen" (s2), "Graham's doing a round of the hedge thing" (s3) — and Graham is in this very step
("Graham's voice came back from the far couch"). Dean also gets host-markers throughout: "I've had a hand in most
of the evening", "you'll have breakfast with us in the morning", "I've got a room upstairs and I'll be sleeping in
the hedge." In s2 Dean was a guest ("I'm no good at parties. I'm always at the door thinking about the drive").

Step 4 notes, issue 2: **the hedge round changes hands mid-step** — s3/s4's round belongs to Graham ("Graham's
doing a round of the hedge thing… There she is, the brave one"), then Dean says "I was out in the hedge round and
you weren't in it"; the conflation is never resolved on the page.

Step 5 notes, issue 2: **"The host contradiction compounds. Dean 'did the round' (s5) — but the hedge round was
Graham's in s3, and Graham's voice ran the 'brave one' welcome in s4."**

Rolling ledger: T10 (s4, open): "who owns the house — unresolved; s5 compounds it (Dean 'did the round' —
Graham's round)."

ARC CHECKPOINT 1, ranked systemic finding 2: "Role-binding drift — Dean has host markers against an established
host (Graham) — unresolved since s4."

## Mechanism trace (code + spec citations, probes run)

To trace (per the kickoff's suspected area — cast/role binding in setup resolution, storylet role assignment,
render prompt construction):

- Where does the render learn Dean's relation to the house? Candidate sources: the ScenarioSetup cast/preamble
  (`DramaCastVoyeurResolver`, the prologue's "Who they are" block, the PRESENT section's role labels), the
  storylet's role slots, and the affected agents' ActorViews. Role binding itself was verified clean for the
  other-man slot in harness night `c584d07b` (DRAMA-BACKLOG D-057 closed: "`other` is Dean in every beat that
  binds it") — so the likely defect is NOT agent-id substitution but **content**: what the cast sheet and storylet
  contracts SAY about Dean and Graham (a background host) reaching the render, and whether any fact type can
  contradict an invented host claim.
- Probes to run: dump the s4/s5 render prompts' cast/preamble sections and search for host markers; inspect the
  scenario setup's cast entries for Dean and Graham (roles, descriptions, stated facts); check whether any
  committed fact or belief could carry "ownership of the house" (fact-type list P11 in F-001 suggests none);
  check `om.*` storylet contracts for host-flavored clauses.

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Not yet classified — stub.

## Blast radius (components, callers, spec sections, migrations, tests)

Not yet established — stub.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not yet routed — stub.

## Decision request (what the operator must approve or decide)

None yet — investigation pending after F-001's route decision.

## Outcome

(filled after the operator decides; forward-only — never delete history)
