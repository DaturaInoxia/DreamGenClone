# D-618 — the watcher's view filter: withhold the close-up detail his vantage does not supply

**Status: plan, 2026-12-30, no code.** This document plans the fix for the cock-recall defect found on session
`2c011991-8cfb-467b-acdc-40ef82a18945` step 11. Tags: `[code]` (read in the implementation), `[journal]` (queried
from the session DB), `[inference]` (unverified — never cite as evidence).

**Read with:** `D316-WATCHER-POV-HANDOFF.md` (the watcher's POV and covert channel), `ContractBuilder.cs`
(the vantage clause and the render prompt), `ENCOUNTER-ENGINE-REFERENCE.md` (the render/verify pipeline).

## The defect

On step 11 the writer gave Ken a memory of the cock from the previous page — "I know that cock; I had it in my eyes
a minute ago, lying up his belly wet and shining" — which is knowledge outside his back-wall vantage. The verifier
flagged it `knowledgeOutsideView` (Perception class, blocking) and forced a re-render. `[journal: step 11 attempt 1
round 2]`

The cause is not the model and not the verifier. The writer is handed the **whole** previous page in its context,
including the cock-on-the-belly detail, and the vantage clause then tells it not to import anything his seat does not
supply. "Do not import X" only works if the model is not looking at X; when X sits in the context window the
instruction fights the data, and the model loses about as often as it wins. That is why the recall happened on one
render and not the next — not a rule the model learned, but a coin-flip on whether the in-context detail or the
ignore-instruction won that pass. `[inference]`

## The fix

Filter what the page contributes to **his** view. The watcher still needs the page — it is what tells him where each
body is, what the act is, and the staging — but he should not be handed the close-up body detail his vantage does not
reach. Give him the staging, the positions and the act; withhold the close-up detail that is outside his sightline.
Then "do not import" has nothing to fight, and the recall cannot happen because the detail is not there to recall.

The page stays; only the excluded detail is kept out of his copy of it. This is not a second encounter: the filter
removes only the one class of detail the watcher cannot see, not the encounter itself. He still gets the same act,
the same positions, the same room, the same bodies and where they are. Two encounters would only appear if the filter
cut so deep that the watcher's view stopped matching the scene — the opposite of what we want, and the reason the
filter must be narrow.

## The design

The watcher's render context should carry:

- **Keep:** the staging (where each body is now), the act (what is happening), the positions, the room, the vantage
  itself (the hiding place and what it shows).
- **Withhold:** the close-up body detail that his vantage does not supply — the cock-on-the-belly, the wet-and-shining
  detail, any close-up of a body part that is not visible through his gaps.

The filter is applied to the **previous page's content** as it is passed into the watcher's render context. The main
scene's context is untouched.

## The implementation

1. **Locate the watcher's render context.** The watcher's render is built from the contract, the scene context and the
   previous page's content. The previous page's content is the source of the excluded detail. `[code: the render
   prompt construction in the orchestrator / prompt builder]`
2. **Filter the previous page's content for the watcher.** When building the watcher's render context, remove the
   close-up body detail that his vantage does not supply. The filter is narrow: it removes the close-up detail, not
   the staging, the act, the positions or the room.
3. **Keep the vantage clause.** The vantage clause ("The limit on his sight is his hiding place: … He is OUTSIDE the
   room …") stays, because it states the seat and the limit. With the excluded detail gone from the context, the
   clause's "do not import" instruction has nothing to fight.
4. **Leave the main scene untouched.** The filter applies only to the watcher's copy of the page; the main scene's
   context carries the full page.

## The risks

- **Over-filtering.** If the filter strips the act or the positions, the watcher would be rendering a different scene
  and the two would diverge. The filter must be narrow: remove the close-up detail, keep the staging and the act.
- **Under-filtering.** If the filter leaves the cock detail in, the recall can still happen. The filter must remove
  the close-up body detail that is outside the watcher's sightline.
- **The filter is content-specific.** The close-up detail that is excluded depends on the act and the vantage. The
  filter must know what the watcher's vantage supplies and what it does not, so it can remove only the excluded
  detail.

## The tests

- A targeted test that builds the watcher's render context and asserts the close-up body detail is absent while the
  staging, the act and the positions are present.
- A targeted test that asserts the main scene's context still carries the full page.
- A night acceptance: a watcher beat where the previous page carries a close-up body detail, and the watcher's render
  does not recall it.

## The open questions

- **What exactly is "the close-up body detail that his vantage does not supply"?** The filter needs a rule for what
  is excluded. Is it every body part not visible through the gaps, or a specific list of close-up details?
- **Where is the watcher's render context built?** The filter must be applied at the point where the previous page's
  content is passed into the watcher's render context.
- **Does the filter apply to the whole previous page or only to the parts that are close-up?** The filter must be
  narrow enough to keep the staging and the act.
