# 090 — The region clause was only in the compiler's INPUT, so "the prompt after compiled" still had no rectangle

**Session:** 2026-11-03 · **State:** implemented, build green, targeted suite 126 passed
**Scope:** where the region sentence is appended — the compiler's input message vs the stored compiled prompt / revision.
**Related:** B135-008 N5, CASE-21, 083/085 (the same rectangle as a render seam), 089 (the graph that confines it).

---

## Report

After the first repair (appending the rectangle at the SEND end, in `MediaEditImageEditingJobHandler`), the operator
retested the latest build:

> "the previous change for the region being included in the prompt did not work, i tested latest build, no difference in
> behaviour"

They were looking at **the compiled prompt** — the revision the editor shows before running.

## Analysis

The first repair added `region.ConfinementClause()` to the instruction sent to the editor, and recorded it in
`SentInstructionSnapshot`. That is the right place for the **editor** to always see the rectangle, but it is the wrong
place for the **operator** to see it:

| Where | Turn-1 repair changed it? | What the operator sees |
|---|---|---|
| compiler **input** (`BuildMessages`, N5) | already there | nothing — it is sent to the vision model |
| **compiled prompt** (revision 0, `_editablePrompt`) | **no** | the vision model's own prose |
| sent instruction / `SentInstructionSnapshot` | yes | only in the stored row, not in the editor panel |

So the sentence that was added was invisible in the very surface the report was about. The compiled prompt is the
model's free prose; the rectangle was never appended to it, which is exactly why it "appeared sometimes" — only when
the model happened to restate it.

## Resolution

The rectangle is now the **application's half of the instruction**, appended where the compiled prompt becomes the
revision — the same place and by the same rule as the preservation sentence:

```csharp
// SceneImageEditPromptCompilerBase.NormalizeTerminalState, Ready case
if (region is not null && !result.CompiledPrompt!.Contains(region.ConfinementClause(), StringComparison.Ordinal))
    result.CompiledPrompt = $"{result.CompiledPrompt!.TrimEnd()} {region.ConfinementClause()}";
```

- `Parse` takes the run's `MediaEditRegionOperation? region` (interface updated), and the three compilation job
  handlers pass the one they already deserialize from `attempt.RegionJson`.
- The append is **idempotent**: a model answer that already carries the exact clause is not doubled.
- The send-time append in `MediaEditImageEditingJobHandler` is now idempotent too (`Contains` guard). It remains as the
  fallback for a preset/multi-angle run (which assemble their own instruction without compiling) or a region queued
  against an older prompt; for a compiled run the revision already carries the clause, so the editor sees it once.

The order on a compiled region run is now: **model's change prose → the rectangle sentence → preservation sentence**
(the 2.1 compiler opts into the latter). The operator reads exactly what the editor will execute, and a region run can
no longer be mistaken for a whole-frame one from the prompt alone.

## Evidence

- **The surfaces:** `ImageEditWorkspace.razor` sets `_editablePrompt = latestRevision.Prompt`, so only the revision is
  what the operator reads as "the prompt after compiled".
- **Tests** (`DreamGenClone.Tests/RolePlay`, filter
  `EditPromptCompiler|EditCompilationJob|MediaEditCompilationServiceTests|MediaEditImageEditingJobHandlerTests|
  SceneImageEditPromptCompilerResolverTests` → **126 passed / 0 failed**):
  - `Parse_WithARegion_AppendsTheConfinementClauseToTheCompiledPrompt` — the revision carries the rectangle and its
    percent geometry, in front of the preservation sentence.
  - `Parse_WithARegion_AppendsTheClauseOnceEvenWhenTheModelMentionedIt` — idempotent.
  - `Parse_WithoutARegion_LeavesTheCompiledPromptUnchanged` — a whole-frame run is untouched.
  - `MediaEditImageEditingJobHandlerTests.MaskedRegionRun_ThroughTheRealWriter_ResolvesTheCompiledPrompt` — the editor
    and `SentInstructionSnapshot` both carry the clause, exactly once.

## Left open

The rectangle in the compiled prompt is a **statement**, not the confinement itself: the mask (089) is what pins the
pixels outside it. If the operator edits the revision and deletes the sentence, the run still confines by the mask —
the prompt and the mask can disagree in that direction, and only the operator's edit can cause it. That is deliberate:
the revision is the operator's text.

## Files

- `DreamGenClone.Web/Application/RolePlay/ISceneImageEditPromptCompiler.cs` — `Parse` takes the region.
- `DreamGenClone.Web/Application/RolePlay/SceneImageEditPromptCompilerBase.cs` — the append in `NormalizeTerminalState`.
- `DreamGenClone.Web/Application/RolePlay/SceneImageEditCompilationJobHandler.cs`,
  `SceneAssetImageEditCompilationJobHandler.cs`, `Editing/MediaEditCompilationJobHandler.cs` — pass `region` to `Parse`.
- `DreamGenClone.Web/Application/RolePlay/Editing/MediaEditImageEditingJobHandler.cs` — the send-time append is
  idempotent.
- `DreamGenClone.Tests/RolePlay/QwenSceneImageEditPromptCompilerTests.cs` — the three new pins.
