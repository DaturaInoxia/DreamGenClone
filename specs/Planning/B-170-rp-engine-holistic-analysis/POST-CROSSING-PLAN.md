# POST-CROSSING PLAN — one state, one source, no pipeline

**Status:** revised 2026-12-09 (second revision; the operator's rulings). **No code until approved.**
The first version turned "back to normal" into a phase that retired families — wrong. The second removed the crossing
flag altogether — also wrong. This revision keeps the flag as a **state of the actors** and keeps the outcome space
untouched.

## 1. The model in one paragraph

Crossing is a **fact between two characters**, written when they first have **sex** — genital contact (manual, oral,
penetrative) — whether or not that encounter finishes. Both of them know it by definition, so it cannot diverge. In a
multi-man scenario she carries **one crossing per man**. The crossing changes **the actors' knowledge of each other**
(he knows she is willing with him; she knows he knows), which changes **what their beats are for** — not what is legal.
Display, Brief, Facade, Fling, Affair, threesome all remain candidates under the same selector and the same gates. The
**release** at a finish changes the stats and that is the pacing. There is no first/second/third-encounter content
pipeline; the same machinery must run a scenario that **starts already crossed** with one specific man.

## 2. The facts

| fact | meaning |
|---|---|
| `sexual-contact {a: wife, b: other, what}` | what they did — `manual`, `oral`, `penetrative`. Written at the first genital contact. Per pair. This is the granular record. |
| `crossed {a: wife, b: other}` | the model shift: they have been sexual, both know it, the seduction phase is over. Written at the first genital contact (the same moment as `sexual-contact`). Per pair. |
| `unfinished {a: wife, b: other}` | an encounter was interrupted before the release; both stay hot and the beats can name why |
| `husband-knows {how}` / `husband-suspects` | his knowledge, from `seen`, `near-discovery`, a caught lie |
| `husband-disclosure {secret|revealed}` | what he does with it — his stance, state-driven |
| `wife-knows-he-knows` | she has caught him / been told / faced it |

**Willingness to cheat is not a fact and not a score.** It is the live reading of her dims (arousal against the
boundary/conscience threshold, receptivity, standards) that the acts already perform `[code: act preconditions;
DECISIONS D-271]`. A display or a journal line may **compute** it for reading, but nothing stores it and no gate reads
anything but the live dims. (The B-034 `WillingnessToCheat` score belongs to the legacy engine, not Drama; it is not
imported.)

## 2.1 The crossing line — state vs story (operator-ruled 2026-12-09)

The engine's state and the characters' judgement are **two different questions**, and they must not be collapsed into
one hardcoded rule:

- **The state is always A — the first genital contact** (manual, oral, penetrative). The moment there is a hand, a
  mouth or penetration, the seduction phase is over for that pair: he knows she will do it with him, she knows he
  knows, and her own limit ("a handjob but not sex") remains a limit on what she will do next. Using penetrative-only
  as the state would leave both actors in the false "he must still gauge her" model after a handjob — the exact
  incoherence the state exists to remove.
- **The "cheating line" is the scenario's** — a content field `cheatingLine` with `flirt | kiss | manual | oral |
  penetrative`, **default `manual`** (A). The operator who wants the "it was only a handjob, not really cheating"
  story sets `manual` or higher; the operator whose line is a kiss sets `kiss`; a scenario can even set `flirt`.
  It is read by the wife's **rationalisation and guilt** beats, never by a gate.
- **The tension is the point.** When the line is higher than what happened, the state truthfully says *they have been
  sexual* and the characters argue about *what it means*: "it was only a handjob", "I did not cheat". That is a beat,
  not a contradiction — and it is precisely the material for the husband who knows she is lying.
- The granular `sexual-contact {what}` is what lets the beats reason about "only a handjob" without the state
  pretending nothing happened.

So: **A for the state, the line for the story, the rationalisation for the beats.**

## 3. What the crossing changes (actors, not rules)

- **His model:** she is willing *with him*. He no longer needs to test her, gauge her reactions, or seduce her from
  zero. His beats are direct — assume, ask plainly, lead, wait for her. Confidence still decides **how** direct
  (assume / ask / hover), but none of it is "does she want me?"
- **Her model:** he knows she wants it. She is no longer guarded; her beats are invitations (the display as
  invitation, the whisper, already waiting), choices, composure — with her arousal and guilt still answering.
- **The courtship beats keep existing but lose their pull** for a crossed pair (he does not need them); the direct and
  invitation beats gain it. This is a **utility/interest shift driven by the fact**, not a gate.
- **Nothing becomes illegal** after the crossing. A second encounter can be anything, at any rung she is willing for,
  in the same shapes.
- **Genesis can seed `crossed(wife, other-1)`** so a session starts with the affair in progress. Other men in the same
  session are uncrossed: her willingness is true, her crossing with them is not.

## 4. Release and pacing

On a finish, engine effects adjust the actors (starting values, for ruling):

| actor | effect |
|---|---|
| her | arousal **−30** (−15 if she did not come — frustration leaves it high); thrill **+3**; guilt **+2** if she carries a conscience boundary |
| him (the other man) | arousal **−40**; drive/tension **−15** |
| husband | tension **+3** if he saw or nearly saw; attentiveness **+2** if she was away |

`unfinished` when interrupted before the release. No cooldowns, no counters, no timers — the stats are the pacing.

## 5. Additive content (nothing removed)

| entry | role |
|---|---|
| `om.assumes`, `om.asks-again`, `om.hovers` | his direct move by confidence |
| `wife.invites` | the display as invitation |
| `wife.meet-me` | the whisper, the time and place |
| `wife.waiting` | she is there first, ready — a brief or fling encounter |
| `wife.declines` / `wife.guilty` | the guilt "not again" and its shade |
| `wife.composes` | the return composure check |
| `husband.reads` | his read on the return |
| `husband.keeps-it-secret` / `husband.reveals` | his state decision on the return |
| `husband.watches-secretly`, `husband.follows`, `husband.covers`, `husband.listens` | the watcher family |
| `wife.catches-him` | she sees him watching → she knows |
| `wife.performs-for-him` | the open-secret display |

All ordinary candidates in the ordinary pool; none gates an existing act.

## 6. The knowledge register

- **He knows, keeps it secret, she does not know** — the watcher; her display is for the room, not for him; the
  cheating-wife kink.
- **He knows, she knows he knows** — the open secret; her composure performance **for him**, the pretence.
- **He suspects, she does not know** — the read path.
- **He knows and it is humiliation** — the cuckold frame; knowledge is orthogonal to the frame (stag enjoys, cuckold
  suffers).
- She may go on not knowing for the whole night, or **catch him**, or be **told**; the reveal is his **state**
  decision (player choice is a future enhancement, out of scope).

## 7. The return

Her composure first (poise, dress, flush, the answer to "where were you"), then his read if he is present and
attentive. If he knows: reveal or keep it secret, by his state. If secret: the dramatic irony. If she knows: the
pretence.

## 8. Non-goals

- **No act ladder**, no warm-up requirement, no rung gate for a new encounter.
- **No cooldowns, counters or timers** as gates.
- **No phase that retires or replaces a family.**
- **No penetrative-only state.** The state is always the first genital contact; the "was it really cheating" question is
  the scenario's `cheatingLine` and the wife's rationalisation, never the fact.
- **No force, no rape, no non-consent** — his push is welcome-because-she-likes-it and stops when it is not.
- **No stored willingness score** in Drama.
- **No player-choice UI** yet.

## 9. Acceptance (one new session, the operator's app)

1. First sex act writes `crossed(wife, other)` — even if the encounter is interrupted.
2. After the crossing the night does **not** loop: the release lowers the actors, the courtship beats lose their pull,
   the direct/invitation beats can appear; nothing is missing from the repertoire.
3. The return plays her composure and his read; the watcher/pretence family can appear when the knowledge says so.
4. A second encounter can be anything, any shape, any rung she is willing for.
5. A genesis-seeded "already crossed with this man" session runs on the same machinery; another man present stays
   uncrossed.
6. A scenario with `cheatingLine: penetrative` and a manual contact records the contact and the state, while the wife's
   beat says "it was only a handjob" — the line is the story, the fact is the truth.

## 10. Open items for the ruling

- The release deltas in §4.
- Whether the knowledge facts reuse `seen`/`near-discovery` plus one disclosure stance, or get their own facts (I lean
  reuse + stance).
- Whether `wife.invites` is a new entry (I lean yes) or the Display family behind a gate.
- Whether a display-only, computed (never stored) willingness reading is wanted for the journal/UI.

---

## 11. IMPLEMENTATION STATUS — 2026-12-09

**Status: implemented phase by phase (§1-§7) and integration-tested with one harness night per phase that needed it.** The
record is DECISIONS **D-283**, DRAMA-BACKLOG **D-283**, `HOLISTIC-STATE-2026-11-29` §2/§4, and the code/content named below.

**The facts (§2).** `sexual-contact {a: wife, b: other, what: manual|oral|penetrative}`, `crossed {a, b}` and
`unfinished {a, b, scene}` are new FactTypes; the write point is `PostCrossing.Apply` in `StateCommitter` (stage 2b-ter),
reading the step's own `intimacy-step` codes (3x manual, 5a/5b/6a oral, 6b+ penetrative; a gaze/kiss/clothed touch/naked
grind never). Per pair, once, whether or not the encounter finishes. `MarkUnfinished` runs after the boundary (stage 6a-bis).

**The crossing line (§2.1).** A for the state (`crossed` is always the first genital contact), the scenario's line for the
story: `ScenarioSetup.CheatingLine` (default `manual`, validated, offered in the Scenario Editor) is committed once at
genesis as `cheating-line` and read only by `after.justifies.only-a-handjob` — never by a gate.

**The release (§4).** `PostCrossing.Release` (stage 6a): her -30 (-15 when she did not come), thrill +3, guilt +2 at
`conscience >= 40`; the finish's man -40 arousal / -15 tension; the husband +3 tension when he saw or nearly saw, +2
attentiveness when she was away. No cooldown, counter or timer.

**The release is terminal-only (D-372, 2026-12-14).** A `finish` fact for which `FinishTerminal.IsInAct` is true is her
in-act climax, not the encounter's terminal finish (Ruling A / D-364). `PostCrossing.Release` skips those facts and keeps the
release for a real terminal finish only. Session `a83efe65` step 10 showed the bug: HER non-terminal grind finish applied
the release, changing her arousal `47.31 -> 32.96` and his `35.73 -> 7.00`; on step 11 the ascend-only ladder (D-361), the
remaining acts' state gates, and `finish.him` were then all ineligible. That release is not the design, so no gate is
relaxed to accommodate it. Tests:
`PostCrossingFactsTests.TheRelease_IgnoresHerInActClimax_SoTheOpenEncounterDoesNotCollapse`,
`TheRelease_StillReleasesOnATerminalFinish`. The worked historical path `a2686db1` — HER in-act grind finish, then
`finish.him`, then `finishresolve.body.leave` — is the regression oracle. The real-content selector regression
`AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish` additionally proves the restored state has a real
continuation (`finish.him` at the post-`4c` state), not merely that the old world beat is blocked. `[journal/code/test]`

**The actors, not the rules (§3, §5).** `CrossingUtility`/`StoryletSelector.ApplyCrossingBias`: courtship x0.35, direct and
invitation x1.5, for the crossed pair only; nothing removed. The additive content is the 17 storylets listed in D-283.

**The knowledge register (§6).** Reuse + one fact: `husband-stance` (suspects / knows-and-ignores / confronts, `knownToWife`),
`hides-knows`, `knows-she-does-not`, and the new `mutual-pretense` (the catch). No parallel `husband-knows` /
`husband-disclosure` / `wife-knows-he-knows` facts (the §10 lean).

**The return (§7).** `wife.composes` (the composure check; a miss writes `noticed`) then `husband.reads` (present and
attentive; may write stance `suspects`); `husband.keeps-it-secret` (stance `knows-and-ignores`) and `husband.reveals`
(stance `confronts`, `knownToWife: true`, `told`) are his STATE decision, and the watcher family (`husband.covers`,
`husband.listens`) lives only under the secret register.

**The open items of §10, as ruled/leaned.**
- the release deltas: the §4 numbers, with the conscience boundary at 40 and the "did she come" reading from her finish /
  the orgasm facts / an earlier her-finish in the same scene;
- the knowledge facts: reuse + stance, plus `mutual-pretense` (no parallel facts);
- `wife.invites`: a NEW entry (it writes `displayed {what: 'invites'}` so `om.touch` can answer it);
- the display-only willingness reading: NOT added — the acts read the live dims and nothing is stored (the plan's
  non-goal).

**The acceptance (§9) is still owed:** the operator's own app session. The harness has shown the mechanism, not the prose.

**The night record (2026-12-09).** Four seeded/unseeded harness nights were used to iterate, one run each:
- `5763a182` (unseeded, 36 steps): the mechanism end to end; it also surfaced the `discovery.near-catch` subject mismatch at step 37 (pre-existing, filed in D-283), and the `unfinished` over-breadth.
- `05916abc` and `1906a2ac` (seeded with `om.old-flame`, after the harness pin was fixed): the genesis seed at step 0; `om.asks-again` failed 4 attempts on its old `Disclosure` clause in `05916abc`, then committed on attempt 1 after the `Commitment` fix in `1906a2ac`, where `om.assumes`/`wife.invites` followed on attempt 1. The `unfinished` gate was narrowed to the scene's own genital act after the over-broad version appeared on the seeded scenes (a genesis history contact is not that scene's contact); the narrowing is unit-proven (`AnInterruptedEncounter_LeavesOneUnfinishedForThatScene`, incl. the genesis-history and gaze-only refusals), and the pre-narrow write was night-proven at `5763a182` step 14. Two further seeded attempts (`86e128b0`, `f0674455`) stopped at the prologue and at `world.join-the-party` on pre-existing prose/wardrobe failures before any post-crossing beat - stochastic content defects (D-240 territory), not this plan.
The operator's own app session remains the acceptance; the harness is the proof of mechanism, not of prose.

**Acceptance-session finding (2026-12-09).** The first acceptance session on 1.9.95 (`9e544698`) never reached the
crossing: it deadlocked in a *pre-crossing facade* (the room's cover admitted only the clothed rungs, the finish was
impossible there, and the slip/private-room route was excluded by the escalation thread and the stand-down), so the
ladder cycled 1g/2a and the operator saw "repeated acts, not escalation". This is not a defect of §1-§7's crossing
model (no `crossed` fact existed; the D-283 code and content were inert); it is the route the plan itself relies on
("the cover/slip"). Fixed as **D-284** (the scene's own exit): the route is the escalation continuing elsewhere, and a
scene that cannot reach a finishable act hands the beat to it. Pack **`drama-core@1.9.96`**. The acceptance below is
therefore owed on the republished build + 1.9.96.

## D-466 (2026-12-19) - the next difference after the post-encounter

The post-crossing actor shift remains the next difference: `crossed`/PostCrossing plus the existing non-mode stats, exhibitionism/stag, display/flash and the direct/invitation content. The realization is generic/stat-dependent and writes only `got-away`; it does not raise arousal/thrill/need or arm wife-reawakening (the 1.23 shortfall is an observation). `PostEncounterState.NextIntents` gives the minimal per-actor state (wife seek/display from her existing stats; husband watch/hide; other pursue/direct post-crossing after the away part; guests/world regular-life), with the schema/open questions in D-466. D-188 exposure/social is unchanged; the realization Social resolves the conceal and the next approach's Escalation/direct content resolves the Social; the display re-enters after that or under the live exhibitionism theme. No full situation/configuration model; no forced card table; no seed/publish/restart.
