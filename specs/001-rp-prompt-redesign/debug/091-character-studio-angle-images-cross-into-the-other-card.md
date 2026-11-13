# 091 — A face-angle card rendered another card's attempt, and a profile could not be uploaded at all

**Status:** Fixed (code + tests green; published and restarted on `http://localhost:5177` as release `20261111-232535`)
**Date:** 2026-11-11
**Character:** `51923303-fe6a-4e65-a657-bfa1b5995f71` (Ken) · build `b26bb40c10574e85b599bbfb00cecf8c`

## Reports

1. > "character Faces Profile Right Overwrites Profile Left and vice versa"

   Asked what they saw, the operator chose: **one card shows the other's image.**
2. Screenshot of the same build: **Profile left** card reading `Source: waiting for the accepted Three-quarter
   left view`, `Status: NotStarted`, `Attempts on this card: 0` — and directly below it
   `Profile left attempts (1)` with `Attempt 2 · Complete` showing **Profile right's photo**.
3. > "Profile Left upload photo does not work, nothing happens"

## Analysis

### The "wrong image" was a stale attempt list, not a stored mix-up

The data was never swapped: the angle records were keyed by view, and nothing had been written over another
slot (the build had no Profile left record at all).

The panel keeps ONE attempt list (`_angleAttempts` / `_angleAttemptImages`) shared by all four cards, and the
card that renders it is chosen by `view == _selectedAngleView`. `SelectAngleAsync` changed the selection and
then prepared it; when preparation **threw** — which it did for Profile left, because that view demanded an
accepted three-quarter on its side — the catch set a message and returned **without ever reloading the list**.
So the previous card's attempts stayed in the fields and were rendered under the newly selected card, labelled
with the new card's name. The screenshot's own contradiction is the proof: the per-card count (read from the
records) said **0**, while the block fed by the leaked list said **1**.

The "From app" / upload path had a second way into the same state: it set `_selectedAngleView` only after a
successful upload, so a refused upload left the previous card selected *and* the previous card's attempts
on screen.

### The upload could not work, and said nothing

`UploadAsync` resolved the view's source through `ResolveSource`, which **threw** for a profile whose side's
three-quarter was not accepted yet:

```
Accept the ThreeQuarterLeft angle before creating ProfileLeft.
```

So the file input did nothing. The refusal went to `_anglesMessage`, the panel's single alert **above** the
card grid — off-screen while the operator is looking at the cards. The card itself showed no error, which is
why the report is "nothing happens".

That prerequisite is only meaningful for *deriving* an image. An upload is supplied by the operator, and the
card has always offered an upload — so refusing it made the card a dead end.

## Resolution

1. **Ownership of the attempt list** — `_angleAttemptsView` records which view the list was read for; the block
   renders only when `view == _selectedAngleView && _angleAttemptsView == view`. `SelectAngleAsync` clears the
   list, the attempt images and the owner **before its first await**, so a failed preparation can never leave
   another card's attempts (or its picture) on screen. The refresh records the owner it read for.
2. **A profile falls back to the canonical front** — `ResolveSource` prefers the accepted three-quarter on the
   view's side and falls back to the approved canonical front. Upload *and* the prepared edit therefore work
   before the sibling view is accepted; the chain is still the preferred path. The card's "waiting for the
   accepted … view" wording became false and now reads "waiting for the approved canonical front" (the only
   thing a card can actually be waiting for).
3. **Failures are reported on the card** — `_angleCardErrors` keyed by view, set by the upload, the in-app pick
   and the accept handlers, cleared on success, rendered inside the card. The panel alert stays as the summary.
4. **Batch stamping of derived images** (from the first pass, still valid): crop/enhance carry the card's batch
   instead of the source's own, and `RecordResultAsync` refuses an image stamped with another view's batch.

Also fixed on the same panel: the default prompt a card is seeded with was chosen by family truthiness, so
Profile right was seeded with "nose points toward the LEFT side of the image" until its persisted template
resolved. It is now `DefaultPrompt(view)`, per view.

## Verification

New tests:

- `CharacterStudioFacesContractTests.PanelC_ShowsAnAttemptListOnlyForTheViewItWasLoadedFor` — the list is
  cleared before `PrepareAsync` and rendering requires the owner to match.
- `CharacterStudioFacesContractTests.PanelC_ReportsACardsOwnFailureOnTheCard`.
- `CharacterStudioFacesContractTests.PanelC_DoesNotClaimACardWaitsOnASiblingView`.
- `CharacterIdentityAnglesDirectionGateTests.ProfileUpload_WithoutAnAcceptedThreeQuarter_FallsBackToTheCanonicalFront`
  and `…ProfileUpload_PrefersTheAcceptedThreeQuarterOnItsSide`.
- `CharacterStudioFacesContractTests.PanelC_SeedsEachViewsPromptWithItsOwnSide`.
- First pass: `SceneAssetImageEditRunCutoverTests` ×3, `RecordResult_…` ×2, `ImageEditWorkspaceContractTests ×1`.

Runs: targeted **64 passed / 0 failed**; broader
`CharacterIdentity|SceneAsset|ImageEdit|MediaEdit|CharacterStudio|Reference` → **1052 passed / 2 skipped / 0 failed**.

Published with `helpers/publish-and-run.ps1 -Background` (release `20261111-223659`, PID 37256) and verified:
`GET /characters/51923303-…` → 200.

## Second report (same day, 23:0x) — the recorded front candidate was deleted

> "I need to be able to UnDo what has been set as the Canonical Front Face and be allowed to choose another"

The operator deleted the image the Front step had recorded (`5b0d5e2f`). Three consequences, all dead ends:

1. **"Use this" refused the chosen image.** `SetCanonicalFrontAsync` walked the image's descent to the Front
   artifact and threw when it could not: *"…was produced from a file with checksum 'A7E989AB…', which is not an
   image of front asset '613f5dfa…'"* — because the intermediate image the edit came from had also been deleted.
2. **The anchor itself was gone**, so Panel A reported "the front this build recorded is no longer in this pack".
3. **Approval was a one-way door**: nothing could clear a canonical front.

Resolution:

- `ClearCanonicalFrontAsync` (new) — removes the canonical pointer, returns every step after Validate to
  `NotStarted`, deletes the build's angle records and attempts, and returns the build to the first of those steps.
  The UI offers it as a two-click "Undo canonical front" in Panel B's header, because it is destructive.
- `SetCanonicalFrontAsync` — changing an existing canonical front is now a RESET of what that front produced (the
  same steps and angles), and the page reports how many views were reset.
- **A deleted recorded front is repaired, not fatal**: when the Front step's output no longer exists, the approved
  image becomes the recorded front (a log line records the repair).
- **An unverifiable descent is accepted**: the walk returns the reason instead of throwing; no pipeline step is
  claimed, and the image's own record carries `LineageNote`, which the panel renders as "descent unverified".

## Third report (same day, 23:2x) — "remove all the barriers"

> "I deleted the original uploaded image… remove all the barriers to just upload or create new images and approve
> them to be promoted to the Pack… the Use This button does not do anything"

The lineage refusal was one barrier; the promotion gates were the next: the Validate eye gate
(`Fail · irisDy -3.04%` on the very image being chosen), the re-checked direction, the sharpness floor, and the
requirement that every view carry an `AcceptedAttemptId`.

Promotion readiness now separates the two questions:

- **`BlockingReasons` — only what makes promotion IMPOSSIBLE**: no canonical front, a canonical front whose file
  was deleted, or a view with no accepted image (or an accepted image that was deleted). Every one of those names
  the exact remedy.
- **`Warnings` — everything the pipeline measured** (eye gate, direction, sharpness, a view with no recorded
  attempt, a stale step row) is reported as "Noted, not blocking" and never disables the button.

The eight gate tests were rewritten to assert the new contract (e.g. `Readiness_ReportsABlurryFront_WithoutBlockingPromotion`,
`…ReportsAWrongFacingView_WithoutBlockingPromotion`, `…ReportsAFailedValidateGate_WithoutBlockingPromotion`), plus new
`CharacterIdentityBuildServiceTests` coverage for undo, for a switch resetting the angles, for a deleted recorded front
being re-pointed, and for an unverifiable descent recording no step.

Runs after the third round: `CharacterIdentity|CharacterStudio|SceneAsset|ImageEdit` → **523 passed / 1 skipped /
0 failed**. Published as release `20261111-232535` (PID 38432) and verified `GET /characters/51923303-…` → 200; the
release assembly was confirmed to contain the new markup and the front-repair log line.

## Not changed

- The scene-image store's crop/enhance are keyed by `SessionId` and resolve results by session, so the angle-batch
  hole does not exist there.
- The BODY build's promotion gates (`GetBodyReadinessAsync`) were left alone: the operator's request was about the
  face build, and the body matrix has its own readiness contract.
