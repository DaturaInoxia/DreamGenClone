---
applyTo: '**/*.razor'
description: 'Blazor Server free-text boxes: why the caret jumps to the end while typing ("the cursor jumps while I type"), the CommittedTextInput rule, how to find remaining offenders with one command, and the exact conversion checklist. Read before binding any <textarea> or text <input>, or when asked to fix a prompt/search/notes box that loses the caret.'
---

# Text boxes must not be interrupted while typing (DreamGenClone)

## The symptom, in the operator's words

> "when i try editing a prompt in the production composition ... the Cursor will JUMP to the end of the Prompt Text
> box while I am in the middle of typing, there is something running on a timer that must be refreshing or refocusing,
> it needs to NOT interept the user typing into text boxes." — operator, 2026-11-19

The report is accurate about the *effect* and about the *trigger* (a poll), but there is **no `focus()` call and no
JS timer** behind it. Verified 2026-11-19: `wwwroot/js` contains no `focus()` / `setSelectionRange`. Do not chase a
JavaScript culprit.

## What is actually happening

This is Blazor Server, so the DOM is a projection of the server's render tree, written back after every render.

1. A box bound as `value="@field" @oninput="…field = …"` (or `@bind:event="oninput"`) sends **every keystroke** to the
   server and re-renders on each one.
2. The server's `field` is the last **processed** keystroke — always slightly behind what the operator can see on
   screen while a round trip is in flight.
3. Every render writes the render tree's value into the element whenever that value **changed since the previous
   render** — which, for a per-keystroke binding, is every keystroke.
4. So when a render lands while the operator is typing, the box is set to an **older** string: the text is truncated at
   that point and the **caret is thrown to the end**, so the next characters land after the insertion point instead of
   at it.

Any render can do this. What makes it routine is a **periodic poll**: a long-running page re-renders every 2 seconds
while a job is in flight, so the stale write happens constantly while the operator types. That is why the report blames
"something on a timer" — the timer is real, the binding is the cause.

High-risk surfaces (they poll while work is in flight, so a per-keystroke box WILL be hit):

| surface | timer |
|---|---|
| `Components/Pages/CompositionComposer.razor` | `PeriodicTimer(2s)` |
| `Components/Pages/SceneImageStudio.razor` | `PeriodicTimer(2s)` |
| `Components/Editing/ImageEditWorkspace.razor` | `PeriodicTimer(2s)` |
| `Components/Pages/RolePlayWorkspace.razor` | `PeriodicTimer(2s / 1s)` |
| `Components/Pages/RolePlayDebug.razor` | `PeriodicTimer(2s)` |
| `Components/Pages/ProductionWorkspace.razor` | `System.Threading.Timer` |
| `Components/Pages/AssetStudio.razor`, `AssetStudioView.razor`, `Assets/CharacterWardrobePanel.razor` | `System.Threading.Timer` |

A page without a poll is not automatically safe: any unrelated render (a debounced save, a compile finishing, a model
change) can be the render that writes the stale value.

## The rule

**Free-text boxes draw committed text through `CommittedTextInput`.** It already exists — do not invent another box:

- component: `DreamGenClone.Web/Components/Shared/CommittedTextInput.razor`
- rule: `DreamGenClone.Web/Application/TextEntry/CommittedTextState.cs`

It splits the two things a text box needs:

- **`Live`** — the host's value. Adopted into the box only when it is something the operator did **not** type (a seed,
  a draft load, a compiled prompt, a clear).
- **`LiveChanged`** — every keystroke. Update the host field here so counters, previews, gates and draft saves stay
  live.
- **`Committed`** — blur or Enter only. Use it for work that must not run per keystroke (DB writes, parsing).
- `Multiline="true"` draws a `<textarea>`; `id`, `class`, `rows`, `placeholder`, `disabled`, `@onkeydown` and every
  other attribute pass through. **Do not also write `value`, `@oninput` or `@onchange` at the call site** — those
  belong to the component, and an element cannot carry the same attribute twice.

Because the box *draws* only committed text, a render can never write a stale value into a box someone is typing in. The
host value still moves on every keystroke, so nothing that reads it goes stale.

```razor
<CommittedTextInput Multiline="true" class="form-control font-monospace" rows="8"
                    Live="@PromptText" LiveChanged="OnCompiledPromptChanged"
                    placeholder="…" />
```

```csharp
private void OnCompiledPromptChanged(string? text) => PromptText = text ?? string.Empty;
```

### Bindings this rule forbids on a text box

| binding | verdict |
|---|---|
| `value="@field" @oninput="…"` | **forbidden** — the 2026-11-19 failure |
| `@bind="field" @bind:event="oninput"` | **forbidden** — same failure, different syntax |
| `@bind:get` / `@bind:set` with a per-keystroke `set` | **forbidden** — same failure |
| `@bind="field"` (commit on change) | usually safe, but **verify** that no poll/refresh replaces the field while typing; when in doubt use `CommittedTextInput` |

Range sliders, checkboxes and radios with `@bind:event="oninput"` are a different question (no caret) — leave them.

## Converting a box — checklist

1. **Read the whole `.razor` file** (see `razor-editing.instructions.md`) and find every writer of the field: the
   initial load, the poll/timer, a compile finishing, a "reload"/"reset"/"clear" command.
2. Add a `LiveChanged` handler that assigns the host field — and carries over anything the old `@bind:after` did
   (a debounced save, a lookup).
3. Point `Live` at the host field (or the getter the old binding read).
4. Make every live reader read the **host** value: a Submit button, a word count, a preview, a blocked reason.
5. **Watch for a fallback value.** If the host property falls back to something else when the field is empty (e.g. "an
   empty override still sends the generated preview"), give the box its own drawn text — see `FinalPromptBoxText` vs
   `GeneratedPromptPreview` in `CompositionComposer.razor` (2026-11-19). Otherwise clearing the box to retype gets the
   fallback swapped back in and the component adopts a value the field does not hold.
6. Add or extend a contract test that asserts the box is `CommittedTextInput` — see
   `DreamGenClone.Tests/RolePlay/CompositionComposerTypingContractTests.cs` and
   `SceneImageStudioUiContractTests.EditIterateWorkbench_ForwardsBoundFieldsToItsParent`.
7. Verify: build, then type in the middle of the box **while a job is running** on that page (or while any render
   source is active) and confirm the text is not truncated and the caret stays put.

## Finding remaining offenders

From the repo root (read-only):

```powershell
# Worst: per-keystroke two-way binds
Get-ChildItem DreamGenClone.Web\Components -Recurse -Filter *.razor |
  Select-String -Pattern '@bind:event="oninput"'

# Same failure, other shape: value + @oninput
Get-ChildItem DreamGenClone.Web\Components -Recurse -Filter *.razor |
  Select-String -Pattern '@oninput=' | Where-Object { $_.Path -notmatch 'CommittedTextInput' }

# Plain @bind text boxes on polling pages — verify the field is not refreshed mid-typing
Get-ChildItem DreamGenClone.Web\Components -Recurse -Filter *.razor |
  Select-String -Pattern '<textarea[^>]*@bind="'
```

Classify by element: `@oninput` on `<input type="range">`, checkbox, radio or number is a different question; on
`<textarea>`, `type="text"` or `type="search"` it is this bug.

### Dated scan — remaining offenders (2026-11-19)

The Composition Composer was fixed; these are the text boxes that still carry a per-keystroke text binding. Re-run the
commands above rather than trusting this table to stay current.

| file : line | what |
|---|---|
| `Pages/VideoStudio.razor:144` | composition title `<input type="text">` |
| `Pages/VideoStudio.razor:164` | `_style` textarea |
| `Pages/VideoStudio.razor:172` | `_sceneDescription` textarea (the main prompt) |
| `Pages/VideoStudio.razor:396` | `_soundscape` textarea |
| `Pages/VideoStudio.razor:408` | `_music` textarea |
| `Pages/VideoStudio.razor:675` | `_manualPrompt` textarea |
| `Shared/Drama/CelExpressionEditor.razor:22` | CEL textarea, `@oninput` |
| `Shared/Drama/DramaCatalogBrowser.razor:12-15` | catalog search `<input type="text">`, `value + @oninput` |
| `Assets/ImageCardList.razor:32-33` | image tag filter `<input type="search">`, `value + @oninput` |
| `Pages/ThemeProfiles.razor:2249,2268`, `Pages/RPThemeDetail.razor:669` | numeric stat inputs, `value + @oninput` (same class, smaller blast radius — number inputs still move the caret) |

Not offenders, recorded so the next scan does not re-open them: `ModelSettingsPanel.razor:34,42` are range sliders;
`Playground.razor:606,609` and `VideoStudio.razor:254,346` commit on `@onchange`.

### Suspect, needs verification (plain `@bind` on a polling page)

`Pages/SceneImageStudio.razor:2263` (`_editablePrompt`), `Pages/ProductionWorkspace.razor:232` (`_reviewNotes`) — if
the page's own load/poll ever re-assigns the field while the operator types, a plain `@bind` box shows the same
truncate-and-jump. Check the writer list before deciding.

## Pages already fixed (worked examples)

- **Composition Composer** — all three prompt boxes (`Pages/CompositionComposer.razor`): the compiled Prompt, the User
  Intent, and "Prompt sent to the model". The last one is the reference example of the *fallback* pitfall
  (`FinalPromptBoxText` vs `GeneratedPromptPreview`).
- **Image Step Composer** prompt-input rows, **Character Studio**, **Pose Author/Tag/Joint** editors,
  **RolePlay Workspace** prompt/rewrite/title boxes, **Asset Studio** and **Asset Studio View** search, **Story Parser**
  editor, **Wardrobe** panel, **Scene Image Studio** step boxes — `CommittedTextInput` is used in 76 places across 29
  components; grep for it and copy the nearest working example. (The `Shared/Drama/*Editor.razor` description boxes are
  `value + @onchange`, i.e. they commit on change and are not this failure; `CelExpressionEditor` is the Drama exception,
  listed above.)

The memory of this failure lives in `CommittedTextInput.razor`'s own header; this file is the map for finding the
remaining boxes and the pitfalls in converting them.
