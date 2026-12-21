# F-009 - Declared style contract delivered late (sultry unkept s1–s3, dormant s10)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 1–5, 10 (watch items) | Status: classified — BY DESIGN (closed per operator, 2026-11-29 00:51)

## Prose evidence (quotes, step numbers)

- Step 1, issue 4: "the sultry material is limited to slivers… the promise needs to start being kept in the next
  step or two. (Watch item, not yet a fault.)"
- Step 2, issue 5: "two steps in, the declared *sultry* style has produced warmth, spark, and innuendo-shaped
  jokes but no sustained sensual register… (Watch item — the garden step is the natural place to begin.)"
- Step 3, issue 2: "The sultry contract is now three steps unkept… If the engine's plan is a long fuse, fine —
  but the fuse needs visible sparking soon, or the declared style reads as false advertising."
- Step 4: "the sultry contract starts being paid at last, in the register of suggestion rather than anatomy."
- Step 10, issue 4: "Sultry contract: dormant again (no heat on stage) — acceptable in a Ken-interiority step,
  but the fire pit must carry the style next."

Pattern: the style arrived only when the beat plan's intensity/rung asked for it (s4 suggestion register, s6–s7
acts). The declared style rides the intensity machinery; it does not shape non-escalation beats.

## Mechanism trace (code + spec citations, probes run)

To trace:

- What the STYLE section actually renders per rung (`DramaScenePromptBuilder.FormatStyle`, `RequireRung`) — is
  the style entry (`style.sultry`) delivered verbatim on every beat, or filtered through the rung's heat
  directives (§11.9: "Rung definitions carry heat directives; per-character voice is stable across rungs")?
- Whether rung-1 beats (s1–s3 social/couple beats) get a style instruction at all, and whether the verifier
  checks style adherence (§13's classes are format/contract/tempo/knowledge — style adherence is the
  `AcceptWithDeviation` class at best).
- Honest possibility: BY DESIGN — the intensity envelope governs heat (§11.9, A-41 "The envelope permits; it
  never commands"), and the prose analyzer's "false advertising" read is an operator conversation about the
  envelope's floor, not a defect.

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

**BY DESIGN** (operator ruling 2026-11-29 00:51: "by design as well, not an issue"). Citations:

- **ARCHITECTURE-V2 §11.9 (A-41):** the intensity rung = f(storylet band, privacy, arousal, intimacy history,
  affect), clamped by the timeframe's ceiling envelope — "**Rung definitions carry heat directives**; per-character
  voice is stable across rungs," and "**The envelope permits; it never commands.**" The sultry register arriving
  with the rungs (s4 suggestion → s6–s7 acts) and resting on rung-1 social beats (s1–s3, s10) is the envelope
  working as specified: the style follows the beat's heat, not the other way round.
- **§13 (policy):** style is the class the seeded configuration deliberately treats as `AcceptWithDeviation` —
  a style miss is not a step-rejecting defect by design.
- The prose analyzer's own record supports the mechanism: the style "started being paid" exactly when the
  contract's rung asked for it (s4), and was "dormant again" in a Ken-interiority beat (s10).

## Blast radius (components, callers, spec sections, migrations, tests)

None — no change.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

**None — BY DESIGN, closed.** If the operator ever wants the declared style to colour low-rung beats sooner,
that is an intensity-envelope/content decision (rung heat directives, §11.9) — recorded here as the only future
lever; not a defect.

## Decision request (what the operator must approve or decide)

None — decided (by design, not an issue).

## Outcome

**Operator ruling, 2026-11-29 00:51: BY DESIGN — not an issue; closed.** The declared style's late/dormant
delivery is the intensity envelope and rung heat directives working as specified (§11.9/A-41, §13).
