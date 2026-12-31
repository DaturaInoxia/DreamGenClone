# D-613 — the husband's aligned utility scales with his stance (session `c1ffadfb`)

**Status:** IMPLEMENTED (2026-12-30) — engine code + content + pack `drama-core@2.0.42` seeded; targeted union
294/294; build 0 errors. Design closed 2026-12-30 after the operator ruling conversation (§13) and the 2026-12-30
review acceptance (§13.2, `D-613-PLAN-REVIEW-2026-12-30.md`). Live acceptance (new session) owed. The raised
`reason.permission` is genesis-active only: the engine does not evaluate `ReasonDefinition.progress` (A2-02, filed as
D-618); §6.5 is corrected accordingly. D-612 (the slip-away beat floor) is implemented at source + targeted tests;
its live acceptance is recorded (session `eab04ca0`, `DRAMA-BACKLOG.md`).
**Origin:** the operator walked session `c1ffadfb` and found the husband (Ken) never chosen across five beats. His proposal utility is a flat 0.80 every beat while the wife's display scores 0.942 and the other man's overture 0.85, so he loses every proposal race. The operator ruled the fix must be the regular engine mechanics — the husband's alignment should scale — not a scheduler or a reserved slot. The design then grew, through the ruling conversation, from "scale on voyeurism" into a full **stance map**: the husband's beats scale per stance family on the dimension that family's storylets already read, he competes on the same director race, and once selected his beats write the facts/dyads/reason effects that make him a contributor to the session's story.
**Authority:** the session journal, the pinned content and the code are the evidence; this page is the index/plan. Every claim is tagged `[journal]`, `[code]` or `[inference]`.
**Related:** D-182 (the wife's display alignment scaling, the pattern this mirrors), [DRAMA-BACKLOG.md](DRAMA-BACKLOG.md) D-612 (the slip-away beat floor, the same session), the review [D-613-PLAN-REVIEW-2026-12-30.md](D-613-PLAN-REVIEW-2026-12-30.md) (validation, blocking findings and their accepted solutions — §11 there), `DECISIONS.md`, the wife's cheating-motivation reasons (`content/drama/ReasonDefinition/`, `DESIGN-QUESTIONS-2026-11-02.md` §F.3).

## 1. The operator's question

> Husband scores and beats should be playing and chosen using the regular engine mechanics — why are his scores never high enough to be chosen?

## 2. Finding — verified evidence

The director scores each agent's proposal as `BaseUtility × continuation × registerContinuation × interestFactor × partnerArousalFactor × actPreferenceFactor × CrossingBias` `[code: AgentPolicy.cs:398-404]`. The base is goal-aligned, and the three principals are not on equal footing.

- The wife's display base scales with her exhibitionism — `DisplayAlignment = clamp(DisplayBaseUtility + DisplayExhibitionismScale × exhibitionism/100, DisplayMinUtility, DisplayMaxUtility)` `[code: AgentPolicy.cs:518-527]`. At her exhibitionism 80.81 `[journal: c1ffadfb snapshot 0-5]` that is 0.70 + 0.30×0.8081 = **0.94243**, exactly the journalled display utility `[journal: c1ffadfb step 3 `display.kneel.daring` 0.94243]`.
- The other man's overture base is 0.85 (`agenda:pursue`), his acts 1.10 `[code: AgentPolicy.cs:480-485]` `[journal: c1ffadfb step 3-4 `om.pursue`/`om.flirt` 0.85]`.
- The husband's base is a flat constant: `HusbandAlignment` returns `HusbandAlignedUtility` (0.80) for any husband-aligned tag and `HusbandUnalignedUtility` (0.20) otherwise, never scaling with his dims or his storylet's strength `[code: AgentPolicy.cs:491, 495-508]` `[journal: c1ffadfb step 3 `husband.couple-time` 0.80, step 4 `husband.watchful` 0.80]`.
- For his non-act beats every multiplier is ~1.0, so his proposal lands at exactly 0.80 — under the wife's 0.942 and the other man's 0.85 every time `[journal: c1ffadfb steps 3-5 proposals]`. He has not acted once in five beats.
- His watching trait is `disposition.voyeurism` = **74.19**, his `disposition.compersion` = **70.49**, his `disposition.encouragement` = **41.32**, his `disposition.attentiveness` = **82.64**, constant across every committed snapshot `[journal: c1ffadfb snapshots 0-5; voyeurism/attentiveness via query `drama-session-husband-watch-dims.sql`, compersion/encouragement recovered from the snapshot `StateJson` (snapshots 0 and 5)]`.
- The D-182 fix that let the wife's display scale with her dims was never applied to the husband; his ceiling is the lowest of the three principals.
- Supporting asymmetry: the husband's *urgency* already scales with a dim — `Urgency` reads `max(disposition.attentiveness, need.attention)` for his goal `[code: AgentPolicy.cs:624]` — so his agency already reads a watching-adjacent dim; only his utility base is flat.

## 3. The design — the husband's aligned utility scales per stance

The husband's aligned branch is no longer one flat base over ten tags. It is a **stance map**: six families, each keyed by the storylet's tags, each scaling on the dimension that family's beats already read. The husband keeps `HusbandAlignedUtility` (0.80) as his shared base and a shared ceiling; each family adds its own rise per 100 of its dimension.

### 3.1 The stance families (tag inventory verified against the 2026-12-30 pack)

| Family | Keyed by | Scale dimension | Starting scale |
|---|---|---|---|
| Watching | `content:watch`; `agenda:watchful` watching beats | `disposition.voyeurism` | 0.30 |
| Facilitating — open | `content:facilitate` + `agenda:encourage` (the `stag.*` arrangement beats, except `stag.watches` and `stag.after`) | `max(encouragement, compersion)` | 0.25 |
| Facilitating — covert | `content:facilitate` + `agenda:watchful` (all 11 `facilitate.*`), `humiliate.admit-it`, `husband.encourage` | `max(encouragement, compersion)` | 0.30 (higher — a secret-wanting husband leans covert) |
| Participating | `content:group`; `stag.joins` (entry-id special case); `act.group.*` | `compersion` | 0.25 |
| Couple/presence | `content:boundary`; `agenda:couple-time` / `agenda:guard` (incl. `stag.after`) | `disposition.attachment` | 0.20 |
| Confront | `agenda:confront` | `max(assertiveness, humiliation)` | 0.20 |

`[code: tags]` `facilitate.*` (11 files) carry `["content:facilitate","agenda:watchful","theme:stag-vixen"]`; open `stag.*` carry `["agenda:encourage","content:facilitate","theme:stag-vixen"]`; `stag.watches` carries `content:watch`; `stag.after` carries `["agenda:couple-time","theme:stag-vixen"]`; `humiliate.admit-it` carries `["agenda:couple-time","content:facilitate","theme:threesome-exclusion"]`; `husband.encourage` carries only `["agenda:encourage"]`; `husband.boundary-assert` carries `["content:boundary","agenda:guard"]`. Participating scales on compersion only — the earlier "plus `sex.libido` secondary term" was dropped in review (D5).

The unaligned branch (`HusbandUnalignedUtility`, 0.20) is unchanged. The wife's and the other man's bases, the urgency formula and every multiplier are untouched. Background agents (`bg.*`, journalled at 0.20) keep the unaligned value — their storylets carry no aligned tag.

### 3.2 The most-specific match rule

A storylet can carry tags from two families at once. The family is resolved by **most-specific wins**: a content tag (`content:watch`, `content:group`, `content:facilitate`, `content:boundary`) outranks a broad `agenda:*` tag; within the same specificity the family order above decides. Verified resolutions: `facilitate.*` → covert facilitating (its `content:facilitate` + `agenda:watchful`); `group.*`/`act.group.*` → participating (their `content:group`); `watch.*`/`stag.watches` → watching (their `content:watch`); `stag.joins` → participating (operator-map special case); `husband.encourage` → covert facilitating; `stag.after` → couple/presence (its `agenda:couple-time`); `humiliate.admit-it` → facilitating (its `content:facilitate` outranks `agenda:couple-time`), covert because it lacks `agenda:encourage`.

The old flat list's `agenda:intimacy` is **deliberately not an aligned tag here**: verified against the pack, no husband-initiated storylet carries it without a content tag that maps it into a family (`group.*` and `act.group.*` carry `content:group`; `group.watches-them`/`group.invite-join` are wife-initiated). A candidate aligned only by it scores unaligned, pinned by a test (R10).

### 3.3 The covert/open facilitating split

The facilitating family covers both the open stag arrangement and the covert cheating-wife-kink side. The discriminator is the agenda tag the two families differ on: **open = `content:facilitate` + `agenda:encourage` (stag.*); covert = `content:facilitate` without `agenda:encourage` (facilitate.*, humiliate.admit-it)**. `theme:stag-vixen` is carried by BOTH families and cannot discriminate. The covert beats (`facilitate.give-the-room/look-away/arrange-to-watch/ask-for-it/encourage-him/retire-early/stay-the-night`, `husband.encourage`) write `fact('facilitated', {a: husband, b: wife, ..., channel: Private})`, raise `dyad(wife, other).opportunity`, and write `fact('opportunity-change', ...)` `[code: content/drama/Storylet/facilitate.*.md]`. The `Private` channel is what makes it covert — no open `encouragement-known`/`accepted` fact is written. The covert facilitator needs no acceptance ladder; the wife's crossing stays hers. Covert scales slightly higher than open (`W_covert` 0.30 > `W_open` 0.25), so a secret-wanting husband leans covert rather than open.

### 3.4 The husband as a contributor (fact writers verified)

He is a full contributor, not a background agent. His stance beats scale on his stance dims, win or lose on the same `AgentPolicy.Propose` race, and once selected they write the facts and dyad effects that feed the wife's reason pressure and the couple's state. The scaling change does **not** add or alter any storylet write; the writers below are the existing content:

- His **facilitating/watching** beats write `facilitated` (Private), `opportunity-change`, and dyad effects (`dyad(wife,other).attraction`, `dyad(other,husband).trust`, `dyad(wife,other).opportunity`) plus the wife's thrill/arousal `[code: facilitate.*.md]`; `stag.watches` writes `watched-openly`. `watched` is extraction-fed; `secret-voyeur-watch` has a FactType but no storylet writer.
- The **pull-back**: `loyalty-reaffirmed` is written by the wife-initiated `wife.couple-time` (his `husband.couple-time` writes `told`), and it reduces `reason.revenge` only (−12) — `reason.connection` does not consume it `[code: wife.couple-time.md, husband.couple-time.md, reason.revenge.md]`.
- The **neglect path**: `need.attentionDeficit` accrues in code bookkeeping on the wife (`BeatBookkeeping`); `husband-neglect-felt` is extraction-fed (no storylet writer); `exclusion-felt` has no producer in the pack. "No matter what he does" is prose/state, not a husband-beat effect.

The existing fact/dyad machinery is enough; his beat does not write reason progress directly. The reasons already consume the facts his beats write `[code: content/drama/ReasonDefinition/*.md progress rules]`. (Any *missing* writer — e.g. a husband-side `loyalty-reaffirmed` — is a separate content item, out of this pass.)

### 3.5 The new permission/opportunity reason (review-accepted S1-A shape)

A new `ReasonDefinition` — `reason.permission` — tracks the wife's felt permission when he clears the room and encourages her without her knowing. **Lifecycle fact (ruled):** a reason's `Active` is decided once, at genesis, with only `self` bound `[code: GenesisDraftBuilder.cs:1603-1637]`, and nothing at runtime reads `active` — the runtime quantity is `progress` `[code: CelEffects.cs:435-438, StateCelView.cs:163]`. The accepted design therefore authors the entry in the pack's genesis-time convention (self-only) and lets **progress** carry the ruled "rises when he clears the room" behavior: the track climbs only when his covert facilitation commits (`facilitated` +8, `opportunity-change` +6), drift 0 (it persists while the opportunity is open).

```json
{"subjectRole":"wife",
 "entry":"agent(self).sex.libido >= 60 and agent(self).disposition.conscience <= 40",
 "exit":"agent(self).disposition.conscience >= 60",
 "progress":[
   {"factTypeId":"facilitated","condition":null,"amount":"8"},
   {"factTypeId":"opportunity-change","condition":null,"amount":"6"}],
 "driftPerHour":"0"}
```

Notes: the entry dims are starting values, tunable on the first night (the exit is authored for the pack convention; no engine reads exits at runtime). `condition: null` matches the shipped progress rows (`reason.neglect.md:16`); an optional later refinement can filter the window-closing `to:'brief'` `opportunity-change` writes. The original fact-based entry (`exists(fact('facilitated', {a: husband, b: wife}))`) is not evaluable at genesis (unbound roles, no such fact) and was ruled out (S1-A vs the runtime-pass alternative S1-B — see the review §11).

**Post-implementation correction (2026-12-30):** at the time of the D-613 implementation the "progress carries the rise" premise above was **false on the engine**. `ReasonDefinition.progress` had no runtime consumer (only the migration converter), `StateCommitter` applied a reason-progress delta only when a CEL effect wrote it, and no content wrote or read `reason(...)` — the AREA-2 review recorded this as A2-02, filed as **D-618** in `DRAMA-BACKLOG.md`. `reason.permission` was therefore genesis-active only. **Resolved by D-618 (2026-12-30, engine Phase 1+2):** `ReasonEvaluation` now evaluates entry/exit, progress rules and `driftPerHour` at runtime; `reason.permission`'s entry is restored to the fact-based `exists(fact('facilitated', {a: husband, b: 'wife'}))` (exit keeps `agent(self).disposition.conscience >= 60`); pack `drama-core@2.0.43` seeded. Content that reads `reason(...)` (D-618 Phase 3) is still open. Nothing about the D-613 utility scaling depends on it.

### 3.6 The knob shape (Option B, required, minus the dead floor)

Shared base `HusbandAlignedUtility` (0.80, existing), shared ceiling `HusbandMaxUtility` (1.0, new), and six per-family scales (new). **Seven** new `JsonRequired` knobs. `HusbandMinUtility` was ruled out in review (S5): with base 0.80 and non-negative scales a floor can never bind, and a knob that cannot bind is a fallback-magnet. The required-knob shape mirrors D-182 and costs the one forced converter touch — **operator-authorized 2026-12-30 (S7, §13.2)**. The six scale values are starting points, tuned against a first night.

## 4. Requirements

- **R1.** The husband's aligned base scales per stance family: `clamp(HusbandAlignedUtility + FamilyScale × familyDim/100, 0, HusbandMaxUtility)`, the family resolved by the most-specific match rule (§3.2) with the `stag.joins` entry-id special case.
- **R2.** The unaligned branch is unchanged (`HusbandUnalignedUtility`).
- **R3.** Each family's dimension is required in the agent's dims; a missing dim fails loudly `DRAMA-CFG-002` via `RequireDimension` — no fallback, no default. Facilitating requires **both** `disposition.encouragement` and `disposition.compersion` (the max is read; husband presets range-define both).
- **R4.** Seven new `JsonRequired` knobs on `DirectorPolicySettings`: six family scales + `HusbandMaxUtility`.
- **R5.** Validator: bounded `0..2` for the seven new knobs.
- **R6.** The migration converter supplies the seven authored values. One forced migration touch, **operator-authorized 2026-12-30** (recorded in `DECISIONS.md` D-613b).
- **R7.** The director descriptor (`DramaKindDescriptors`) help text and example JSON carry the seven new knobs.
- **R8.** `content/drama/EngineSettings/engine.md` authors the seven defaults — **same commit as the code** (the test fixtures parse `engine.md` through the validator; without it nearly every director test throws `DRAMA-SEED-001` at fixture load).
- **R9.** Both test fixtures that inline the director JSON carry the seven new keys.
- **R10.** `AgentPolicyTests`: the six families scale on their dims; the most-specific match rule; the `stag.joins` participating case; a missing dim fails; the unaligned branch is unchanged; the covert scale exceeds the open scale; **and an `agenda:intimacy`-only candidate scores unaligned (0.20)** — pins the deliberate 10→9 aligned-tag change.
- **R11.** `AgentDirectorTests` and **`AgentDirectorMultiManTests`** local `Agent` helpers seed the husband's stance dims (voyeurism, compersion, encouragement, attachment, assertiveness, humiliation, libido) so husband fixtures do not throw; the union is run and any flipped expectation is reviewed against the design.
- **R12.** `PayloadSchemaValidatorTests`: bound tests for the seven new knobs; the `HusbandAlignedUtility` 0.80 assertion is unchanged.
- **R13.** `DramaKindDescriptorsTests`: the descriptor example deserializes with the seven new knobs and asserts their authored values.
- **R14.** New content: `content/drama/ReasonDefinition/reason.permission.md` per §3.5 (the S1-A payload).
- **R15.** Pack: `drama-core` bumps to `2.0.42` (the pack is already at 2.0.41 — never downgrade), the manifest is rebuilt, the pack is seeded.
- **R16.** Trail in the same pass: `DECISIONS.md` (the D-613 entry — drafted with the rulings; verify it is present and complete), the `DRAMA-BACKLOG.md` D-613 item + the D-612 `Next action` cleanup and the D-613 title/plan-line refresh, a `HOLISTIC-STATE` §2 entry and §4 items for **both** D-612 and D-613, the `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md` §6 knob table **and** the §4.4:280 alignment row, and a `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7 SESSION LOG append (husband selection parity; "not logged = not done") unless the operator rules it out of scope.
- **R17.** Acceptance is a new session on the republished build: the husband takes beats whose scaled utility is the highest proposal, his utility visibly tracks his stance dims, and `reason.permission`'s progress climbs only after his covert facilitation commits. The old session (`c1ffadfb`) is evidence, not the test bed.
- **R18.** Targeted tests only; pre-existing reds reported separately. No app publish/restart, no harness night, no DB mutation beyond the seed unless the operator asks.

## 5. Code edits (exact)

### 5.1 `DreamGenClone.Domain/RolePlay/Drama/Director/AgentPolicy.cs`

Call site (line 491), before:

```csharp
            _ => HusbandAlignment(has, input.Policy),
```

after:

```csharp
            _ => HusbandAlignment(has, candidate.Entry.Id, input.Dimensions, input.Policy),
```

The method (lines 495-508) is replaced by a stance resolver. The family is chosen by the most-specific match rule; the aligned branch scales on the family's dimension; the unaligned branch is unchanged:

```csharp
    /// <summary>
    /// D-613 (2026-12-30, operator: the husband's alignment should scale — his beats reflect his stance). The husband's
    /// aligned base is no longer one flat constant over ten tags. It scales per stance family on the dimension that
    /// family's storylets already read: watching on voyeurism, facilitating (open and covert) on encouragement/compersion,
    /// participating on compersion, couple/presence on attachment, confront on assertiveness/humiliation. The family is
    /// resolved by most-specific wins (a content tag outranks an agenda tag; within the same specificity the family order
    /// decides; stag.joins is the operator-mapped participating special case). A missing dimension must be present in the
    /// agent state. The old flat list's agenda:intimacy is deliberately not an aligned tag here: verified against the
    /// 2026-12-30 pack, no husband-initiated storylet carries it without a content tag that maps it into a family; a
    /// candidate aligned only by it scores unaligned.
    /// </summary>
    private static decimal HusbandAlignment(
        Func<string, bool> has,
        string entryId,
        IReadOnlyDictionary<string, decimal> dims,
        DirectorPolicySettings policy)
    {
        // Most-specific first: content tags outrank agenda tags; within a tier the family order decides.
        if (has("content:watch"))
            return Scale(policy, RequireDimension(dims, "disposition.voyeurism"), policy.HusbandWatchingScale);
        if (entryId == "stag.joins")                                    // operator map: the join is participating
            return Scale(policy, ParticipateDim(dims), policy.HusbandParticipatingScale);
        if (has("content:facilitate"))
            // Open = the stag arrangement (agenda:encourage). Covert = secret facilitation (agenda:watchful),
            // incl. humiliate.admit-it. theme:stag-vixen is on BOTH families and cannot discriminate.
            return has("agenda:encourage")
                ? Scale(policy, FacilitateDim(dims), policy.HusbandFacilitateOpenScale)
                : Scale(policy, FacilitateDim(dims), policy.HusbandFacilitateCovertScale);
        if (has("content:group"))
            return Scale(policy, ParticipateDim(dims), policy.HusbandParticipatingScale);
        if (has("content:boundary"))
            return Scale(policy, RequireDimension(dims, "disposition.attachment"), policy.HusbandCoupleScale);
        if (has("agenda:watchful"))
            return Scale(policy, RequireDimension(dims, "disposition.voyeurism"), policy.HusbandWatchingScale);
        if (has("agenda:encourage"))                                    // husband.encourage — the covert encourage
            return Scale(policy, FacilitateDim(dims), policy.HusbandFacilitateCovertScale);
        if (has("agenda:couple-time") || has("agenda:guard"))
            return Scale(policy, RequireDimension(dims, "disposition.attachment"), policy.HusbandCoupleScale);
        if (has("agenda:confront"))
            return Scale(policy, ConfrontDim(dims), policy.HusbandConfrontScale);

        return policy.HusbandUnalignedUtility;
    }

    private static decimal FacilitateDim(IReadOnlyDictionary<string, decimal> dims)
        => Math.Max(RequireDimension(dims, "disposition.encouragement"), RequireDimension(dims, "disposition.compersion"));

    private static decimal ParticipateDim(IReadOnlyDictionary<string, decimal> dims)
        => RequireDimension(dims, "disposition.compersion");

    private static decimal ConfrontDim(IReadOnlyDictionary<string, decimal> dims)
        => Math.Max(RequireDimension(dims, "disposition.assertiveness"), RequireDimension(dims, "disposition.humiliation"));

    private static decimal Scale(DirectorPolicySettings policy, decimal dim, decimal scale)
        => Clamp(policy.HusbandAlignedUtility + (scale * (dim / 100m)), 0m, policy.HusbandMaxUtility);
```

### 5.2 `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/EngineSettings.cs`

In `DirectorPolicySettings` (lines 280-296), after `HusbandUnalignedUtility`:

```csharp
    [property: JsonRequired] decimal HusbandWatchingScale,
    [property: JsonRequired] decimal HusbandFacilitateOpenScale,
    [property: JsonRequired] decimal HusbandFacilitateCovertScale,
    [property: JsonRequired] decimal HusbandParticipatingScale,
    [property: JsonRequired] decimal HusbandCoupleScale,
    [property: JsonRequired] decimal HusbandConfrontScale,
    [property: JsonRequired] decimal HusbandMaxUtility,
```

### 5.3 `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs`

After the `husbandUnalignedUtility` bound (line 1287):

```csharp
        RequireBoundedDecimal(kind, entryId, "director.husbandWatchingScale", p.Director.HusbandWatchingScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandFacilitateOpenScale", p.Director.HusbandFacilitateOpenScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandFacilitateCovertScale", p.Director.HusbandFacilitateCovertScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandParticipatingScale", p.Director.HusbandParticipatingScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandCoupleScale", p.Director.HusbandCoupleScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandConfrontScale", p.Director.HusbandConfrontScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandMaxUtility", p.Director.HusbandMaxUtility, 0m, 2m);
```

(No `min <= max` check — the floor knob was ruled out, S5.)

### 5.4 `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/EngineContentConverter.cs`

In the `DirectorPolicySettings` initializer (lines 407-416), after `HusbandUnalignedUtility: 0.20m,`:

```csharp
                HusbandWatchingScale: 0.30m,
                HusbandFacilitateOpenScale: 0.25m,
                HusbandFacilitateCovertScale: 0.30m,
                HusbandParticipatingScale: 0.25m,
                HusbandCoupleScale: 0.20m,
                HusbandConfrontScale: 0.20m,
                HusbandMaxUtility: 1.0m,
```

**This touch is operator-authorized** (2026-12-30, recorded in `DECISIONS.md` D-613b; the D-568 gate).

### 5.5 `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`

Line 679, the director `JsonField`: extend the help text with the seven new knobs (six family scales + the ceiling, 0..2) and add the seven keys to the example JSON.

### 5.6 `content/drama/EngineSettings/engine.md`

In the `director` block (lines 255-272), after `"husbandUnalignedUtility": 0.20,`:

```json
                     "husbandWatchingScale":  0.30,
                     "husbandFacilitateOpenScale":  0.25,
                     "husbandFacilitateCovertScale":  0.30,
                     "husbandParticipatingScale":  0.25,
                     "husbandCoupleScale":  0.20,
                     "husbandConfrontScale":  0.20,
                     "husbandMaxUtility":  1.0,
```

**Same commit as the code** (R8): the test fixtures parse this file through the validator.

### 5.7 Test fixtures that inline the director JSON

- `DreamGenClone.Tests/RolePlay/Drama/Catalog/PayloadSchemaValidatorTests.cs:108` (`EngineSettingsJson`): add the seven keys to the `"director"` object.
- `DreamGenClone.Tests/RolePlay/Drama/Editors/PurposeBuiltEditorWiringTests.cs:455`: add the seven keys to the `"director"` object.

(These are the only two inline fixtures; the other key-carriers are the descriptor example (§5.5) and `engine.md` (§5.6). `DirectorPolicySettings(` has exactly three construction sites: the declaration, the converter, and `AgentPolicyTests.cs:503`.)

### 5.8 New content — `content/drama/ReasonDefinition/reason.permission.md`

The `reason.permission` entry per §3.5 (the S1-A payload: subject wife; genesis-time `agent(self)` entry; progress `facilitated` +8, `opportunity-change` +6; drift 0).

## 6. Test plan

### 6.1 `DreamGenClone.Tests/RolePlay/Drama/Director/AgentPolicyTests.cs`

- **Update `AuthoredDirectorPolicy_DrivesHusbandUtilitiesDisplayAlignmentAndUrgencyBounds` (lines 500-541).** The custom `DirectorPolicySettings` gains the seven new knobs. The husband input gains his stance dims (its `husband.check-in` candidate resolves to couple/presence, so `disposition.attachment` is required). Assert each family's scaled value under the custom knobs.
- **New `HusbandStanceFamilies_ScaleOnTheirDimensions`.** One case per family: a husband candidate carrying that family's tag, at a high dim, scales above the flat base; at a low dim it stays near the base.
- **New `HusbandMostSpecificMatch_ContentTagOutranksAgendaTag`.** A `facilitate.*`-shaped candidate (carries `content:facilitate` + `agenda:watchful`) scales on covert facilitating, not watching; a `group.watches-them`-shaped candidate scales on participating; `stag.joins` (id) scales on participating despite its `content:facilitate` + `agenda:encourage`.
- **New `HusbandCovertScale_ExceedsOpenScale`.** The same facilitation dim yields a higher utility on a covert `facilitate.*`-shaped beat than on an open `stag.*`-shaped beat.
- **New `HusbandUnalignedBranch_StillReturnsUnalignedUtility`.** A husband candidate with no aligned tag → 0.20, unchanged by dims.
- **New `HusbandIntimacyOnlyCandidate_ScoresUnaligned`.** A husband candidate whose only aligned-ish tag is `agenda:intimacy` → 0.20 (pins the deliberate drop of that tag from the aligned set, R10).
- **New `MissingStanceDimension_FailsDramaCfg002`.** A husband input whose family dim is absent → `DRAMA-CFG-002` naming the dim.

### 6.2 `DreamGenClone.Tests/RolePlay/Drama/Director/AgentDirectorTests.cs` **and `AgentDirectorMultiManTests.cs`**

- `AgentDirectorTests.cs:669` — the local `Agent` helper builds dims from scratch, so every husband fixture would throw `DRAMA-CFG-002`. Add a role-aware default after the params are applied:

```csharp
        if (role == DramaRoleNames.Husband)
        {
            foreach (var dim in new[]
            {
                "disposition.voyeurism", "disposition.compersion", "disposition.encouragement",
                "disposition.attachment", "disposition.assertiveness", "disposition.humiliation", "sex.libido",
            })
            {
                values.TryAdd(dim, 50m);
            }
        }
```

- `AgentDirectorMultiManTests.cs:229` — its fixed dims dict already carries `disposition.compersion`, `disposition.humiliation`, `sex.libido`; add the missing four:
  `["disposition.voyeurism"] = 50m, ["disposition.encouragement"] = 50m, ["disposition.attachment"] = 50m, ["disposition.assertiveness"] = 50m,`.
- Run both class unions. The husband's aligned utility is now higher for an active stance, so any test whose selection flips is reviewed against the design — the husband winning more is intended; re-pin only where the new outcome is correct.

### 6.3 `DreamGenClone.Tests/RolePlay/Drama/Catalog/PayloadSchemaValidatorTests.cs`

- `EngineSettingsJson` director object carries the seven new keys (R9).
- `EngineSettings_RequirePhase3Policies_FailCfg002WhenNull` (line 660): the `HusbandAlignedUtility` 0.80 assertion is unchanged; assert the seven new knobs read back as authored.
- The bound theory (line 688): add cases for the seven new knobs (out-of-range).

### 6.4 `DreamGenClone.Tests/RolePlay/Drama/Editors/DramaKindDescriptorsTests.cs`

- The descriptor example (line 81) deserializes into `DirectorPolicySettings`; the example JSON must carry the seven new keys. Add assertions for their authored values.

### 6.5 New content test — `reason.permission` (S1-A lifecycle)

- **Achievable now (2026-12-30):** the payload validates at seed (entry/exit/progress CEL; `facilitated` and `opportunity-change` are registered FactTypes — this is covered by `PackValidityTests`) and the entry evaluates true/false at genesis for a wife whose seed dims satisfy/fail it (the engine's one activation point). **Not achievable / deferred to D-618 (A2-02):** "a committed `facilitated` fact advances the track's progress" — the engine has no applier for `ReasonDefinition.progress` (nor `exit`/`driftPerHour`), and no content reads `reason(...)`. `reason.permission` is genesis-active only. No dedicated §6.5 test was added; the achievable assertions are covered by the existing pack-validity and reachability tests. This bullet is corrected from the pre-implementation text, which wrongly asserted the progress half.

### 6.6 Targeted runs (R18)

```
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~AgentPolicyTests"
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~AgentDirectorTests"
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~AgentDirectorMultiManTests"
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~PayloadSchemaValidatorTests"
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~DramaKindDescriptorsTests"
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~PackValidityTests"
```

Pre-existing reds are reported separately.

## 7. Pack and seed procedure (R15)

1. Author the seven keys in `engine.md` (§5.6) and the new `reason.permission` entry (§5.8).
2. Rebuild the manifest: `DreamGenClone.SessionHarness pack-manifest --dir content/drama --version 2.0.42`.
3. Seed the dev DB: `helpers/dbq.ps1 drama-seed`.
4. Verify: `helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/drama-content-pack-state.sql` shows `drama-core@2.0.42`; `PackValidityTests` passes. (`drama-content-pack-state` is a checked-in SQL file, not a DbQuery command.)

The running sessions pin their catalog, so the old sessions keep the old director values — the pin is the law; they are evidence, not the test bed.

## 8. Trail (R16)

- `DECISIONS.md`: the D-613 entry — **drafted with the rulings and the operator's 2026-12-30 sign-off** (stance map, S1-A `reason.permission`, and the converter authorization); verify it is present and complete at implementation.
- `DRAMA-BACKLOG.md` D-613: status PLAN → IMPLEMENTED with the evidence and the next action (live acceptance); refresh the item's title and plan line (they still carry the old voyeurism-only sketch); fold D-612's acceptance note into its `Next action` (it was appended inside D-613's section).
- `HOLISTIC-STATE-2026-11-29.md`: a §2 "what landed" entry and §4 items for **both** D-612 and D-613 (neither is indexed today), in the same pass.
- `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md` §6: the seven new knob rows with their new `AP:` read sites, **and** the §4.4:280 alignment row ("aligned 0.80 / unaligned 0.20", `AP:495-508`) rewritten to the stance map.
- `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7 SESSION LOG: append the D-613 entry (husband selection parity; AGENTS.md "not logged = not done") unless the operator rules D-613 out of that program's scope.
- `DramaKindDescriptors` help text and `engine.md` updated together with the code.

## 9. Verification

- Build: `dotnet build` of the solution — 0 errors.
- The targeted unions in §6.6 — all green, pre-existing reds separate.
- Pack manifest + seed verified per §7.
- A defect closes only where observed: unit green is not "fixed"; the acceptance night is.

## 10. Acceptance (R17)

A new session on the republished build: the husband takes beats whose scaled utility is the highest proposal, and his utility visibly tracks his stance dims (a voyeur husband's watching beats outrank the other man's 0.85 overture; a covert facilitator's facilitate beats outrank his open ones; a monogamist's couple beats win while his stag beats stay low). `reason.permission`'s progress rising is **not** part of this acceptance: the engine never evaluates `ReasonDefinition.progress` (D-618, A2-02) — the reason is genesis-active only. The old session (`c1ffadfb`) is evidence, not the test bed.

## 11. Decisions — closed

All four design questions are ruled (§13) and the 2026-12-30 review acceptances close the blocking findings (§13.2): the stance→family→dimension map (six families, with the `stag.joins` participating special case and `husband.encourage` covert), the knob shape (Option B, required, **seven** knobs — the min floor ruled out), the act beats (they scale through the participating/facilitating families; most-specific match rule), the reason contribution (existing machinery; the new `reason.permission` in the S1-A genesis-time shape), and the converter touch (operator-authorized). The six scale values are starting points, tuned against a first night.

## 12. Risks and notes

- **Utility-order flips.** The husband's aligned utility rises for every active stance. `AgentDirectorTests`/`AgentDirectorMultiManTests` selections that compared the husband against the wife/other man may flip; each red is reviewed against the design, not blindly re-pinned.
- **The converter touch is authorized** (2026-12-30, `DECISIONS.md` D-613b). It is compile-forced: `DirectorPolicySettings` is a positional record with `JsonRequired` members, so the converter and `AgentPolicyTests.cs:503` will not compile until they supply the seven values.
- **The open/covert predicate is resolved** against the authored tags: `agenda:encourage` marks the open stag family, its absence the covert one; `theme:stag-vixen` is on both families and is not used.
- **`stag.after`** resolves to couple/presence (attachment) — intended, and documented in §3.1.
- **`husband.covers` ("He covers for them") is outside the six families.** Tags `agenda:conceal` + `content:concealment`, husband-initiated (`husband.covers.md`); it resolves to the unaligned 0.20 — the same as before D-613, so not a regression, but it is a stance beat the map should arguably cover (a 7th "cover" family on `disposition.discretion`, or fold it into covert-facilitating). Deferred as a follow-up.
- **`reason.permission` is inactive in play until D-618.** The engine never applies `ReasonDefinition.progress` (nor `exit`/`driftPerHour`), and no content reads `reason(...)`; the track is a genesis-time active flag with progress 0, exactly like the four shipped reasons (A2-02). D-613 did not change that; D-618 filed in `DRAMA-BACKLOG.md`. The D-613 utility scaling does not depend on it.
- **Pinned sessions are unaffected.** The old sessions keep their pinned director values.
- **Urgency is a separate axis.** The husband's urgency already reads `disposition.attentiveness`/`need.attention`; this change touches only the utility base.
- **Background agents are unaffected.** `bg.*` agents carry no aligned tag, so they keep the unaligned 0.20 and never reach a `RequireDimension`.
- **The new reason is content, not code.** `reason.permission` is one `ReasonDefinition` entry in the pack's genesis-time convention; it needs no engine change for the entry (the runtime-activation alternative was not approved). Making its progress meaningful is D-618, not this item.

## 13. Design conversation log (2026-12-30, operator ruling by ruling)

The design moved past the single-dimension sketch into a full **stance map**, ruled by the operator across this conversation. Each ruling is recorded as it landed; the plan body (§3-§12) was rewritten to match once the design closed.

- **Scale dimension:** `disposition.voyeurism` for watching (he is a voyeur at 74.19), not attentiveness.
- **Stances across sessions:** voyeur-facilitator; non-voyeur facilitator; monogamist; participator (threesome he is involved in); open watcher; secret watcher. His beats reflect whichever stance he is in.
- **Fold in the wife's reason model:** the husband is a full contributor — his stance beats scale on his dims, win or lose on the same race, and once selected write the facts/dyads/reason effects that feed her reason pressure and the couple's state. His dyads and selection scores are valid. The neglect path is the counterweight: his absence accrues `need.attentionDeficit`.
- **Stance → family → dimension map (six families):** watching→voyeurism; facilitating-open→encouragement/compersion; facilitating-covert→encouragement/compersion; participating→compersion; couple/presence→attachment; confront→max(assertiveness, humiliation).
- **The facilitating family is not only the open stag arrangement:** it covers the covert cheating-wife-kink side (he encourages/allows opportunity without her knowing). Covert needs no acceptance ladder; the crossing stays hers.
- **Covert gets a slightly higher weight than open** (a secret-wanting husband leans covert).
- **Q2 — knob shape:** Option B, required knobs. Shared base 0.80 + shared clamp 0.70/1.0 + six per-family scales; eight new `JsonRequired` knobs; scale values are starting points, tuned after a first night. *(Revised by the 2026-12-30 review acceptance: seven knobs — the 0.70 floor is inert and dropped, §13.2.)*
- **Q3 — act beats:** they scale through the participating/facilitating families; no separate act knob (every husband-bound act already carries a group/facilitate tag). Multi-family match rule: most-specific wins (content tag outranks agenda tag; within specificity the family order decides).
- **Q4 — reason contribution:** the existing fact/dyad machinery is enough; no direct reason-progress write. A new `reason.permission` reason is wanted — it rises when he clears the room and encourages her without her knowing (entry/exit/progress/drift per §3.5). *(Reshaped by the 2026-12-30 review acceptance to the S1-A genesis-time entry, §13.2.)*

## 13.2 Review acceptance log (2026-12-30, operator accepted the review's recommendations)

- **S1-A accepted:** `reason.permission` is authored content-only with the genesis-time `agent(self)` entry (§3.5 payload); the ruled "rises when he clears the room" is carried by progress, the engine's runtime quantity. The runtime-activation pass (S1-B) and the deferral (S1-C) were not chosen. *(Corrected 2026-12-30 after implementation: the progress half is not delivered — the engine does not evaluate `ReasonDefinition.progress` (A2-02, filed as D-618); `reason.permission` is genesis-active only.)*
- **S2 accepted:** open/covert discriminator = `agenda:encourage` present/absent on `content:facilitate`; `humiliate.admit-it` resolves covert (D2).
- **S3 accepted:** `stag.joins` special-cases to participating (D3); the `agenda:encourage` branch is covert (`husband.encourage`); `stag.after` stays couple/presence.
- **S4 accepted:** `agenda:intimacy` leaves the aligned set explicitly, with the code comment and the pinning test (R10).
- **S5 accepted:** `HusbandMinUtility` dropped — seven knobs (D4).
- **S6 accepted:** both test helpers (`AgentDirectorTests`, `AgentDirectorMultiManTests`) seed the stance dims.
- **S7 — operator sign-off recorded:** the `EngineContentConverter` `DirectorPolicySettings` initializer gains the seven new knobs as part of D-613 (the D-568 converter gate is satisfied; `DECISIONS.md` D-613b).
- **D5 accepted:** participating scales on compersion only (no libido secondary term).
- **D6 open:** the `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7 SESSION LOG append is a trail item at implementation (R16) unless the operator rules D-613 out of that program's scope.
