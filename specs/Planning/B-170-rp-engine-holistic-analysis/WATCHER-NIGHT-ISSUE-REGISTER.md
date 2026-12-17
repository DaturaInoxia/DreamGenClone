# The watcher-night issue register (2026-12-11 → 2026-12-13)

Every issue the five nights surfaced, what it was, and what was done. Evidence is the night and step; the fix is the
change that now holds it. **Status: all twenty-one are landed.** The one thing left is proof: a republished build and a
fresh session (the acceptance is the night, never the unit test).

## The nights

| night | what the operator saw | where it stopped |
|---|---|---|
| `9ca16636` | the whole encounter played with the husband never watching (the take needs `together` + an act; the follow needs `hidden`) | did not stop — it played to the finish without the watcher |
| `0b4c33f8` | the watcher path worked (trail at 7, POV on every act) but the covers were thin, the discovery beat fired after he watched, and the verifier crashed on a scene-attributed violation | step 19 needed a retry |
| `064fd41b` | act 9 died on a staging/knowledge false positive; the phone frame fired while he was hidden; the return read him as unaware | blocked at 9 and at the phone beat |
| `1af48d4a` | the watcher silently vanished (his trail arrival was overridden to the hallway) and the scene drift check false-positived | blocked at 8 |
| `45e7a979` | the trail's probe false-positived, the display returned mid-encounter, the husband "heard" what he had watched, and the encounter opened in the kitchen | blocked at 7, then played late |

## The issues

| # | issue (what happened) | evidence | fix | status |
|---|---|---|---|---|
| 1 | The watcher never starts on a slip-first night | `9ca16636` | `conceal.watcher.trail` + the one-shot reservation (D-318) | **landed**, pack 1.9.108 |
| 2 | His cover was 20-90 words and the sight drifted into the private | `0b4c33f8` 8-13 | covert target 180-340, explicit-detail clause, Style deviation (D-319) | **landed** |
| 3 | `knowledgeOutsideView` on the position's discarded public | `0b4c33f8` 9-10 | the check judges covert+private only (D-320) | **landed** |
| 4 | The discovery beat fired after he watched | `0b4c33f8` 12 | `hides-knows`/`watch-response` gate (D-321) | **landed**, 1.9.110 |
| 5 | A concealed agent satisfied `together` for selection | `0b4c33f8` 12/17 | `Together` requires mutual perception (D-340) | **landed** |
| 6 | No return: she would have come back to the watching place | `0b4c33f8` | `WatcherReturn` + the knowing-husband return clause (D-322) | **landed** |
| 7 | The return/confront read him as unaware | `0b4c33f8` 22-23 | `WatchedActs` + knowledge clauses (D-325) | **landed** |
| 8 | `DRAMA-VER-001: agentId 'scene' is not a rendering position` | `0b4c33f8` 19 | the scene id is always accepted (D-324) | **landed** |
| 9 | A repaired position contradicted the scene | `064fd41b` 9 | the page in the repair prompt (D-326) | **landed** |
| 10 | The scene missed "pussy" and never showed the trousers | `064fd41b` 9 | `EuphemismProhibition` when the clause names the body (D-341); the wardrobe half stays a writer miss | **landed** (naming) |
| 11 | The watcher's vantage widened from a floor gap to a full view | `0b4c33f8` 9-10 | a `vantage` fact + the POV clause (D-339) | **landed**, 1.9.116 |
| 12 | The phone frame fired while he was concealed | `064fd41b` 11 | `not hidden(husband)` on the phone frame (D-328) | **landed**, 1.9.112 |
| 13 | The deliberate version: he ends it with a text | operator | **deferred**: the rules are unfiled decisions (motive, what "end" does to the act, whether she can defy him, one beat or two); the probe build was withdrawn | **open - backlog D-329, not to be done now** |
| 14 | The drift check called the den page "Living" | `1af48d4a` 8 | probes down to 3 letters, word-boundary matched (D-330) | **landed** |
| 15 | The watcher vanished: his trail arrival was overridden | `1af48d4a` 7-8 | the plan's placement cannot be walked out (D-331) | **landed** |
| 16 | The drift check called the page "Two" | `45e7a979` 7 | numerals/ordinals are not probes (D-332) | **landed** |
| 17 | The trail overran 677 words and missed its ending | `45e7a979` 7 | two short clauses + a stop naming the last line (D-333) | **landed**, 1.9.114 |
| 18 | A display returned mid-encounter | `45e7a979` 12 | no display while an act is open (D-334) | **landed** |
| 19 | Four acts staged but recorded as attempts — the scene never opened | `45e7a979` 8-11 | **the page is the record for the rung** (D-337) | **landed** |
| 20 | The husband "heard" and "looked for her" after watching | `45e7a979` 13-14 | the knowledge gate on the husband-noticing family (D-336) | **landed**, 1.9.115 |
| 21 | The encounter opened in the kitchen | `45e7a979` 12-18 | a prose movement may not walk a principal out of the staged place (D-338) | **landed** |
| 22 | The watcher imported the shared scene's close-up details despite a floor-level vantage | `930219cc` 7 | shared scene is event continuity only; hidden vantage is the sole sensory source; covert floor stays inside the vantage (D-375) | **source-fixed; 145/0 ex. baseline; republish/new session** |
| 23 | The watcher had no POV on finish/resolve and was released before resolve | `930219cc` 14-15 | `WatcherPov` includes finish-renderer + resolve; `WatcherReturn` waits for `finish-resolved` (D-376) | **source-fixed; 89/0/1; republish/new session** |

## What is left

1. **Proof.** Republish, then one fresh session: the acts land at the first attempt, the scene opens on the first act,
   the ladder runs to the finish, the pair stay in the room the beat staged, the watcher keeps his vantage, and no display
   or "hears something" interleaves the encounter.
2. **The wardrobe half of #10** is still a writer miss (the staging records the garment; the page may omit it); the
   naming half is enforced now.
3. **The numbering correction** is logged (`DECISIONS.md` and the backlog): five numbers name two items each; the register
   is the reference until a future pass moves the night series into a fresh block.

## Bookkeeping

- Packs: 1.9.108 (trail), 1.9.110 (discovery gate), 1.9.112 (phone gate), 1.9.114 (trail contract), 1.9.115 (husband
  gate), 1.9.116 (vantage), 1.9.117 (call-off). All seeded.
- Every content fix needs a **new session**; every code fix needs a **republish**.

## 24. The watcher was released at resolve but had no rendered return, and his return actor lost his knowledge

`a0ea005b` steps 15-16: the resolve wrote `concealed cover:none`, then `finishresolve.return` began with Ken already on
the living-room couch; the walk back never existed. The return plan knew what he saw, but the nine step-16 render
requests omitted those clauses (D-179 drops shared `MustInclude` on Scene positions), so his private read as accidental
discovery. D-378 adds the rendered `conceal.watcher.return` (believed-place, husband-only movement,
`watcher-returned` as the sole release), plus `PrivateDirectives` and shared `FinishMemory` for both return privates.
**[journal/code] [source-fixed; rebuilt D-378 core 91/0/1 + extended watcher/finish 107/0/0; pack 1.9.128;
republish/new session owed; the earlier 113/0/1 was stale `--no-build` output]**
