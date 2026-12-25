# D-552 — operator observations: pre-encounter pacing, flirts/displays, and beat budget

**Status:** NOTES ONLY — open operator observations; **no implementation, no code/content/pack change** in this pass.
Backlog **D-552**. Related: D-551 (facade take-cover opening), D-549 (old Open/0 vs Public+Covered), D-545
(acceptance owed), D-550 (catch precondition), D-546 (parked design), D-441/D-442 closed, D-447 accepted-advance.

**Operator observations (verbatim).** "My overall obersvatsios, take notes of these do not start making changes yet,
the first encounter started to quick, should be more flirt, word events, low rung facade covers, before encounter.
After first encounter the flirts shoould be less likely, the higher displays and flashes are the womens offer, the man
in proposition or move to facade area to see if she follows, the beat budget does not appear to make logical sense
base on what the spec says, short encounters for risk is high, when discovery is lowere the beat budget should be
higher."

## 1. First encounter started too quickly

**What the session shows [journal: 21984a4b].** The first encounter opens at **step 5** with
`act.touch.clothed.other`; before it there are only step 3 `display.kneel.unaware` and step 4 `om.proposition`
(formal offer + secret meeting). There is no run of flirts/word events, and no low-rung facade cover before the first
true act. The plan at step 5 is `actKind facade` with the long-couch cover; the trigger is the act itself.
[plan/render steps 3-5]

**Observation.** The operator wants more **flirt / word events / low-rung facade covers** before the first encounter,
not the current display → formal proposition → act opening. This overlaps D-551 (facade take-cover opening must be a
wife/other move like a flirt) and the D-549 old Open problem: the pre-encounter sequence is currently too thin.

**Open design questions (later).** What counts as a "low rung facade cover" (which rungs/acts, if any, should be
pre-encounter)? Is this manager/phase weighting, content additions, or both? How does it coexist with D-447's
accepted-advance path and the closed D-441/D-442 gate? No rule is proposed here.

## 2. After the first encounter: flirts less likely; higher displays/flashes are the woman's offer; the man's proposition or move to the facade area tests the follow

**What the session shows [journal: 21984a4b].** After the first encounter: steps 18-19 are card-post-encounter beats;
step 20 `husband.watchful`; steps 22-23 are `display.pretends` (deniable) and `om.leading-question` (overture); step 24
is the watcher take; step 25 opens the second act. There is no formal `om.proposition` after the first encounter, no
higher display/flash used as the woman's offer, and no "man moves to the facade area to see whether she follows" beat;
the second encounter is D-549's old Open/0 plan. [plan/facts/render steps 18-26]

**Observation.** After the first encounter the operator wants:

- ordinary **flirts to be less likely**;
- **higher displays and flashes** to be the woman's offer;
- the man to make a **proposition or move to the facade area** to see whether she follows.

This is a post-first-encounter progression/tendency/content expectation. It is not a request for a new universal gate;
D-441/D-442 remain closed and D-447 accepted-advance remains the rule. It intersects D-551 (the facade area/take-cover)
and D-549 (the old Open path must not swallow the public/facade sequence).

## 3. Beat budget does not appear to make logical sense

**What the current content says [content].** The encounter-policy `actBudget` follows the `Time` label and
shared/one-man count, not a direct risk/discovery axis:

- `policy.private.brief.one` 2, `private.brief.shared` 3
- `policy.private.some.one` 3, `private.some.shared` 4
- `policy.private.long.one` 5, `private.long.shared` 6
- `policy.public.covered.brief` 2, `public.covered.extended` 3
- `policy.public.covered.husband-joins` 2
- `policy.public.exposed.exhibition` 2 (all times)

**What the session shows [journal].** The first encounter's frame is
`policy.public.covered.brief` (Public/Covered/Brief, `actBudget: 2`) and after the route becomes
`policy.private.long.one` (Private/Long, `actBudget: 5`); the encounter played five act beats before the finish.
The second encounter opens `policy.public.covered.brief` (budget 2), routes to `policy.private.long.one` (budget 5),
and finishes under that policy. [frames/facts steps 5-12 and 25-31]

**Observation.** The operator expects **short encounters when risk is high** and **higher beat budgets when discovery is
lower**. The current policy table maps budgets primarily through the `Time` label (Brief/Some/Long) and the
one/shared count, with no explicit risk/discovery budget term. The exact spec mapping needs a design pass; the
observation is recorded, not resolved.

**Open design questions (later).** Should `actBudget` be a function of risk/discovery (with Time as a separate axis),
or should the `Time` label be derived from them? Which policy rows and budgets change? How do public/covered vs
private, one-man vs shared, and the D-527 policy table relate? No budget change is made now.

## Status

**No changes implemented.** This is a notes-only entry for a later design pass. D-551 (facade take-cover) and D-549
(old Open) remain open; D-545 acceptance remains owed; D-550's pack 2.0.2 content fix is separate and already applied;
D-546 is parked (D-548). Session `21984a4b` remains the evidence.
