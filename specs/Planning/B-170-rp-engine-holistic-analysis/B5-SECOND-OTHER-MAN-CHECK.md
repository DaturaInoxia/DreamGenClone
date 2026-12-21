# B5 — the second other man: what the engine can already do (read-only, 2026-12-01)

**The plan step.** `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §4 Phase B, step **B5** (*"can a scenario cast `other2` today (the
pool rule and rival/compete beats exist); does genesis draw a second man's preset/origin/click independently. Scopes
Phase E."*).

**What this is.** A read-only check of the engine and the shipped content at commit `671450d3`, pack `drama-core@1.9.1`.
No code or content was changed; the answers below cite the file and the line.

## Question 1 — can a scenario cast a second other man today?

**Yes, at the engine level.** The pool model is complete and indexed:

- `DramaRoles` (`DreamGenClone.Domain/RolePlay/Drama/DramaRoles.cs`) is the single authority: a cast member whose role is
  `other` or `other<n>` belongs to the pool (`IsOtherMan`, line 30); the binder assigns the **Nth scenario other-man
  character to the Nth slot** (`other`, `other2`, …) **in cast order** (class doc, lines 6–21); a second slot is a
  distinct pool slot and the binder never assigns one agent to two slots; a one-other-man scenario leaves `other2+`
  slots unbound, so those beats are **ineligible, not errors** (line 16).
- The **rivalry beats are already authored for two men**: `rival.one-ups` and `rival.withdraws` initiator/roles are
  `other2` + `other` + `wife` and they read and write `rival-one-up` / `rival-withdraw` / `rival-interrupt` facts
  (`content/drama/Storylet/rival.one-ups.md`, `rival.withdraws.md`).
- The **slot model is tested**: `MultiOtherMenCompleteTests` (header, `DreamGenClone.Tests/RolePlay/Drama/Content/
  MultiOtherMenCompleteTests.cs` lines 15–23) states the claim — "The Party's cast holds two suitors; a storylet's
  `other`/`other2` slots bind whichever eligible man fits (never a fixed id)" — and its fixture (lines 487–491) adds a
  second scenario other man; both men carry the family role `other`, and the **cast order is the slot index**.
- The **operational pattern** is `PacingAcceptanceTests.WithSecondOtherMan`: append a `CastMember` with
  `DramaRoles.Other`, append the pairs (`wife↔Sam`, `husband↔Sam`, `Dean↔Sam`), and a start presence — nothing else.

**No shipped scenario casts one.** The Party's cast is Becky=wife, Dean=other, Ken=husband + four background
(`ScenarioSetup a3f6e87d…`), and the Campground's is Becky/Ken/Dean + two background (`135a9237…`). Both declare exactly
one other man, so `other2` exists in the pack but is never bound in production content.

## Question 2 — does genesis draw the second man's preset / origin / click independently?

**Yes, when the scenario declares him and his pairs. Nothing in genesis hard-codes "the other man" count.**

| input | how genesis draws it | evidence |
|---|---|---|
| **preset** | `BuildAgents` iterates `input.Setup.Cast` and draws a personality + sexual-self preset for every cast member on per-agent seeded streams | `GenesisDraftBuilder.BuildAgents`, `foreach (var member in input.Setup.Cast)` (`GenesisDraftBuilder.cs:267`) |
| **origin** | authored per pair: `ScenarioSetup.pairs[].originTypeId`; genesis copies it into the routed dyad's seed and its backstory facts — a second pair can carry its own or none | `GenesisDraftBuilder.cs:165` (`foreach (var pair in input.Setup.Pairs)`) and `:1039`; `AgentSeed`/`DyadSeed.OriginTypeId` |
| **click** | one attraction draw and one compatibility evaluation **per declared directed dyad**, each on its own counter-addressed stream | `GenesisDraftBuilder` builds dyads from `Setup.Pairs`; `GenesisAttraction.Derive` per direction, and the profile-change re-derivation recomputes every dyad the agent takes part in |

So a second man gets his own preset, his own dyad with her (therefore his own click) and his own origin **because his
cast row and his pairs are ordinary rows** — the same code that handles the first man.

## Question 3 — is anything in the beat path hard-coded to one other man?

**No; the pool is read as a pool.**

- Selection picks the pair the scene is about among the pool: the man whose pair has an **open scene**, else the man
  **co-located with her**, else the **first in ordinal id order** — deterministic and never "the last cast man"
  (`StoryletSelector.For`, `StoryletSelector.cs` lines 125–150).
- Every engine pass that needs "the other man of this beat" uses `DramaRoles.OtherBinding`/`OtherBindings` (slot order),
  so a beat bound to `other2` alone is still an other-man beat and no pass silently reads the wrong man's id
  (`DramaRoles.cs` lines 74–123).
- The binder's slot rule is enforced by `DramaRoles.SlotMatches`/`PoolOrder` (lines 60–140), and the catalog validator
  folds every pool role to the family role for validation (`CatalogValidator.cs:1108`, `:1180`).

## Verdict for Phase E

**The engine is ready; the gap is content and scenario authoring, not capability.** Concretely:

- **E1** — author a scenario (or extend one) that casts a second `other`-roled character **in cast order**, with his
  pairs declared (wife↔him, husband↔him, first-man↔him), a start presence, and (optionally) an `originTypeId` on the
  wife↔him pair. Genesis then does the rest. The one authoring rule to respect is the cast order — it decides who is
  `other` and who is `other2`.
- **E2** — widen `rival.*`/`compete.*` so the two men interact **independent of her**. The families exist and two beats
  are authored (`rival.one-ups`, `rival.withdraws`); the audit shows what they read (assertiveness/pursuit/conscience —
  B4).
- **E3** — `group.*` beats must name the acting pair (D-142 §9) and read each man's own stats; the `group.*` set exists,
  the naming is the open part.
- **E4** — the divergence test: same seed, one other man vs two; then flip the second man's preset. B3's instrument
  (`OtherManDivergence_*`) is the single-man half; E4 is the topology half.

## Limits

- Read-only: nothing here ran a night with `other2` bound. `MultiOtherMenCompleteTests` and the `PacingAcceptanceTests`
  fixture prove the model in tests; a real night with two men is still the E4 proof.
- The shipped scenarios must be extended or a new one authored before the operator can *see* a second man; that is E1,
  and it is a content decision (which scenario, which man, what origin), not a code change.
- `other2`'s preset/origin/click are only as independent as the scenario's authored rows: leave the pair out and he
  exists in the cast but has no dyad with her.
