# 092 — "The prompt could not be drafted": the instruction taught the compiler the words it forbade

**Session:** 2026-11-11 · **State:** implemented, build green, wardrobe suites 79 passed, full suite 6344 passed / 1
pre-existing unrelated failure (`RolePlayNoFallbackGuardTests` on the untracked `Editing/DisplayedImageSize.cs` from
other work in this tree)
**Scope:** the wardrobe-item prompt compiler — its instruction text, its guard, and what the compile job does with a
draft that names something absent.
**Related:** 086 (prompt-compiler refusal), B-134 (wardrobe), `scene-image-prompt-compiler-standards` §3.2.

---

## Report

Operator, in a character's Wardrobe tab while adding a "Jean T-Shirt", on
`/characters/51923303-fe6a-4e65-a657-bfa1b5995f71`:

> "The prompt could not be drafted: The compiled prompt names 'props', which the reference photograph does not contain.
> Excluding it does not work here: this model is given no negative prompt, so a negated noun is simply that noun.
> Regenerate the prompt, or edit it so it describes only the garment and the surface it lies on."

Regenerating does not help (it is the same instruction), and there is nothing to edit — the guard throws before any
prompt is stored. The row was left `Failed` at `2026-11-12T04:44:47Z`:

| image | asset | status | error |
|---|---|---|---|
| `b50ac897…` | `035f7c56…` "Jean T-Shirt" (Wardrobe) | Failed | names 'props' (full message above) |

## Analysis

The compiler is `NaturalLanguageWardrobeItemPromptCompiler`; the drafting model is
`FunctionModelDefaults[RolePlaySceneImagePreprocessor]` → **`huihui-qwen3.5-9b-abliterated`** (local LM Studio,
temperature 0.3, `max_tokens` 2048, thinking control on → `reasoning_effort: "none"`).

### 1. The instruction demonstrated the exclusions it forbids

The system prompt's affirmative rule read:

> WRITE AFFIRMATIVELY. … Never phrase anything as an exclusion - **not "no person", not "without a hanger", not
> "no props"** … delete the whole clause instead …

The guard (`ForbiddenSubject`) refuses `person|…|hanger|prop|props|…` in the OUTPUT. So the instruction and the
enforcement disagreed: the text that says "never name these" named three of them, and a 9B model reproduces the
phrases it is shown.

Reproduced by POSTing the compiler's exact system+user messages to the LAN LM Studio box
(`http://192.168.0.192:1234/v1/chat/completions`) with the app's own settings — item "a jean t-shirt":

| draft | verdict |
|---|---|
| 1 | ok |
| 2 | `torso` — "Sharp focus locks onto the center of the **torso**" |
| 3 | `props` — "…without any **hangers** or **props** interrupting the view" |

**2 of 3 refused**, and draft 3's clause is the instruction's own example list read back verbatim. That is the live
failure, and it is not bad luck: it is most of the failure rate.

### 2. A wording slip was fatal to the operator's action

`ParseOutput` threw, `WardrobeItemPromptGenerationJobHandler` wrote the row `Failed` and rethrew. The panel showed the
message with no way forward: the prompt box is cleared when drafting starts, so "edit the prompt" referred to text the
operator could not see, and the only escape was to type a whole reference prompt by hand.

The repo's own scene-prompt path already solves this shape of problem with bounded corrective passes
(`SceneImagePromptGenerationJobHandler.GenerateWithContractAsync`: up to three, then refuse naming the fault). The
wardrobe path had none.

## Resolution

### A. The instruction names nothing absent

`SystemPrompt` rewritten so that the rule is stated without a single example noun: the frame's inventory is the
garment, its parts, the surface, the light and the camera; anything not about one of those is deleted, not qualified.
No `person`, `model`, `hanger`, `prop`, `torso` or `face` appears anywhere in it.

Measured after the rewrite, ten garments (t-shirt, one-piece swimsuit, sundress, women's boxer shorts, satin slip
dress, linen shirt, pleated midi skirt, leather biker jacket, denim miniskirt, men's swim shorts), same model and
settings:

| draft set | refused |
|---|---|
| old instruction, 3 drafts | **2** |
| new instruction, 30 drafts | **3**, every one of them `torso` |

Nothing quoted the instruction back any more. The residue is the model's own habit — a garment "has" a torso to
describe seams against — and it is concentrated on one-piece swimsuits. The final ten-garment run passed 10/10 first
time.

### B. A slip is re-requested, not reported

`DraftPromptAsync` drafts up to **three** times. On `WardrobeItemPromptNamesSomethingAbsentException` it re-sends the
same system prompt with a positive CORRECTION appended to the user message: the garment is a sewn, empty object; name
its own parts (front panel, bodice, hem, leg opening, strap) and say what the light does there. The correction never
names the word that slipped and never says "do not describe X" — a substitution is what the draft needs, and naming the
word would re-teach it. A draft that is still wrong on the third attempt fails the row with the message, and the
wardrobe panel now says the other way out: write the prompt in the box and press "Render image".

### C. The exception is a type, and the guard is exposed to its own tests

`WardrobeItemPromptNamesSomethingAbsentException` (still an `InvalidOperationException`) carries `Subject`, which is
what the retry logs. `TryFindAbsentSubject` is `internal` so
`BuildMessages_TheInstructionNamesNothingAbsent` can hold the INSTRUCTION to the rule the draft is held to — the two
disagreeing is the defect this incident is.

## Evidence

- `dotnet build DreamGenClone.Tests` — 0 errors.
- `Wardrobe*` suites on the final source — **79 passed / 0 failed**, including the two new handler tests (a slip is
  re-requested and the clean draft is stored; three slips fail the row) and the instruction guard.
- Full suite (`tools/run-tests.ps1 -Group all`) — **6344 passed / 1 failed**, the failure being
  `RolePlayNoFallbackGuardTests.LegacyFolders_MatchTheDebtList` on `Editing/DisplayedImageSize.cs`, an untracked file
  from other work in this tree; it is not touched by this change and was already failing. The run also reported the
  test host crashing on `DRAMA-JRN-001` after the summary was printed.
- Live drafting measurements: 3 drafts with the old instruction (2 refused), 30 drafts with the new instruction
  (3 refused, all `torso`), all against the production compiler model and settings.

## Files

- `DreamGenClone.Web/Application/RolePlay/WardrobeItemPromptCompilers.cs` — new `SystemPrompt`, `TryFindAbsentSubject`,
  `WardrobeItemPromptNamesSomethingAbsentException`, message now names the way out.
- `DreamGenClone.Web/Application/RolePlay/WardrobeItemPromptGenerationJobHandler.cs` — `DraftPromptAsync`,
  `MaxDraftAttempts`, `CorrectiveInstruction`.
- `DreamGenClone.Web/Components/Assets/CharacterWardrobePanel.razor` — a failed draft says the hand-written path exists.
- Tests: `WardrobeItemPromptCompilerTests`, `WardrobeItemServiceTests` (+ `ScriptedCompletionClient`).

## Left open

- The running app is a published release (`artifacts/runtime/web/20261112-000244`), so these changes need
  `helpers/publish-and-run.ps1` to take effect.
- `torso` remains the characteristic slip on one-piece swimsuits; three attempts make it rare, not impossible. A
  corrective pass that could SEE the rejected draft would target it better, but the completion contract has no
  multi-turn message here.
- The same instruction-echo hazard applies to every compiler prompt that demonstrates an exclusion. This one is fixed;
  the others were not audited.
