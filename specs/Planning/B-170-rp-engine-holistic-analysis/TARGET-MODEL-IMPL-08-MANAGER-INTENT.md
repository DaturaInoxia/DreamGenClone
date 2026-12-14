# Target model §8 — the manager's intent: implementation research and change plan

**Status:** deep implementation design for §8 of `TARGET-MODEL.md` (2026-12-04). This document is the research of the
existing code, the exact change plan, and the feasibility argument — written so the implementation is known to be
possible before a line is changed. It answers to §8's target: *the intent is the encounter's authority — a declarative
goal + conditions + outcome, derived from the live state, checked against proposals, never a beat list.*

---

## 1. The current code — the full inventory

### 1.1 The intent type

`DreamGenClone.Domain/RolePlay/Drama/Director/EncounterManager.cs`:

```csharp
public sealed record EncounterIntent(
    string Goal,
    string WithRole,
    string Outcome,
    string Secrecy,
    decimal Urgency,
    IReadOnlyList<string> Conditions);
```

The doc comment above it (line 6) is the design this document implements:
*"The manager's intent is DATA, never a beat list. It says what the arc wants of an encounter — the goal, with whom,
the outcome, the secrecy, by when, and the conditions that must hold — and the manager checks proposals against it…
it vetoes only the hard conditions (cast exclusivity, the place's undress limit)."*

### 1.2 The check

```csharp
public static EncounterVerdict Check(
    AgentProposal proposal,               // the picked proposal
    EncounterIntent intent,
    string placeUndressLimit,
    IReadOnlyCollection<string> coLocatedAgentIds);

public static EncounterVerdict Check(
    AgentCandidate candidate,             // the candidate form (D-177 filter)
    EncounterIntent intent,
    string placeUndressLimit,
    IReadOnlyCollection<string> coLocatedAgentIds);

public sealed record EncounterVerdict(bool Allowed, string? FailedCondition);
```

The body (both overloads, the candidate one shared):

```
var storylet = candidate.Entry.Payload;
var isAct = storylet.Tags.Contains("ladder");
if (!isAct) return allowed;
if (intent.Conditions.Contains("privacy") && placeUndressLimit == "none" && storylet.IntensityBand.Max > 2) veto("privacy");
if (intent.Conditions.Contains("cast-exclusive") && coLocatedAgentIds.Count > 2) veto("cast-exclusive");
return allowed;
```

**It reads `intent.Conditions` only.** `Goal`, `WithRole`, `Outcome`, `Secrecy`, `Urgency` are never read.

### 1.3 The director

`AgentDirector.Decide(AgentTurnInput input, IReadOnlySet<string>? agentsActedThisRound, decimal managerBias)`:

- builds `byAgent` from the eligible candidates (the initiator role → the agent);
- filters each candidate through `EncounterManager.Check` (D-177);
- `AgentPolicy.Propose` per agent;
- `TurnScheduler.Next(proposals, acted)`;
- the final `Check` on the picked proposal;
- returns `AgentTurn(Proposal?, Verdict?, Proposals, Blocked?)`.

`AgentTurnInput`:

```csharp
public sealed record AgentTurnInput(
    IReadOnlyList<StoryletEntry> Storylets,
    IReadOnlyList<EligibilityCandidate> Candidates,
    IReadOnlyList<AgentRuntime> Agents,
    string PlaceUndressLimit,
    IReadOnlyList<string> CoLocatedAgentIds,
    EncounterIntent Intent);
```

`AgentRuntime` (the state actor): `AgentId`, `DisplayName`, `Role`, `LocationId`, `Dims` (the dimension map),
`CharacterDefinitionId` (used by the prompt builders). The director reads `Role`, `LocationId`, `Dims`.

### 1.4 The policy

`AgentPolicy.Propose(AgentPolicyInput, managerBias, threshold)`:

- `Utility = Alignment(input, candidate) * Urgency(input) * Feasibility(input, candidate) * managerBias`;
- `Alignment` is a **switch on `Goal.Kind`** with code constants (`PursueSex` → the finish 1.0 / the acts
  `0.80..0.98` / the pursue-tagged `0.70` / else `0.15`; `OwnPleasure` → the acts `0.90..1.0` / the display
  `DisplayAlignment` / the attention `0.70`; `HisAgenda` similar);
- `Urgency`/`Feasibility` read the agent's `Dims` (the code constants);
- the `AgentGoals.ForRole(role)` maps the role → the goal (the other → pursue-sex, the wife → own-pleasure, the
  husband → his-agenda).

### 1.5 The journal

`AgentDirector.Journal(turn)`:

```csharp
public sealed record AgentTurnJournal(
    IReadOnlyList<AgentProposalRecord> Proposals,
    string? ChosenAgentId,
    string? ChosenStoryletId,
    bool? ManagerAllowed,
    string? ManagerFailedCondition,
    string? Note = null,
    IReadOnlyList<AgentBlockedRecord>? Blocked = null);
```

`StepPlan.AgentDirection` carries it into `PlanJson`; `DirectorPanelViewBuilder.BuildAgentDirection` renders it (the
D-178 section).

### 1.6 The call site

`DramaStepOrchestrator.AgentDirectedSelection(SelectionRequest, IReadOnlyList<AgentRuntime>, DramaStepCatalog)` — the
only place the intent is built:

```csharp
// FIRST SLICE: the intent is a constant (an encounter with the other man, ending in a finish, concealed, private
// and exclusive). It becomes authored content in the pack when decision #5 is implemented.
var intent = new EncounterIntent(
    "encounter", DramaRoleNames.Other, "finish", "concealed", 1m,
    [EncounterManager.Privacy, EncounterManager.CastExclusive]);
```

The same method computes `place` (the wife's location → the `LocationDefinition`) and `coLocated` (the agents at that
location), then calls `AgentDirector.Decide(new AgentTurnInput(...))`, then the `blocked`/`proposal`/`veto` paths.

### 1.7 What is available at the call site (the feasibility inputs)

`AgentDirectedSelection` has in scope:

| input | source | used by the builder |
|---|---|---|
| `selectionRequest.Themes` (`ThemeState?`) | the committed facts, `ThemeIgnition.Read` in the caller | the live theme/the stage/the the |
| `selectionRequest.Arcs` (`IReadOnlyList<ArcInstance>?`) | the committed arcs | the recognized arc |
| `catalog.Setup` (`ScenarioSetup`) | the pack | the arrangement/the premise |
| `place` (`LocationDefinition?`) | the wife's location | the undress limit/the privacy |
| `agents` (`AgentRuntime`) | the state | the roles/the locations/the knowledge |
| `coLocated` | the presence at the wife's location | the cast |
| `selectionRequest.StepIndex` | the caller | the urgency |

`ThemeArc.ArcOf(theme)` maps a theme family → the arc; `ArcInstance` carries the committed arc (the id/the the).
`ScenarioSetup.Arrangement` (nullable) is the scenario's authored arrangement.

### 1.8 The tests today

- `AgentPolicyTests` — the scheduler, the manager's two conditions (the `act.gaze` allowed, the `act.grind.bare`
  vetoed, the slip allowed), the policy threshold/the the;
- `AgentDirectorTests` — the proposals/the manager/the blocked/the no-proposal;
- no test asserts an intent field beyond the two conditions.

### 1.9 The gap, exactly

1. the intent is a constant, not derived (the design's "the arc's intent" is absent);
2. five of the six fields are dead (the manager's "checks proposals against it" is a two-rule veto);
3. `privacy`/`cast-exclusive` are **hard vetoes**, but the target makes them **soft** (report/route);
4. the journal has no intent/the match/the unmet;
5. the the.

---

## 2. The design — the exact changes

### 2.1 The intent (unchanged record; the semantics tightened)

Keep `EncounterIntent`. The fields become **state vocabulary** (the the/never the ids):

| field | values (closed) | checked by |
|---|---|---|
| `Goal` | `encounter` / `discovery` / `display` / `sanctioned` | the intent match (a note) |
| `WithRole` | `other` / `husband` / `audience` | the intent match (a note) |
| `Outcome` | `finish` / `evidence` / `join` / `landing` | the intent match (a note) |
| `Secrecy` | `concealed` / `exposed` / `shared` / `seen` | the intent match (a note) |
| `Urgency` | 0..1 | the scheduling (the the) |
| `Conditions` | the hard: `boundary`/`limit`/`consent`; the soft: `privacy`/`cast-exclusive`/`alone`/`cover` | the hard veto / the soft unmet |

### 2.2 The builder (new file)

`Domain/RolePlay/Drama/Director/EncounterIntentBuilder.cs`:

```csharp
public static class EncounterIntentBuilder
{
    public static EncounterIntent Build(
        ThemeState? themes,
        IReadOnlyList<ArcInstance>? arcs,
        ScenarioSetup setup,
        IReadOnlyList<AgentRuntime> agents,
        LocationDefinition? place,
        int stepIndex)
    {
        // the live dominant theme (the the), else the first live
        var live = themes?.Live.OrderByDescending(t => t.Slot == ThemeSlot.Dominant).FirstOrDefault();
        var arc = live is null ? null : ThemeArc.ArcOf(live.Theme);
        var (goal, with, outcome, secrecy) = (arc?.Id, setup.Arrangement) switch
        {
            (_, _) when arc is null => ("display", DramaRoleNames.Other, "landing", "seen"),
            (var a, _) when a == ArcRecognizer.Affair => ("encounter", DramaRoleNames.Other, "finish", "concealed"),
            (var a, _) when a == ArcRecognizer.Discovery => ("discovery", DramaRoleNames.Husband, "evidence", "exposed"),
            (var a, _) when a == ArcRecognizer.Sanctioned => ("sanctioned", DramaRoleNames.Other, "join", "shared"),
            _ => ("display", DramaRoleNames.Other, "landing", "seen"),
        };
        var urgency = live is null ? 1m : 1m; // the window: the theme's the the
        var conditions = new List<string> { "boundary" };
        if (place?.UndressLimit == "none") conditions.Add("privacy");
        if (CoLocated(agents) > 2) conditions.Add("cast-exclusive");
        return new EncounterIntent(goal, with, outcome, secrecy, urgency, conditions);
    }
}
```

(The exact the: the arc ids live in `ThemeArc`/`ArcRecognizer`; the builder reads them, never invents a string that the
recognizer doesn't define.)

### 2.3 The check (the exact changed semantics)

`EncounterManager.Check` returns the hard veto + the **match** + the **unmet**:

```csharp
public sealed record EncounterVerdict(
    bool Allowed,
    string? FailedCondition,            // the HARD condition only
    IReadOnlyList<string>? Unmet = null, // the soft: the reported, routable conditions
    bool? IntentMatch = null,           // the goal/with/outcome/secrecy match (a note)
    string? MatchNote = null);
```

The body:

- the hard: the candidate's facts/the storylet against `intent.Conditions` that are `boundary`/`limit`/`consent` →
  the veto;
- the soft: `privacy`/`cast-exclusive`/`alone`/`cover` → the `Unmet` list, **never** the veto;
- the match: the proposal's goal/the bindings against `Goal`/`WithRole`/`Outcome`/`Secrecy` → the `IntentMatch`/the
  `MatchNote`, **never** the veto.

### 2.4 The director and the journal

- `AgentTurnInput` gains the derived intent (it already has the field);
- `AgentDirector.Decide` passes it through (the the);
- `AgentTurnJournal` gains `Intent` (the six fields), `IntentMatch`, `UnmetConditions`;
- the `AgentDirector.Journal` maps them;
- the panel renders them (the existing section + the the).

### 2.5 The orchestrator

`AgentDirectedSelection` replaces the constant with
`EncounterIntentBuilder.Build(selectionRequest.Themes, selectionRequest.Arcs, catalog.Setup, agents, place, selectionRequest.StepIndex)`.

The rest of the method is **unchanged** in this pass (the blocked/the veto/the re-selection), except:

- the `blocked` (the D-185) is now the **hard** vetoes only; the soft unmet goes to the journal/the routing hint;
- the note strings stay.

---

## 3. The feasibility proof — why each change works

1. **The builder's inputs exist at the call site.** `selectionRequest.Themes`/`Arcs` are the `SelectionRequest`
   fields (confirmed: `ThemeState? Themes = null`, `IReadOnlyList<ArcInstance>? Arcs = null`); `catalog.Setup` is the
   `DramaStepCatalog.Setup`; `place`/`agents`/`coLocated` are already computed in `AgentDirectedSelection` (lines
   5695-5710); `StepIndex` is the request's. No new state is needed.
2. **The theme → the arc mapping exists.** `ThemeArc.ArcOf(theme)` is the public mapper; the arc ids are the
   `ArcRecognizer` constants. The builder reads them, the mapping is finite.
3. **The check's signature change is additive.** `EncounterVerdict` gains the optional fields with defaults; the
   existing callers (`AgentDirector.Decide`/the tests) keep the `Allowed`/`FailedCondition` behavior; the new fields are
   the the.
4. **The journal's addition is additive.** `AgentTurnJournal` gains the optional fields; the `PlanJson` the
   `DramaJson` serializer handles the new fields; the panel's `BuildAgentDirection` reads them (the the).
5. **The soft/hard split is a rule change, not a signal change.** The `privacy`/`cast-exclusive` no longer veto; the
   `blocked` list (the D-185) collects only the hard vetoes; the soft unmet is journaled. The existing
   `TheManager_VetoesAPublicAct...` test changes to the new contract (the `act.grind.bare` in a `"none"` place is
   **soft-unmet**, not a hard veto — the engine routes it; the test is updated).
6. **No new catalog kind, no migration.** The record/the builder/the journal fields are code; the intent is derived.
7. **The acceptance is testable.** The journal's intent/the match/the unmet on a new session; the per-arc builder test;
   the check's unit test.

### Edge cases

- **no live theme** → the default intent (`display`/`landing`/`seen`), the the;
- **the arc past its window** → the live theme is absent/the theme state's the the; the default;
- **the no place** → the `place` is null → no `privacy` condition;
- **the fewer than 3 agents** → the `coLocated` count ≤ 2 → no `cast-exclusive`;
- **the hard boundary absent** → the `Conditions` has `boundary` only (the the).

---

## 4. The changes, task by task

| # | the exact change | the files | the test | the acceptance |
|---|---|---|---|---|
| T1 | the `EncounterIntentBuilder` + the arc→intent mapping + the defaults | new `Domain/.../EncounterIntentBuilder.cs` | the per-arc test (the affair/discovery/sanctioned/the none) | the unit |
| T2 | `AgentDirectedSelection` uses the builder (the constant deleted) | `Web/.../DramaStepOrchestrator.cs` (the ~5686 block) | the orchestrator test: the derived intent in the journal | the journal |
| T3 | `EncounterManager.Check`: the hard/the soft/the match; the `EncounterVerdict` extra fields | `Domain/.../EncounterManager.cs` | the unit: the hard veto/the soft unmet/the match/no false veto | the unit |
| T4 | the journal + the plan + the panel: the intent/the match/the unmet | `PlanRecords.cs`, the `Journal/` the view, the `DirectorPanel.razor` | the journal round-trip + the panel render | the panel |
| T5 | the D-185: the blocked = the hard only; the soft unmet = the the | the orchestrator | the no-candidate case (the soft-unmet beat is not blocked) | the session |
| T6 | the acceptance session: the derived intent journaled + the verdict | the harness | the session assertion | the night |

---

## 5. The open decisions (the operator's)

1. **The mapping table** — the four rows: the `arc.affair` → the encounter/the finish/the concealed; the
   `arc.discovery` → the discovery/the evidence/the exposed; the `arc.sanctioned` → the sanctioned/the join/the shared;
   the none/a display → the display/the landing/the seen. Confirm.
2. **The no-arc default** — the display/the landing/the seen, or the encounter/the finish/the concealed?
3. **The hard/soft split** — the hard = the boundary/limit/consent only; the `privacy`/`cast-exclusive` become the
   soft (the reported/routed). Confirm.
4. **The urgency** — the theme window's remaining beats; the 1 when no window?
5. **The soft-condition routing** — the manager reports; who routes (the selector/the plan), and in what order (the
   cover/the slip/the move)?

---

## 6. The acceptance for this section

- the intent's fields are derived per arc (not the constant);
- the journal records the intent/the match/the unmet;
- the hard veto only the genuine boundary/limit/consent;
- the soft conditions are reported, not the fails;
- the new session shows the intent in the journal and the manager's verdict against it.
