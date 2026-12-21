# 092 — "Trying to generate clothed front" got the extended-view position-key error

**Status:** Fixed (code + tests green; published and restarted on `http://localhost:5177`)
**Date:** 2026-11-12
**Character:** `51923303-fe6a-4e65-a657-bfa1b5995f71` (Ken) · body build `adcda032a8314ee4a6b7af154888b5da`
**Items:** B-122 E-2

## Reports

> "just trying to generate clothed front getting error **An extended view needs a position key (for example
> 'standing'). Without it the request has no identity, so nothing was started.** I am not trying to create an
> extended view"

> "clicking Generate DOES NOTHING"

## Analysis

The error text came from `BodyViewsPanel`'s extended-view form, and that form's **Generate button could never start
anything** — in either state:

- **No position key** → the panel refused before calling anything: *"An extended view needs a position key…"* (the
  reported message).
- **With a position key** → it called `BodyService.GenerateAsync`, which refuses every extended key by design:
  *"…is an extended view, which is produced as an edit of an accepted view, so it is not generated from scratch. Use
  'Edit from accepted source' for it."* An extended view is an **edit of the accepted front**, and that action was only
  reachable through "Open actions" — which opened a row that the panel never rendered (it iterated canonical slots
  only).

So an operator asking for an ordinary Clothed Front, and finding "Generate" in the extended form (identical label,
`State: Clothed`, sitting directly under the selected view), was told an extended view needed a position key — and
every subsequent click on that button produced another refusal. That is the "clicking Generate does nothing".

Two further facts made the same click look like a dead row:

1. **The row's own Generate is fine.** Live check: clicking it submits and the panel goes `Rendering` →
   `Complete` with the image (`Render submitted for Clothed:Front at 1024x1536`), so the canonical path was never the
   broken one.
2. **A Complete view whose image was deleted showed no picture and no warning.** The deleted-artifact warning was
   gated on `Status == Pending`, so a Complete/Accepted row pointing at a deleted image rendered as `Complete` with an
   empty preview and `Candidates (0 of 0)` — indistinguishable from "the render did nothing". This build's Clothed
   Front was in exactly that state before the verification render (`71d7665a…` had been deleted).

## Resolution

- **The extended form is only the extended request.** With a canonical slot selected it starts collapsed, is titled
  **"Other angle — extended view"**, and says *"not the Clothed Front above"*. The page therefore has exactly one
  generator for the selected view.
- **Its primary action is the real operation**: `EditFromAcceptedSourceAsync` (an edit of the accepted front), labelled
  **Generate extended view** — not `GenerateAsync`, which refuses every extended key.
- **Prerequisites are stated before the click**: model + size set, a position key, and an **accepted** front of that
  state. The button is disabled with the reason inline; refusals are shown inside the form, never as the panel-level
  alert that belongs to the selected view.
- **Extended views get their own rows**: status, image, edit instruction, and their actions (generate from accepted
  source / accept / quality / review deck), so a request that WAS started has somewhere to appear.
- **The extended edit instruction now names its request**: the seeded template says "the requested rotation and body
  position" and named neither, so every extended view asked for the same unnamed rotation. The operator's rotation and
  position are appended to the resolved instruction.
- **A missing artifact is named on every row**, not only while Pending: *"This view points at an image that no longer
  exists — it was deleted after the view recorded it, so the row has no picture to show. Render it again."*
- Row messages are no longer mirrored under the extended form when a slot is selected (that mirroring is what put a
  canonical outcome under the extended heading).

## Verification

- Targeted tests: **171 passed / 0 failed** (`~CharacterIdentityBody|~BodyView|~CharacterStudio|~InAppImagePicker|~BodyNav`),
  including new contracts: the extended form calls the edit path and never `GenerateAsync`, its requirements are stated
  before the click, it is collapsed behind "Other angle — extended view", its refusals stay in the form, a missing
  artifact is named for every status, and the extended instruction names rotation + position.
- Live (headless browser, published release): the extended form opens collapsed with "not the Clothed Front above";
  its Generate is disabled — first for a missing position key, then with *"An extended view is an edit of the accepted
  Clothed Front, and that front is at 'Review'. Accept the Clothed Front first."*
- Live end-to-end: one **Clothed Front** render was submitted through the row's own Generate and completed
  (`d8359541c639497bb12de791bc1496a1`, Qwen-Image-2.1 Noct Q). The row now shows that image and `Candidates (1 of 1)`;
  the operator can replace it by rendering again.

## Not changed / still open

- The Clothed Front prompt rendered an effectively nude figure (the same prompt-fidelity observation as note 064:
  "Wearing casual and comfortable…" did not produce clothing). That is a prompt/model-fidelity question for the body
  set, not the panel wiring.
- An extended view still requires its state's front to be **accepted**; that prerequisite is now stated in the form
  rather than discovered by clicking.
