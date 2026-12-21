# F-005 - Prose tics: certified laugh, Ken idle-stance stock phrase, verbatim phrase reuse

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 1–10 (repetition watch) | Status: stub — investigating

## Prose evidence (quotes, step numbers)

ARC CHECKPOINT 1, ranked systemic finding 5: "Tics — laugh-qualifier (6 of 9), Ken stance stock-phrase, verbatim
phrase reuse (some load-bearing, some leaks)."

- **Certified laugh/voice:** one per step in 6 of 9 steps — s3 "a real laugh, not the party one"; s6 "this time it
  was not wrong"; s9 "an edge of a laugh in it that did not quite land". Repetition watch: "Laugh/voice-qualifier:
  ABSENT in s10 (rested two of the last three steps)."
- **Ken idle-stance stock phrase:** s4 "stood with his hands loose at his sides" — verbatim the same posture
  sentence as s2. "The tic swapped from pockets to sides but kept its once-per-step slot" (s4 notes, issue 5);
  s1 "Ken put his hands in his pockets" twice.
- **Verbatim reuse:** s2 "ice going wet" twice in one step; cross-session verbatims ("Becky laughed at that, a
  real one", "He said it plainly, without X" — s1 generator observations, see F-012). Load-bearing reuse is NOT a
  finding (the "You're a lot, Dean" migration, s5 notes: "the same words, new weight"; the sixteen-minutes runner;
  "like a coat rack" rhyming with s1's coat comedy) — the leaks are.
- **The worst leak — the husband's line in the other man's mouth (s7, issue 3):** Dean: **"Nobody needs you till
  morning"** — Ken said "nobody needs me till morning" in s2. "If this is Dean deliberately wielding the
  husband's license, it's the darkest line in the session and needs one beat of Becky registering it; as written
  it reads like an untracked phrase leak, consistent with the engine's verbatim-reuse habit."
- **Within-step repetitions:** s1's "here/staying" riff "traded three times; the charm thins on the third pass. A
  15–20% trim of the mid-step would tighten this"; s1's brief POV dips into both heads ("acceptable in this
  genre, worth watching" — kept as a watch item).

## Mechanism trace (code + spec citations, probes run)

To trace (per the kickoff's suspected area — prompt construction, repetition suppression, model sampling):

- Does any prompt section or style entry carry anti-repetition instructions (the s10 rest suggests sampler or
  context variance rather than an engine rule)?
- Is there any repetition-suppression mechanism in the engine (D-062 closed a verbatim-copy check between
  consecutive same-room beats: "longest shared word-runs between consecutive same-room beats are 5 / 8 / 5" — that
  is a DETECTION proof, not suppression)?
- Model sampling behavior: temperature 0.7 / topP 0.9 seen in the s6 request tail (P8) — per-position and
  per-role settings may differ; check DramaLlmCalls request parameters across steps/roles.
- Cross-session convergence (the s1 generator observations) suggests shared rails (premise text, prologue
  template) — separate concern from within-session tics but same mechanism family.

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Not yet classified — stub.

## Blast radius (components, callers, spec sections, migrations, tests)

Not yet established — stub.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not yet routed — stub.

## Decision request (what the operator must approve or decide)

None yet — investigation pending.

## Outcome

(filled after the operator decides; forward-only — never delete history)
