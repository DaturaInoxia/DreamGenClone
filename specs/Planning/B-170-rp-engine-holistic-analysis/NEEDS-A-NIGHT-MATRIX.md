# NEEDS A NIGHT — test matrix (hand to the implementer)

Eighteen backlog items that **cannot be verified from the code or the pack**: each one needs a night run under a
specified condition, and a specific thing to look for. Hand this over as a test matrix, not as a list of fixes.

**How to use it:** one night per row. Set the cast/state as the *Setup* column says, run the night, and record the
*Observe* column verbatim (journal facts, prompt excerpt, or the prose line). A row is **proven** only when the
observation matches the *Pass* column; a row whose condition never occurs in the night is **inconclusive**, not a pass.

## The divergence column (B6 — every acceptance night runs twice)

Every acceptance night on the current build runs **twice**. Run A is the row's setup; run B is the same seed, same
scenario and same build with exactly **ONE character's preset flipped** (`drama-create --wife-personality` /
`--husband-personality` / `--other-personality` / `--other2-personality`). Record in the row's report:

- the flipped character and the two preset ids;
- the **first ordinary beat where the two runs' beat sequences differ**, and what differs (the storylet, the resolved
  branch, or both);
- the number of differing beats, and the end-state distance when the analyser reports it;
- the row's own observation in run A vs run B — or **`identical`**.

`identical` is a finding, not a pass: it means the character under test did not reach the story on that night, and it is
exactly what B1–B3 measure in the test suite. The D-142 nights (`368f2886`, `0a8b2607`) predate this column; the next
acceptance night is the first to carry it.

| # | item | setup | observe | pass |
|---|---|---|---|---|
| 1 | **D-005** competition catches | cast with an active `competition` spark; a night whose beats still contain the theme's window | `theme-ignited{competition}` in the facts, at or before the window's last beat | at least one ignition before the window closes |
| 2 | **D-008** group / collection | scenario with a second `other` role bound (`other2`) | `theme-ignited{collection}` and a `group-*` beat with three men present | one igniting night; if the scenario cannot bind `other2`, record that as the blocker |
| 3 | **D-009** knowledge variants | husband present at a display; run the three variants | the prose for `display.pretends`, `display.knows-she-does-not`, `display.unaware` | each says plainly what he saw/did not see, and the facts agree |
| 4 | **D-037** the meal | night that reaches a meal window (kitchen occupied) | `activity-skipped{activity: buffet}` and who is in the kitchen | the meal is played when someone is there, skipped with a reason when not |
| 5 | **D-043** premise line recited | any night, premise with a conflict line | the prose quoting the premise's conflict line verbatim | the line is not recited; the conflict is dramatised |
| 6 | **D-051** betrayal gravity | cast with a willing wife, night to penetration | `betrayal-act{gravity}` sequence | non-decreasing to the intercourse band; never regresses |
| 7 | **D-057** guest as the other man | cast where a background guest could be taken for the other man | `other` role bindings and fact `a`/`b` attribution in every beat | `other` is always the other man; no fact attributes him to a guest |
| 8 | **D-060** invented names | any night; a character says a name | every name spoken that is not in the cast | zero invented names, or the extractor records the name as unknown |
| 9 | **D-062** verbatim copy | two consecutive beats in the same place | longest shared word-run between the two scenes | under ~20 words; no paragraph copied |
| 10 | **D-069** elided object | a beat whose decision needs a place/object | the prose naming the place/object of the decision | the object is on the page and in the facts |
| 11 | **D-073** private POV | any night with two principals | each private panel against its agent's gender/voice | every panel is in its own head |
| 12 | **D-081** skipped stage | a beat that sets up a question or a walk | the next beat answering/staging it | answered or explicitly deferred on the page |
| 13 | **D-112** presence across a move | display/act beat where the pair leave the husband's room | `moved` facts + `noticed` facts | the move is journaled; no witness recorded for a room he was not in |
| 14 | **D-116** invented wife | cast without a wife for the other man | the other man's backstory lines | no invented spouse; if he has one, genesis states it |
| 15 | **D-021** close on prologue | any night | `DramaNarrativeClose` calls per beat | the prologue spends no close (if the ruling stands) |
| 16 | **D-028** display attribution | display the husband cannot see | `noticed{a: husband}` and the prose | the fact means "he noticed", or it is not written |
| 17 | **D-310 + D-311** the watchful husband behaves like an oblivious one | `husband.watchful` on the Party, the B6 run B with `husband.oblivious` on the same seed | run A: `discovery.someone-notices` eligibility (dims clear 45/45), `display.pretends` eligible on the first display with no `hides-knows`, and the display witness's `display-response` (`perception`/`knowledge`/`response`); run B: the same beat's witness; then the divergence column | the watchful husband's witness outcome differs from the oblivious one's; `identical` is a failure of the calibration |
| 18 | **D-383** the display is the wife's seduction of the other man; the witness/response and the retired `alone` | one fresh non-harness session from the republished build and pack `1.9.133`: (a) a legal `act.gaze` at the party with company; (b) a display with the husband absent and one with him nearby; (c) different husband states on the same display; (d) an explicit-nudity row with an uninvolved visible person | (a) the played storylet and the panel's original pick/route; (b) the display's `displayed` fact and, when he is nearby, the `display-response` fact; (c) the witness `perception`/`knowledge`/`response` and the affect; (d) the display's ineligibility/failed clause | (a) `act.gaze` plays and no slip replaces it; (b) display works alone and nearby; (c) outcomes differ with his state; knows-and-does-not-care does not force a confrontation; (d) explicit nudity is refused in front of an uninvolved visible person; no hidden knowledge leaks into her risk/prose; original pick and final played beat are distinct in the panel |

| 19 | **D-385 (complete in source)** encounter exposure: live place/actor gate and the shared route | one fresh non-harness session from the republished build and pack `1.9.134`: (a) a real exposure need at 8 PM in a high-traffic/open place and a later private/quiet 3 AM place; (b) a cautious wife and an uninhibited wife in the same place; (c) a visible bystander/unlocked walk-in/high-traffic moment; (d) the first exposure-blocked act when an eligible route exists; (e) a display/public gaze in the same session | (a) the live environment/traffic and the act's gate/route; (b) `ExposureRisk` read / chosen route / played act; (c) the failed gate clause; (d) the plan's route reason/producer/destination and the panel; (e) the display row and the absence of an exposure route | (a) the 8 PM and 3 AM caps differ and the live environment is the one printed; (b) the wife states produce different depths; (c) no bare/undressed act in plain sight of an uninvolved person or through an unlocked walk-in/high traffic; (d) the blocked act routes once to a named producer/destination, or is not played when no route exists; (e) display/public gaze/flirt/proposition/pursue is never routed by the exposure planner; no missing-config fallback. **Slice 2 is implemented in source/content/tests; night acceptance is owed.** |
| 20 | **D-386** the spent `facade` budget loop (session `64fcc280`) | one fresh non-harness session from the republished build and pack `1.9.134`: a facade scene spends its act budget with only a clothed low-band act eligible and no finish/finishable act, then the next beat | the plan `beatsRemaining=0`, the eligibility report, the selected route producer (`brief.slip-away` or the frame's named route), and the panel route reason | the route is reserved and the pair moves out; the ladder does not loop `act.gaze`/`act.grind.through-cloth`; a scene with a finish/finishable act still keeps the act; a missing move catalog does not force a route |

| 21 | **D-387** the writer SELF drops the selector's storylet-intention table | one fresh non-harness session from the republished build: read the step-1 SELF section and its prompt length | the writer SELF has Desires/Fantasies/Attractions/state/limits and no `Intentions:` table; the journal/selector still carry the snapshot | the SELF is shorter without losing the character's writable wants; no storylet id/agenda/strength appears in the writer prompt; the selector still uses the snapshot; no prompt-budget regression |

| 22 | **D-388** the pinned/reserved/opening-arrival early return and the exposure route wrapper | one fresh non-harness session from the republished build: step 2 arrival or a pinned/reserved beat, then a blocked exposure beat | the early-return beat has no `AgentDirection` and does not throw; a pinned/reserved exposure beat that routes carries the minimal journal | no `DRAMA-CFG-002 no direction journal`; a non-exposure pinned/reserved beat plays; a pinned/reserved exposure beat routes or is refused by the gate; the ordinary agent pick still carries its proposals/manager verdict |

| 23 | **D-390** the frame's start-rung preference must not suppress the display entry | one fresh non-harness session from the republished build, at the opening facade (step 3 or 4) with an exhibitionist wife and a legal display | the wife proposes and plays a display before the ladder; the ladder preference resumes after the display family is consumed | the opening beat is a display, not `act.gaze`/`act.hand-brush`; the other man's approach does not take the entry; once no display is legal, the State/Low start-rung preference still ranks the ladder acts; no `DRAMA-CFG-002` |

| 24 | **D-391** the exposure no-route fallback with a blocked act pool | one fresh non-harness session from the republished build: route to a low-cap place with many exposure acts blocked and no route for the picked act | the fallback applies the direct exposure gate; a legal shallower act or the D-284 route plays; no sixteen-re-selection `DRAMA-CFG-002` | no `sixteen re-selections` error; a legal act/route continues the scene; the ordinary first-pass activation route still works; no new fallback/default is invented; the named no-action failure replaces the loop when truly nothing is legal |

| 25 | **D-393** the display witness's secret knowledge must not become watched-encounter memory | one fresh non-harness session with a display witness, then an encounter/finish away from the husband with no WatcherPov | the step-3 display still records the husband's response; the return does not claim he saw the finish; the wife's residue is present; if the husband did watch, his return memory remains | no "he saw her do it"/finish-memory clauses without WatcherPov; no new background watcher; the display witness response remains; a watched finish still supplies the return memory; no `secret-voyeur-watch` invented for an unplanned guest |

| 26 | **D-394** the VerifierPolicy must name every VerificationClass | one harness/app session whose page triggers a Staging, Continuity or ActDefining verifier check | the verifier repairs/rejects under the authored policy; no missing-policy `DRAMA-CFG-002`; the pack manifest covers every class | no `no policy is configured for class`; a Continuity violation is repaired rather than crashing; Staging/ActDefining are rejected as configured; `PackValidityTests` stays green |

| 27 | **D-395** a real multiword place label (The Den — Lower Floor) must not probe its second segment | one harness/app living-room beat whose first sentence uses "floor" as a surface and names no other place | the verifier does not read "Floor" as an opening location; the act-hand-brush beat commits with at most the Tempo deviation; no false Continuity reject | no locationDrift for The Den's "Lower Floor"; a real den opening still drifts/recognizes; the Tempo stopOverrun is a deviation, not a fatal step; no new false probes from long labels |

| 28 | **D-396** a facade contact act must state the room's cover and the husband's presence, not "husband elsewhere" | one new app session with a facade contact act (party living room, cover present) | the pair's contract carries the facade clause (cover + risk he turns), not the conceal "somewhere else" clause; the page says whether they can be seen | no `Nobody knows where she is` on a facade contract; the prose names the cover or explicitly the near-sight risk; the pair do not retreat; the facade sightline is used |
| 29 | **D-397** the post-slip watcher trail must take the first post-slip beat, not fire after the finish — **conditional on D-400; operator prefers late arrival** | one new app session with a display/knowledge watcher, a `slipped-away` while an act is open, and a subsequent act | depends on D-400: if immediate catch-up is retained, the trail takes the beat immediately after the slip and the watcher POV is on the following act; if late arrival is chosen, the late branch is the expected outcome | no `conceal.watcher.trail` after finish as a pre-act catch-up unless the chosen late storylet/suspicion semantics; D-393 false-display-watch path remains clean |
| 30 | **D-400** late-arrival watcher: suspicion, not act memory | one new app session with a watcher who was left behind and arrives after the act/finish; one with him catching up in time if the fast path remains | the late branch sees clothes/aftermath and becomes suspicious, not knowing the act; the fast branch (if retained) sees the act via WatcherPov | the late branch writes no `watched`/finish memory; a later return does not claim he saw the finish; the late Watch evidence is distinct from D-393's watched-encounter gate; the night shows which branch happened |

| 31 | **D-402** the high-traffic hard ceiling must not block manual/oral at the private/partial garden and publicContact must be honored under a real pair cover | one new app session after restart/republish: garden manual/oral/lap with elevated stats; a visible-guest/unlocked-walk-in control; a covered pair under a guest | manual/oral at the garden are eligible when the place/actor caps allow; high traffic alone no longer returns `exposure:hard-ceiling`; visible/unlocked controls still refuse; Covered/Private under a real pair cover ignores public ceilings, without cover it does not | no `exposure:hard-ceiling` from high traffic alone at the garden; garden partial permits Bare but not Undressed; pair-cover covered case allowed; uncovered visible case still refused; no bad privacy/actor cap |

| 32 | **D-406** a WatcherPov on a no-speech act must not be asked for speech/mouths; the step must pass the Perception verifier and the covert band | a new app session after rebuild/restart: a conceal/frame beat then an act whose authored sound says neither says anything, with a live WatcherPov position | watcher contract has no "What she says"/ "the mouths"; it has the no-speech clause; the covert is within 180-340 and has no invented exchange | no `knowledgeOutsideView` speech/mouths; no `wordBandMissed`; the pair's conceal frame unchanged; the reader still gets Ken's view | Perception/contrast checks still pass; no invented speech/mouths; no D-319 word-band tolerance assumed |

## Reporting format

For each row: **night id · beats that mattered · the observation verbatim · the divergence column (flipped character,
first differing beat, differing beats, what moved — or `identical`) · proven / inconclusive / failed.** A row that
fails with a clear reproduction becomes a normal backlog item with the night id as evidence — do not patch it inside
this matrix.

## Two preconditions

1. **The build must be the one with D-122/D-123 landed** — otherwise rows 3, 10, 13 and 16 test a prompt that is
   about to change.
2. **One row per night.** Shared nights make attribution impossible; if a night happens to cover two rows, say so in
   both.
