# drama-v1 (B-178, S1)

The V1 Wizard-of-Oz experiment: before any Drama Engine code exists, measure whether the production renderer model
(DeepSeek flash, via `AppFunction.RolePlayGeneration`) obeys engine-decided outcomes, channelled output, view-scoped
knowledge, and stop/tempo constraints.

## Fixtures

`fixtures/*.json` — six cases from "The Party" (3 situations x 2 decided outcomes):

- `covert-touch/not-noticed`, `covert-touch/noticed`
- `kiss/accepted`, `kiss/refused`
- `alibi/believed`, `alibi/doubted`

Each case carries per-position hand-built prompts (system + user) in the ARCHITECTURE-V2 section 12.3 order, a contract
(must-include / must-not / stop condition / word target / covert action ids), and per-position leak terms — facts that
position's agent does NOT know, so they must never appear in its own prompt or output. The channel format is
`<public>`, `<covert id="…">`, `<private>`.

## Prompts

`prompts/judge.md` — returns `{"rubricId", "verdict", "evidence"}` per rubric item.
`prompts/repair.md` — re-renders a failing position with the violations quoted.

## Rules

- No arc-direction language (A-43); the decided outcome is stated as something happening now, not "build toward".
- View-scoped history: a position's prompt contains only what that agent perceived.
- Live runs happen only on the operator's main machine (O-17). No Python, so no requirements file.

## Review

The six prompts are hand-built evidence material. Architect-level review of the six prompts is **pending**; the fixture
loader (`V1FixtureLoader`) and `V1FixtureTests` enforce schema validity and the no-leak-in-own-prompt rule.
