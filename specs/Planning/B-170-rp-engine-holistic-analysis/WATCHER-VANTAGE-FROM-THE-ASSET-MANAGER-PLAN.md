# The watcher's vantage comes from the Asset Manager (D-377) — PLAN

**Status: T1 landed (2026-12-15); T2-T6 open.** The change: the watcher's hidden vantage — the place he hides in and what
it lets him see — stops being a generic storylet string and becomes the location's authored voyeur section, the same
text the Asset Manager's location row owns. This document starts with the **expected outcome** (the benefits it must
deliver) because that is the acceptance; the code comes after.

---

## 1. Expected outcome — what the reader gets

**1. The view matches the room he is in.** Today the position prompt gets the room's authored voyeur text (*"a
quarter-inch gap under the den's baseboard: a floor-level strip… the edge of the sleeper sofa, feet, movement in the
desk-lamp glow; voices carry"*), while the POV contract states a generic *"a gap or a door-width: a strip of the floor
and the low edge of the furniture…"*. Two descriptions of one man in one beat. With this change the contract reads the
same source: the den prose can only show the floor-level strip; the bamboo gap only the vertical slices with steam and
rim light; the bunkie only the eye-level board gaps.

**2. The partial view survives.** The genre's pleasure is the obstruction — feet and hands, shapes not faces, the
thing hidden by the sofa back. A generic "gap" invited the writer to give him the whole room (the D-339 failure: a
quarter-inch gap became a full view of the act by the next beat). The authored text says what is *not* visible (the
waterline hides the hands; the dresser hides the body), so the reader keeps the tension.

**3. The two prompts stop disagreeing.** The watcher is written twice — his position prompt and the POV contract the
scene writer reads. When they state different vantages the writer chooses between two instructions, and a repair can
fail a beat for a view the prompt itself supplied. One source = one instruction, fewer rejected beats, fewer blocked
nights.

**4. The Asset Manager becomes the control.** The author writes what a hiding place shows, per location, once. Change
the den's voyeur section and the next session's watcher sees the new thing. Today what actually bounds him is a
sentence inside a storylet, outside the place the author owns.

**5. The geometry can bound the prose.** With the room's authored sightline read too, the reader gets the room's own
visible/hidden split (`reveals`, `blockedBy`, `state`) — "the sofa hides the lap, the heads over the back" — and the
"what he saw" the husband remembers (D-325) is the right *what*.

### The acceptance (a night must show it)

A fresh session on the watcher path, at the den. The covert segment/sight text names the den's authored vantage (the
baseboard gap, the floor-level strip, the sleeper's edge, the lamp glow) and shows only what it allows; the POV
contract and the position prompt state that same vantage; nothing he "sees" is outside the room's sightline. Then the
same night on a different place (garden/bunkie) shows that place's vantage, not the den's.

---

## 2. The verified gap (2026-12-14)

| link | state | evidence |
|---|---|---|
| Asset Manager location row carries `VoyeurNarrativeDescription` (+ `VoyeurImagePrompt`) | exists | `[code] SceneAssetModels.cs:633`; `SceneAssetRepository.cs` |
| Asset Manager → setup location's `VoyeurDescription` | exists | `[code] DramaLocationsProjector.cs:118–120` (trimmed copy) |
| into the watcher's **position prompt** ("Hidden vantage OF THIS ROOM…", the D-370 framing) | exists | `[code] DramaPromptBuilder.cs:819–829`; D-370 (`90ce0319` step 7) |
| into the **`vantage` fact** and the **POV contract** (`WatcherVantageClause`) | **missing** — the fact's `detail` is hard-coded generic text in `conceal.watcher.take` / `conceal.watcher.trail`; the orchestrator derives the contract clause from that fact (`WatcherVantageFor`, D-339) | `[content]` the two storylets' effects; `[code]` `DramaStepOrchestrator.cs:3406`, `ContractBuilder.WatcherVantageClause` |
| the room graph's `Vantages` / `Sightlines` (Asset Manager, D-239) on the watcher path | **missing** — read only by the facade sightline (`SceneBriefBuilder → RoomGraph.ReadFacade`), the selector's facade rule, and validation | `[code] RoomGraph.cs`; `COVER-SIGHTLINE-PARTY-DESIGN.md` |
| a "hidden vantage" in the state | **does not exist** — the watcher's location is the scene location (the den); the utility room/panel/gap is the voyeur prose | `[journal]` the den's `voyeurDescription` is a field of the `den` location |

---

## 3. The design (two links, one source)

**One source of truth:** the location's Asset-Manager-authored voyeur section — `LocationDefinition.VoyeurDescription`
(the projected `SceneAsset.VoyeurNarrativeDescription`), plus, where authored, the room's `Vantages`/`Sightlines`.

1. **The POV contract states the location's voyeur text.** `ContractBuilder.WatcherVantageClause` is built from the
   scene location's `VoyeurDescription` (the request's `ScenePlace`), not from the generic `vantage` fact's detail. The
   clause now starts *"The limit on his sight is his hiding place: <authored text>. He sees only what that allows and
   hears what carries; name the act within that limit and say plainly what it hides."* (D-417 puts the sight clause
   first and the vantage second; the D-339 bound remains.) The D-370 spatial framing must travel with it (it is the
   room's hidden vantage, entering it is part of the beat).
2. **The room's sightline bounds what he sees.** When the location carries a vantage/sightline for the watcher, the POV
   contract states the authored split: *"From there he can see: <reveals>. What it hides: <blockedBy / the note>."* A
   `RoomGraph` helper resolves the watcher's vantage (the vantage whose notes describe the voyeur spot) and its
   sightline to the pair's place; with none authored the clause states only the voyeur text.
3. **The `vantage` fact becomes the engine's record, not the storylet's guess.** At the hide moment the engine writes
   the fact from the location: the authored detail (or the vantage id + label, versioned with the pinned catalog). The
   generic detail strings are removed from `conceal.watcher.take` / `conceal.watcher.trail`. The fact still feeds
   `WatcherVantageFor`, so the POV contract, the scene memory (D-325) and the replay all name the same vantage.

**The rule the gate must keep (no fallbacks):** a watcher-path beat in a location with **no** voyeur section must fail
loudly or be ineligible — the hide/follow/stay hidden family may not fire where the place declares no hidden vantage
(recognised by name, like the display exclusion). A silently generic vantage is the defect this item closes.

---

## 4. Task list (ordered; each ends with its test)

| # | task | code site | proof |
|---|---|---|---|
| T1 | POV contract's vantage = the location's `VoyeurDescription`; remove the generic-detail path; the D-370 spatial framing in the clause | `ContractBuilder.WatcherVantageClause` + `ContractRequest.ScenePlace`; `DramaStepOrchestrator` | builder test: the clause carries the den's authored text (not the generic string); the position prompt and the contract carry the same text |
| T2 | The watcher's hiding place is required to declare a voyeur section: the `conceal.watcher.*` hide/follow family is ineligible (named failure) where the location has none | selector gate + content/engine; the party assets already carry it (verify all 12) | selector test: no voyeur section → named exclusion; the party's rooms → eligible |
| T3 | The `vantage` fact written by the engine from the location (detail = the authored text or the vantage id+label); remove the storylet strings; pack bump | committer at the conceal step's commit; `content/drama/Storylet/conceal.watcher.take.md`, `trail.md` | committer test: the fact's detail is the location's text; pack validity; the old generic string absent |
| T4 | The room's sightline in the POV contract (`reveals` / `blockedBy` / `state`) via a `RoomGraph` helper | `RoomGraph` + `ContractBuilder`; the party room graph | builder test: the den's utility→sofa sightline yields "a floor-level strip… the sofa's edge, feet" and "not the faces/the far side"; a room with no sightline yields the voyeur text only |
| T5 | The verifier: a covert POV that reveals more than the sightline's `reveals` (or names content the `blockedBy` hides) is a violation | `DeterministicVerifier` (Continuity) + the model verifier prompt | verifier test: the D-339 "full view from the quarter-inch gap" page is refused once the sightline is authored |
| T6 | The acceptance night on a new session: the den's covert prose is the den's vantage; a second place shows its own | the operator's night | the night (one session) |

**Not in this item:** the encounter flow (the open act owning the beat, the budget, the finish, the return) — that is
the separate defect of the 2026-12-13 nights and is not touched here.

---

## 5. Risks and checks

- **Contract length.** The voyeur section is 2–4 sentences; the POV contract grows by that much. Acceptable: it is the
  beat's whole vantage. The clause may quote the first sentences only if the writer needs less; the source stays the
  authored text.
- **The spatial frame.** The den's voyeur text names the utility room; the position's eye is the den (the D-370
  finding). The clause must carry D-370's framing ("from this room; entering it is part of the beat").
- **Not every location has a section?** Verify all 12 Party assets carry `VoyeurNarrativeDescription`; where a room
  deliberately has none (a public room with no hidden vantage), the watcher must not hide there (T2).
- **Versioning.** The fact stores the authored text at the pinned catalog version; a pack update changes the text for
  new sessions only — the record stays the session's.
- **The facade path is not changed.** `RoomGraph.ReadFacade` and the D-239 facade sightline stay as they are.

---

## 6. Status trail

- 2026-12-14: the gap verified (see §2); the plan written; benefits first (§1); **not started**. Next action: T1.
