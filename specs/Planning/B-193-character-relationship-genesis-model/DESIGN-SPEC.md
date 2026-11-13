# B-193 - Character, Relationship, and Session-Genesis Model: Design Spec

| Field | Value |
|---|---|
| Status | **ACCEPTED 2026-11-03** by the operator without amendments (ARCHITECTURE-V2 O-19); G1 check 3 is met. Binding for `DATA-MODEL.md` sections 4, 5, and 7 and for the S2 and S3 plans; `AgentState` / `DyadState` in `ARCHITECTURE-V2.md` section 9 are superseded by `DATA-MODEL.md` sections 4 and 6 |
| Owner | Architect (design); the operator accepts |
| Inputs | `README.md` in this folder (requirements, the analysis of all 46 profiles, operator decisions O-11..O-16); `ARCHITECTURE-V2.md` (A-38..A-47, I-18, I-19); `CONTENT-MIGRATION-PLAN.md` (fate-map row 16, section 6) |
| Consumers | `../B-170-rp-engine-holistic-analysis/DATA-MODEL.md` (sections 4, 5, 7), `SLICE-S2.md` / `TASKS-S2.md` (minimal genesis), `CONTENT-S2.md` (Party cast presets), the S3 plans (full model) |
| Binding rules | No script (I-18): nothing here is a stage, a counter, or an ordered list of situations. No fallback (I-01): every value has exactly one configured source; a missing value blocks the session start with a named diagnostic |

> **Amendment 2026-11-09 — Drama voyeur gate.** The disposition mapping below
> (`disposition.voyeurism`) is genesis state. The Drama prompt's voyeur gate is **not** that
> dimension: it is the scenario character's encounter profile (`CharacterProfile.HiddenVoyeur` or
> `EncounterStats["Voyeurism"] > 45`), resolved once at session creation by
> `DramaCastVoyeurResolver` and snapshotted as `CastMember.Voyeur` in `ResolvedSetupJson`. See
> `../B-170-rp-engine-holistic-analysis/DRAMA-LOCATION-BRIDGE-PLAN.md` §3.4. Presets such as
> `sexself.voyeur` remain genesis flavour; they do not decide the prompt gate.

---

## 0. Summary

Characters are built from **layers**. Each layer is filled from a **preset** (a named set of ranges, edited in guided
editors), from facts the **scenario states**, or - for anything the scenario leaves open - by **genesis** at every
session start. Presets combine freely, so a new kind of character is a new combination, never a new profile. Pairs of
characters get an **origin type** (how they know each other) and their attraction and friction come from
**compatibility rules** (the "click"). The spouses get a **sex life** that drifts. The **other man** has a standing
drive and a pursuit style, and his entanglement (fling, feelings, possessive) emerges from his dispositions and what
happens. Genesis turns all of this into a **session seed**, journaled as step 0, so every session starts from its own
world (A-45, A-46, I-19).

```mermaid
flowchart LR
    SC[Scenario: stated facts + starting cast] --> G[Genesis]
    P[Presets: ranges per layer] --> G
    O[Origin types + compatibility rules] --> G
    G -->|gap list| L[DramaGenesis LLM: narrative proposals]
    L --> V[Deterministic validation]
    G -->|seeded sampling| V
    V --> R[Review screen / auto-accept]
    R --> S[Session seed = step 0]
```

## 1. Principles

1. **Authored: dimensions, presets, origin types, compatibility rules, situations. Computed: outcomes.** This is what
   keeps the model from becoming themes v1/v2/v3 again (README section 4.7).
2. **One concept, one home.** Personality, sexual self, needs, circumstances, relationships, the marriage, and the
   starting arrangement are separate data. A profile that fused them is split (section 9).
3. **Numbers are sampled, stories are proposed.** Numeric values are drawn deterministically from preset ranges on
   seeded streams; the genesis LLM proposes only categorical and narrative items (origins the scenario leaves open,
   shared history, the sex-life type, backstory facts), always inside the allowed sets. This keeps genesis replayable.
4. **Hard limits never vary** (O-16). They are copied from the character unchanged; nothing samples, proposes, or
   edits them during genesis.
5. **Genesis never invents the cast** (O-14). It fills details for the agents the scenario carries. Off-screen people
   implied by an origin (for example the friend whose husband he is) are backstory facts, not agents.
6. **No click, no traction.** Attraction between two people is computed; intentions that pursue someone read it, so a
   pair that does not click simply never produces pursuit situations.

## 2. Character layers

Every agent, whatever its role, has the same layers. Roles differ only in which presets and agendas apply.

| # | Layer | Holds | Source order (one source per value) |
|---|---|---|---|
| 1 | Identity and voice | Name, age, look, job, life context, speech style, voice notes | Scenario character (stated) |
| 2 | Personality | Dispositions (section 3.1) | The character's personality preset options (one fixed preset, or several weighted options genesis draws from) -> ranges sampled per session |
| 3 | Sexual self | Libido, desires, fantasies, limits (hard / soft), attractions, sexual history | Character's sexual-self preset (ranges and pools) -> sampled per session; hard limits copied unchanged |
| 4 | Needs | Attention, intimacy, sexual, validation, novelty, security: start values | Computed at genesis by `NeedSeedRule` entries (CEL) from personality, sexual self, circumstances, and the marriage |
| 5 | Role drive | Pursuit and persistence (any role; the other man's role definition sets wide ranges) | Personality preset range -> sampled |
| 6 | Circumstances | Financial dependence, work load, children, single or married | Scenario (stated) or a circumstance preset or genesis proposal |
| 7 | Relationships | Per pair: origin type, shared history, the dyad vector (section 3.2) | Scenario (stated) -> origin type ranges -> compatibility rules -> genesis proposals for history |
| 8 | The marriage | Sex-life type, frequency, variety, initiative, each partner's satisfaction, love, commitment, climate | Scenario (stated, for example Becky and Ken "a few times a year") -> the couple's marriage preset options (drawn per session) -> ranges sampled |
| 9 | Starting arrangement | None, ongoing secret affair, open, hotwife, swinging, shared | Scenario or the operator at session creation - never a character preset |
| 10 | Backstory | Propositions with provenance `Genesis` (how they met, past events, prior infidelity, recent changes) | Genesis proposals; operator edits on review |

"Source order" is explicit inheritance (A-20), not a fallback chain: a value the scenario states overrides the range
of the preset it binds, and the review screen and the seed's provenance show which source set each value. Genesis
proposes only the items marked as proposable (section 8.1 step 6). If no source declares a required value, genesis
reports it as a gap; if the gap cannot be filled from an allowed source, the start is blocked (`GEN-xxx` diagnostics,
section 8.3).

## 3. Dimension registry (agent, dyad, couple)

All values are 0-100 unless stated. Every path is a `DimensionDefinition` catalog entry (owner type, range, clamp, help
text, S2 flag); `DATA-MODEL.md` section 5 gives the CEL path syntax. "S2" marks the subset the walking skeleton needs.

### 3.1 Agent dimensions

| Group | Dimension | Meaning | Legacy source | S2 |
|---|---|---|---|---|
| need | `need.attention` | Wants to be noticed and listened to | Description (L) | yes |
| need | `need.intimacy` | Wants emotional closeness | EmotionalEngagement + description (L) | yes |
| need | `need.sexual` | Unmet sexual desire right now | Desire (start) | yes |
| need | `need.validation` | Wants to feel desirable or admired | Description (L) | yes |
| need | `need.novelty` | Wants something new | Description (L) | yes |
| need | `need.security` | Wants stability; fears loss | Description, circumstances (L) | S3 |
| disposition | `disposition.warmth` | Friendliness, affection shown | Description (L) | yes |
| disposition | `disposition.impulseControl` | Acts on urges or holds back | Restraint | yes |
| disposition | `disposition.assertiveness` | Leads, insists, takes control | Dominance | yes |
| disposition | `disposition.selfRegard` | Self-respect; tolerance for being used | SelfRespect | S3 |
| disposition | `disposition.conscience` | Moral weight of betraying someone close | Loyalty | yes |
| disposition | `disposition.guiltProneness` | How strongly guilt follows a transgression | PostEncounterGuilt (wife); description (L) | yes |
| disposition | `disposition.discretion` | Care in concealing; opposite of bragging | DiscoveryCaution (wife); HusbandAwareness (other man) | yes |
| disposition | `disposition.riskTolerance` | Willing to act where discovery is possible | 100 - DiscoveryCaution (wife); RiskTolerance (husband); DiscoveryRisk (other man) | yes |
| disposition | `disposition.attentiveness` | Attends to a partner's needs | Attentiveness (husband); description (L) | yes |
| disposition | `disposition.perceptiveness` | Notices cues (feeds noticing checks) | Awareness (husband); description (L) | yes |
| disposition | `disposition.jealousy` | Reacts to rivals | Description (L) | yes |
| disposition | `disposition.exhibitionism` | Enjoys being seen | Exhibitionism | S3 |
| disposition | `disposition.voyeurism` | Enjoys watching | Voyeurism | S3 |
| disposition | `disposition.compersion` | Pleasure in a partner's pleasure with others | mean(Acceptance, Encouragement) | yes |
| disposition | `disposition.receptivity` | Open to being approached | SeductionReceptivity | yes |
| disposition | `disposition.boundaryFirmness` | How firmly soft limits hold | BoundaryFirmness | yes |
| disposition | `disposition.attachment` | How easily sex becomes feelings | EmotionalEngagement (wife); description (L) | yes |
| disposition | `disposition.possessiveness` | Wants exclusive claim on a lover | Description (L) | S3 |
| disposition | `disposition.sociability` | Seeks company; enjoys the party | Description (L) | yes |
| disposition | `disposition.manipulativeness` | Uses others' weaknesses as leverage | MarriageContextUse (other man); description (L) | S3 |
| drive | `drive.pursuit` | Creates openings (high) vs waits for them (low) | Archetype text (L) | yes |
| drive | `drive.persistence` | Tries again after a refusal (never overrides the refusal) | PersistencePastLimits | yes |
| sex | `sex.libido` | Baseline desire level | Desire | yes |
| affect | `affect.arousal`, `affect.guilt`, `affect.thrill`, `affect.tension`, `affect.jealousy`, `affect.intoxication`, `affect.confidence` | Runtime feelings; start values from `AffectSeedRule` entries | - (new) | yes |
| circumstance | `circ.financialDependence`, `circ.workLoad` | Material constraints | Trapped, Workaholic (split out) | S3 |

Non-numeric agent data:

| Item | Shape | Notes |
|---|---|---|
| Desires, fantasies | Weighted tag pools + a count range per character; sampled per session | Tags come from the `Vocabulary` list `sexual-tags`, converted from the legacy vocabularies (climax beats, positions, finish vocabularies, theme keywords) and the corpus |
| Limits | `{Tag, Hard: bool}` list | Hard limits copied unchanged (O-16) and compiled into `BoundaryRule` entries scoped to the agent; soft limits lower propensities through `disposition.boundaryFirmness` |
| Attractions | Tag list (`attraction-tags` vocabulary: confidence, humor, kindness, power, youth, experience, vulnerability, persistence) | What draws this person; used by compatibility rules |
| Trait tags | Tag list per personality preset | What others see in this person; matched against attractions |
| Sexual history | Backstory propositions (prior partners band, prior infidelity yes / no and with whom) | Genesis proposals |
| Single or married | Circumstance; a married other man has an off-screen spouse (backstory) unless the cast includes her | O-14 |

### 3.2 Dyad dimensions (per ordered pair unless "sym")

| Dimension | Meaning | Set by | S2 |
|---|---|---|---|
| `trust` | Expects good faith | Origin type range, then compatibility rules | yes |
| `closeness` | Emotional closeness | Origin type range, then compatibility rules | yes |
| `attraction` | Sexual / romantic pull toward the other | Compatibility rules + seeded variance | yes |
| `resentment` | Accumulated grievance | Marriage preset (spouses); 0 otherwise | yes |
| `power` | Leverage over the other (50 = even) | Origin type (her boss, his boss) | S3 |
| `commitment` | Bound to the relationship | Marriage preset (spouses) | yes |
| `love` | Attachment that survives dissatisfaction; sizes guilt and regret | Marriage preset (spouses); grows through events for lovers | yes |
| `respect` | Regard for the other | Origin type + compatibility rules | S3 |
| `rivalry` | Competes with the other (husband and other man) | Personality + events | S3 |
| `familiarity` (sym) | How well they know each other | Origin type range | yes |
| `access` (sym) | How easily they can be alone together | Origin type range, then world facts at runtime | yes |
| `friction` (sym) | Clash of styles | Compatibility rules | yes |
| `stakes` (sym) | What discovery would destroy | Origin type range | yes |

The other man's conscience toward the husband is not a separate number: guilt effects scale with
`disposition.conscience x dyad(otherMan, husband).closeness`, so a best friend feels it and a stranger does not.

### 3.3 The couple (spouses, and any pair with an established sex life)

| Item | Shape | S2 |
|---|---|---|
| `intimacy.type` | Enum: `vanillaPlain`, `routine`, `deadBedroom`, `activeRegular` | yes |
| `intimacy.frequency` | 0-100 (0 = never, 100 = daily) | yes |
| `intimacy.variety` | 0-100 | S3 |
| `intimacy.initiativeBalance` | 0-100 (0 = he always initiates, 100 = she does) | S3 |
| `intimacy.satisfaction` | Per partner, 0-100, independent ("four climates") | yes |

Drift rules (`DriftRule` entries) connect the couple to reasons: low frequency raises the unmet `need.intimacy` and
`need.sexual`; low satisfaction feeds the neglect and needs-gap reasons; a desires-versus-limits mismatch between the
spouses feeds fantasy seeking; routine feeds novelty; an unsatisfied husband feeds his own temptation and the hotwife
wish. Love is separate from satisfaction: she can love him and still cross; love sets the size of guilt and regret.

## 4. Presets (O-11: 6-8 per role, built from the 46)

A preset fills ranges for one layer. A character (`CharacterDefinition`: Becky, Dean, Ken, Sam, a scenario's husband)
offers one personality preset and one sexual-self preset - or several weighted options that genesis draws from per
session - and may narrow ranges or add stated facts. A couple offers its marriage preset options the same way. Presets
are `CharacterPreset` catalog entries with `Layer` = `Personality` | `SexualSelf` | `Marriage` | `Circumstance` and
`Roles` = the roles they suit.

### 4.1 Range rule for converted presets

The converter (deterministic, `CONTENT-MIGRATION-PLAN.md` row 16) maps each source profile's stats through the
section 3.1 sources to a centre value. Range = centre +/- 10 for a single source; for merged presets
[min(centres) - 5, max(centres) + 5]; clamped to 0-100. Dimensions with no legacy stat come from an L conversion of the
description and notes (centre + range proposed, validated against the registry). The operator tunes ranges in the
guided editor afterwards.

### 4.2 Wife personality presets (8)

| Preset | Sources | Character in one line | Trait tags |
|---|---|---|---|
| `wife.devoted` | Loyal Good Wife | Devoted; betrayal distresses her | kindness, steadiness |
| `wife.reserved` | Shy / Reserved; Prude (low end) | Guarded; needs trust and safety first | reserve, propriety |
| `wife.curious` | Curious / Exploring | Wonders what else there is | curiosity, playfulness |
| `wife.drifting` | Drifting | Not looking, not resisting; carried by circumstance | passivity, ease |
| `wife.confident` | Empowered / Confident; Vixen (personality part) | Knows what she wants; enjoys attention | confidence, humor |
| `wife.calculating` | Manipulative / Calculated; Trophy (personality part) | Deliberate; sex as leverage | control, poise |
| `wife.uninhibited` | Nymphomaniac; Slut Wife / Hotwife (personality part) | Acts on desire; low restraint | boldness, sensuality |
| `wife.conflicted` | Religious / Guilt-Ridden | Can cross; the guilt is devastating | earnestness, faith |

### 4.3 Husband personality presets (8)

| Preset | Sources | Character in one line |
|---|---|---|
| `husband.caring` | Caring / Supportive | Attentive and warm |
| `husband.controlling` | Controlling | Needs to direct; jealous |
| `husband.inexperienced` | Young / Inexperienced | Eager, unsure, easily outshone |
| `husband.resentful` | Resentful / Bitter (personality part) | Holds grievances; withdraws |
| `husband.distracted` | Workaholic (personality part) | Cares, but his mind is elsewhere |
| `husband.oblivious` | Oblivious / Inattentive; Oblivious (merged) | Misses cues |
| `husband.confident` | Stag / Confident (personality part) | Secure; not threatened by other men |
| `husband.watchful` | Suspicious (disposition part only) | Perceptive and jealous; the suspicious *belief* is reachable, never a start state |

### 4.4 Other-man personality presets (8)

| Preset | Sources | Pursuit | Entanglement leaning (from dispositions, not an enum) |
|---|---|---|---|
| `om.charmer` | The Charmer; The Jedi Master (manipulative high end) | high | attachment low-mid, possessiveness low |
| `om.dominant` | The Bull; The Confident Cocky Guy | high | attachment low, possessiveness mid |
| `om.rival` | The Rival | high | possessiveness high, rivalry with the husband |
| `om.nice-guy` | The Nice Guy; Coworker (personality part) | low | attachment high |
| `om.vulnerable` | The Vulnerable / Needy Guy | low | attachment high, possessiveness mid |
| `om.experienced` | The Experienced Older Man | mid | attachment low |
| `om.eager` | The Young Eager Guy | mid-high | attachment mid-high |
| `om.awkward` | The Nerd | low | attachment high |

Strategy is the continuum `drive.pursuit` (pursuer high, opportunist low, mixed in between). Entanglement is not
chosen: a fling, catching feelings, or turning possessive emerges from `disposition.attachment`,
`disposition.possessiveness`, `love` growth, and events, and the arc recognizer names it afterwards (section 7).

### 4.5 Background presets (new, 4)

`bg.host` (sociable, attentive to guests), `bg.guest` (sociable, low discretion - gossip), `bg.observant-friend`
(perceptive, discreet), `bg.reveller` (low impulse control, drinks). Generated for The Party in S2 (the supporting
cast does not exist in legacy data).

### 4.6 Sexual-self presets (cross-role, 7)

`sexself.low-libido` (Dutiful / Asexual), `sexself.balanced` (new), `sexself.high-libido` (Nymphomaniac),
`sexself.exhibitionist` (Slut Wife / Hotwife), `sexself.sharing` (Vixen; Stag), `sexself.voyeur` (Hidden Voyeur),
`sexself.cuckold` (Cuckold; Fantasy-Driven / Hotwife; Proud Hotwife Partner), `sexself.swinger` (Swinger; Swinger
Fantasy). Each holds a libido range, weighted desire and fantasy pools with count ranges, typical soft limits, and
attraction tags. Hard limits are never in a preset: they belong to the character (template or scenario character).

### 4.7 Marriage, circumstance, and arrangement presets

| Preset | Layer | Sources | Sets |
|---|---|---|---|
| `marriage.warm` | Marriage | new | High love and commitment, `activeRegular` or `routine`, satisfaction mid-high |
| `marriage.routine` | Marriage | new | Love mid-high, `routine`, satisfaction mid |
| `marriage.neglected` | Marriage | Neglected Wife; Workaholic (marriage part) | Her `need.attention` and `need.intimacy` high, his attentiveness low, `deadBedroom` or `vanillaPlain`, her satisfaction low |
| `marriage.cold-war` | Marriage | Resentful / Bitter (marriage part) | Resentment both ways, low closeness, `deadBedroom` |
| `marriage.status` | Marriage | Trophy / Status-Conscious (marriage part) | Love low, commitment to the lifestyle, satisfaction mid |
| `marriage.recovering` | Marriage | Trying-to-Recover | Past neglect as backstory, his attentiveness rising, her trust low-mid |
| `circ.financially-dependent` | Circumstance | Trapped / Financially Dependent | `circ.financialDependence` high, `need.security` high, stakes high |
| `circ.long-hours` | Circumstance | Workaholic (circumstance part) | `circ.workLoad` high, intimacy frequency lowered |
| Arrangements: `none`, `secret-affair` (Cheating Wife: she has an ongoing affair with a named cast member or an off-screen person), `open`, `hotwife` (Fantasy-Driven / Hotwife, Proud Hotwife Partner, Slut Wife / Hotwife), `swinging` (Swinger, Swinger Fantasy), `shared` (Stag / Confident, Vixen) | Arrangement | as listed | Which acts are sanctioned, what the husband knows and believes, boundary scope |

## 5. Origin types (O-13: 15)

An `OriginType` entry sets start ranges for the pair (bands: Low 10-30, Mid 35-65, High 70-90) and declares stakes,
discovery channels, and implied off-screen relations. "Husband" columns refer to the other man's dyad with the
husband.

| Origin type | Access | Husband trust / closeness | Wife familiarity | Stakes | Discovery channels | Implied off-screen relation |
|---|---|---|---|---|---|---|
| `origin.husband-best-friend` | High | High / High | High | High (friendship + marriage) | husband-direct, mutual-friends | - |
| `origin.husband-acquaintance` | Mid | Mid / Low | Low | Mid (social standing) | mutual-friends | - |
| `origin.husband-new-friend` | Mid | Mid / Mid | Low | Mid (new friendship) | husband-direct | - |
| `origin.wife-friend` | High | Mid / Low | High | Mid (her circle) | her-friends | - |
| `origin.wife-acquaintance` | Low | Low / Low | Mid | Low | mutual-acquaintances | - |
| `origin.wife-coworker` | High on workdays | Low / Low | Mid-High | High (her job, reputation) | coworkers | - |
| `origin.friends-husband` | Mid | Mid / Mid | Mid | High (two marriages + a friendship) | his-wife, mutual-friends | His wife (her friend), unless the cast includes her |
| `origin.random-man` | Low (situational only) | none | none | Low (anonymity), public exposure | witnesses-present | - |
| `origin.neighbor` | High (proximity) | Mid / Low | Mid | Mid (neighborhood; ongoing proximity) | neighbors, sightlines | - |
| `origin.her-ex` | Low-Mid | Low / Low | High (shared intimate history) | High (jealousy trigger) | old-friends | Prior relationship as backstory intimacy facts |
| `origin.her-boss` | High (work) | Low / Low | Mid | High (her livelihood); power to him | coworkers | - |
| `origin.husband-boss-coworker` | Mid (work events) | Mid / Low | Low-Mid | High (his career); power over the husband | husband-workplace | - |
| `origin.club-acquaintance` | Mid (scheduled) | Low / none | Mid | Low | club-members | - |
| `origin.service-worker` | High during the service, private | Low / none | Low, grows | Low; discovery at home | schedule, neighbors | - |
| `origin.family-friend` | Mid (family events) | Mid-High / Mid | Mid | High (family relations) | family | - |

- **Backstory intimacy.** `origin.her-ex` seeds prior intimacy facts with provenance `Genesis` and the flag
  `Backstory`. The per-pair escalation order counts them, so the pair "rekindles" rather than starting from a first
  touch (A-41).
- **Discovery channels** are tags. Background agents and `World` storylets that can carry gossip or sightings declare
  the channels they serve; a channel with no carrier in the cast simply has no effect.
- **Power** (`origin.her-boss`, `origin.husband-boss-coworker`) raises fear of consequences. What may be depicted
  under a power imbalance is decided by the operator's boundary rules, not by this catalog.

## 6. Compatibility rules (the click)

`CompatibilityRule` entries are evaluated at genesis for every ordered pair that can become intimate (by role binding
and arrangement), in catalog order, each adding to the pair's start values:

```text
CompatibilityRule { Id, Version, Description, Applies: CEL bool over (a, b),
  Effects: { Dimension: attraction | friction | trust | closeness | respect, Amount: CEL number }[] }
```

Seeded starter set (S2 uses rules 1-6 and 12; S3 adds the rest):

| # | Rule | Effect on a -> b |
|---|---|---|
| 1 | Her attention need meets his attentiveness | attraction += f(a.need.attention, b.disposition.attentiveness) |
| 2 | Her validation need meets his warmth and confidence | attraction += f(a.need.validation, b.disposition.warmth, b.affect.confidence) |
| 3 | Shared desires | attraction += k x count(a.desires and b.desires) |
| 4 | Her fantasies match his desires | attraction += k2 x count(a.fantasies and b.desires) |
| 5 | His desires hit her hard limits | friction += k3 x count(b.desires and a.hardLimits) |
| 6 | Attraction tags match trait tags | attraction += k4 x count(a.attractions and b.traitTags) |
| 7 | Novelty: he differs from her husband | attraction += f(a.need.novelty, distance(b, spouse(a))) |
| 8 | A guarded woman meets a pushy man | friction += f(a.disposition.boundaryFirmness, b.drive.pursuit) |
| 9 | A guarded woman meets a patient man | trust += f(a.disposition.boundaryFirmness, 100 - b.drive.pursuit, b.disposition.warmth) |
| 10 | Nurture meets vulnerability | closeness += f(a.disposition.warmth, b.need.validation) |
| 11 | Libido match | attraction += f(abs(a.sex.libido - b.sex.libido)) |
| 12 | Seeded variance | attraction += draw on stream `genesis.click` within the configured spread (`EngineSettings.genesisClickSpread`) |

Coefficients (`k`, `f` shapes) are CEL in the entries - nothing is hardcoded. The review screen shows the result as a
click matrix with a plain-language band per pair; the bands are display only and never gate anything.

## 7. The other man and the endings

### 7.1 Agendas (initiator intentions; storylet tags)

| Agenda tag | Intention (CEL sketch over his own state and view) | Typical situations |
|---|---|---|
| `agenda:pursue` | attraction x need.sexual x pursuit, minus conscience x closeness(husband) and fear of discovery | Invite her to dance, refill her drink, get her alone, a private compliment |
| `agenda:opportunity` | attraction x need.sexual, only when the world opened something (`alone(self, her)`, a `World` opportunity fact) | Join her where she is alone; follow her out |
| `agenda:befriend` | warmth x attraction, pursuit low | Long conversation, listen, help |
| `agenda:back-off` | after a refusal: confidence low or conscience high | Keep distance, apologize, leave the room |
| `agenda:brag` | discretion low and a recent crossing | Tells a background guest (a leak through a discovery channel) |
| `agenda:more-time` | attachment x love(self -> her) | Asks to meet again, texts, lingers |
| `agenda:claim` | possessiveness x attachment x rivalry(husband) | Pressure to leave him, provoke the husband |
| `agenda:socialize` | sociability | Games, drinks, talk with other guests (not about her) |

`drive.persistence` sets how soon `agenda:pursue` can hold again after a refusal (the cooldown is CEL over
persistence); it never changes her answer, which is her own seeded check, and hard boundaries always hold.

### 7.2 Endings (O-15) and arc recognizers

| Ending (O-15) | Recognizer | Basin id | S2 (The Party) |
|---|---|---|---|
| A fling that ends | `arc.affair` (wife x other man) | `fling-ended` | yes |
| He catches feelings | `arc.affair` | `feelings` | yes |
| He tries to take her away | `arc.affair` | `take-her-away` | S4 |
| She leaves her husband for him | `arc.affair` | `she-leaves` | S5 (multi-day) |
| Hidden ongoing affair | `arc.affair` | `hidden-ongoing` | yes |
| She recommits | `arc.affair` | `recommits` | yes |
| Discovered and confronted | `arc.discovery` (husband x wife x other man) | `confronted` | yes |
| The husband discovers and pretends not to know | `arc.discovery` | `pretends` | yes |
| Open arrangement / hotwife | `arc.sanctioned` | `open` | yes |
| The husband joins in | `arc.sanctioned` | `joins` | yes |
| The husband's revenge affair | `arc.revenge` (husband x guest) | `revenge` | S4 |
| The marriage ends | `arc.discovery` / `arc.affair` | `separation` | S5 |
| "Surprise me" | every recognizer | `unnamed` | yes |

Every recognizer declares at least two basins and its required `UnnamedBasin` entry (an explicit catalog entry with its
own closing storylet that summarizes from the facts - never a silent default). Basins are CEL predicates over facts and
state at completion; nothing reads them during selection (A-38).

## 8. Session genesis

### 8.1 Flow (A-45; O-12)

| # | Step | Kind | S2 | S3 |
|---|---|---|---|---|
| 1 | Load the scenario's `ScenarioSetup` and starting cast; pin catalog versions | Pure + I/O | yes | yes |
| 2 | Validate the setup (section 8.3); a missing cast or required role blocks | Pure | yes | yes |
| 3 | Gap analysis: list every required layer value no source declares | Pure | yes | yes |
| 4 | Draw one preset per layer where a character or couple offers several options, then sample numeric values and desire / fantasy sets from the ranges and pools (streams `genesis.sample`, `genesis.click`) | Pure (seeded) | yes | yes |
| 5 | Compute needs and affect start values (`NeedSeedRule`, `AffectSeedRule`) and dyad values (origin ranges, then compatibility rules) | Pure | yes | yes |
| 6 | `DramaGenesis` LLM call: proposals for the open categorical and narrative items (origins left open, shared history, sex-life type, backstory propositions, arrangement details) as JSON with a rationale per item, constrained to the allowed sets | LLM | yes | yes |
| 7 | Validate the proposals (schema, allowed sets, ranges, contradiction rules); invalid proposals are repaired once with the violations, then the start is blocked | Pure + LLM | yes | yes |
| 8 | Review screen (default), or auto-accept (auto-play and the first-run test) | UI | yes | yes |
| 9 | Interview mode on request: one question at a time; answers become `Operator` provenance | UI + LLM | - | yes |
| 10 | Persist the seed; journal it as step 0; the session can start | I/O | yes | yes |

### 8.2 Review screen (O-12; guided-editor standard, `ARCHITECTURE-V2.md` section 18.1)

- **Sections**: the cast (presets, identity) - each person's sexual self (sampled desires and fantasies, fixed hard
  limits shown locked) - relationships (origin, history, vector) - the marriage (sex-life type, frequency, each
  partner's satisfaction, love, commitment, a one-paragraph climate summary) - the click matrix - likely reasons (which
  reasons are active or close, and why) - the arrangement - backstory facts - diagnostics.
- **Every value** shows its provenance badge (`Scenario`, `Preset`, `Rule`, `Genesis`, `Operator`) and help text.
- **Actions**: accept and start; edit a value (pickers and sliders, never raw ids or JSON); re-roll one section (a new
  draw on that section's stream index); regenerate the narrative proposals; "interview me" (S3); start from the seed
  of an earlier session (pin); cancel.
- **Errors block** the accept button and name the field; **warnings** (for example "no reason can become active with
  this seed - the likely ending is that nothing happens") inform but do not block, because a story where nothing
  happens is a valid basin.

### 8.3 Validation rules and diagnostics

| Code | Rule | Blocks start |
|---|---|---|
| `GEN-001` | The scenario has a starting cast (O-14) | yes |
| `GEN-002` | Every role the scenario's storylets and recognizers bind is filled by a cast member | yes |
| `GEN-003` | Every principal agent has a personality preset and a sexual-self preset, or declares every required dimension | yes |
| `GEN-004` | Every principal pair the recognizers bind has an origin type (stated or proposed) | yes |
| `GEN-005` | Every married couple in the cast has a marriage preset or stated sex-life values | yes |
| `GEN-006` | Every principal agent declares its hard limits (an explicit empty list is valid) | yes |
| `GEN-007` | Every value is inside its registry range and its preset range | yes |
| `GEN-008` | Contradiction rules (`GenesisRule` entries, CEL): for example `marriage.neglected` with `husband.caring` needs a backstory that explains it (`marriage.recovering` or a recent change) | yes, until resolved or explained |
| `GEN-009` | Proposals stay inside the allowed sets (origin types, vocabulary tags, arrangements) | yes |
| `GEN-010` | Hard limits in the seed equal the character's hard limits | yes |
| `GEN-011` | Genesis output agents are a subset of the scenario cast | yes |
| `GEN-W01` | No reason track can become active at the seed (warning) | no |
| `GEN-W02` | No pair clicks (every attraction in the lowest band) (warning) | no |

### 8.4 Session seed contract

```text
GenesisSeed {
  SessionId, ScenarioId, SetupVersion, PinnedCatalog { kind -> {entryId -> version} },
  SeedValue (64-bit), Mode (Review | AutoAccept | Interview), AcceptedBy (Operator | AutoAccept), AcceptedUtc,
  Agents: AgentSeed[], Dyads: DyadSeed[], Couples: CoupleSeed[], Arrangement: ArrangementSeed,
  Backstory: PropositionSeed[], Reasons: ReasonSeed[], Diagnostics: Diagnostic[],
  Provenance { path -> {Source (Scenario | Preset | Rule | Genesis | Operator), Ref, StreamDraw?, LlmCallId?} },
  GenesisLlmCallIds[], DerivedFromSessionId? }
AgentSeed { AgentId, Role, Control (Engine | Operator), PresetRefs {personality, sexualSelf, circumstance?},
  Dimensions { path -> value }, Desires[], Fantasies[], Limits {tag, hard}[], Attractions[], TraitTags[], Voice }
DyadSeed { A, B, OriginTypeId, Vector { dim -> value }, HistoryPropositionIds[] }
CoupleSeed { A, B, Type, Frequency, Variety, InitiativeBalance, Satisfaction { agentId -> value }, MarriagePresetRef }
```

- The seed is immutable once accepted. Re-running genesis creates a new session (or, before the first step, replaces
  the unaccepted draft).
- **Determinism**: same seed value + same pinned catalog versions + the journaled `DramaGenesis` output = the same
  seed and the same step-0 state hash.
- **Pin**: "start from the seed of session X" copies its seed (new `SessionId`, `DerivedFromSessionId` = X) - the
  same world, new story draws.

## 9. Conversion map for the 46 profiles (fate-map row 16)

| Profile | Becomes |
|---|---|
| Husband: Caring / Supportive | `husband.caring` |
| Husband: Controlling | `husband.controlling` |
| Husband: Young / Inexperienced | `husband.inexperienced` |
| Husband: Resentful / Bitter | `husband.resentful` + `marriage.cold-war` |
| Husband: Workaholic | `husband.distracted` + `circ.long-hours` + `marriage.neglected` (marriage part) |
| Husband: Oblivious / Inattentive; Oblivious | `husband.oblivious` (merged) |
| Husband: Stag / Confident | `husband.confident` + `sexself.sharing` + arrangement `shared` |
| Husband: Cuckold | `sexself.cuckold` + arrangement option |
| Husband: Fantasy-Driven / Hotwife; Proud Hotwife Partner | `sexself.cuckold` (merged pools) + arrangement `hotwife` |
| Husband: Hidden Voyeur | `sexself.voyeur` |

The preset map above is **genesis flavour**. It does not set the Drama prompt gate; that gate is the
scenario character's encounter profile, snapshotted as `CastMember.Voyeur` (see the amendment at the
top of this spec).
| Husband: Swinger Fantasy; Swinger | `sexself.swinger` + arrangement `swinging` |
| Husband: Shocked / Confused | Reachable state: contract texture for the `confronted` basin (not a preset) |
| Husband: Suspicious | `husband.watchful` (disposition part); the suspicious belief is reachable, never a start state |
| Husband: Trying-to-Recover | `marriage.recovering` |
| Wife: Loyal Good Wife | `wife.devoted` |
| Wife: Shy / Reserved; Prude | `wife.reserved` |
| Wife: Curious / Exploring | `wife.curious` |
| Wife: Drifting | `wife.drifting` |
| Wife: Empowered / Confident | `wife.confident` |
| Wife: Vixen / Confident | `wife.confident` (personality part) + `sexself.sharing` + arrangement `shared` |
| Wife: Manipulative / Calculated | `wife.calculating` |
| Wife: Trophy / Status-Conscious | `wife.calculating` (personality part) + `marriage.status` |
| Wife: Nymphomaniac | `wife.uninhibited` + `sexself.high-libido` |
| Wife: Slut Wife / Hotwife | `wife.uninhibited` (personality part) + `sexself.exhibitionist` + arrangement `hotwife` |
| Wife: Religious / Guilt-Ridden | `wife.conflicted` |
| Wife: Dutiful / Asexual | `sexself.low-libido` |
| Wife: Neglected | `marriage.neglected` (the husband's behavior moves to the marriage); her dispositions widen the ranges of the nearest wife personality preset (nearest by distance over the mapped dimensions, computed by the converter) |
| Wife: Trapped / Financially Dependent | `circ.financially-dependent` |
| Wife: Cheating Wife | Arrangement `secret-affair` or backstory "prior infidelity" (never a starting identity) |
| Other man: The Charmer; The Jedi Master | `om.charmer` |
| Other man: The Bull; The Confident Cocky Guy | `om.dominant` |
| Other man: The Rival | `om.rival` |
| Other man: The Nice Guy | `om.nice-guy` |
| Other man: The Vulnerable / Needy Guy | `om.vulnerable` |
| Other man: The Experienced Older Man | `om.experienced` |
| Other man: The Young Eager Guy | `om.eager` |
| Other man: The Nerd | `om.awkward` |
| Other man: The Boss / Authority Figure | `origin.her-boss` (+ suggested pairing `om.dominant`) |
| Other man: The Coworker | `origin.wife-coworker` (+ suggested pairing `om.nice-guy`) |
| Other man: The Ex-Boyfriend | `origin.her-ex` (+ suggested pairing `om.charmer`) |

Notes:

- Render instructions in profile notes ("do not write them as suspicious", "will NOT interrupt", explicit acts) are
  not copied into presets. Where they describe a real disposition, the L conversion turns them into dimension ranges;
  where they script prose, they are dropped (A-43).
- Descriptions are kept as each preset's voice and help text.
- A conversion test asserts every one of the 46 legacy profile ids appears in at least one entry's provenance.

## 10. Ordinary life and per-role agendas

Ordinary life is what these people do in this scenario (README section 4.5). Every principal agent gets at least two
agendas that are not about the transgression (NS-3). The Party (S2):

| Role | Non-transgression agendas | Transgression-related agendas |
|---|---|---|
| Wife | `agenda:socialize`, `agenda:couple-time` (with her husband), `agenda:keep-distance` (avoid temptation), `agenda:look-after-self` (leave, get air, bed) | `agenda:attention-seeking`, `agenda:conceal`, `agenda:confess` |
| Husband | `agenda:socialize`, `agenda:games`, `agenda:couple-time`, `agenda:drink` | `agenda:watchful`, `agenda:confront`, `agenda:encourage` (sanctioned arrangements only) |
| Other man | `agenda:socialize`, `agenda:befriend` | `agenda:pursue`, `agenda:opportunity`, `agenda:brag`, `agenda:more-time`, `agenda:claim`, `agenda:back-off` |
| Background | `agenda:host`, `agenda:socialize`, `agenda:games`, `agenda:gossip`, `agenda:retire` | - (they notice and tell; they do not transgress in S2) |
| World | Party schedule events (arrivals, games, the hot tub, food, people leaving, bedtime), interruptions, opportunities | - |

## 11. Added checks

| Check | Where | Pass condition |
|---|---|---|
| Different seeds | G2 check 9 (`EXECUTION-PLAN.md`) | Two sessions of The Party start from different seeds: at least one origin, sex-life value, or desire set differs |
| Seed replay | Unit test | A pinned seed reproduces the identical step-0 state hash |
| Hard limits fixed | Unit test over 50 genesis runs | Hard limits equal the character's in every run |
| No cast invention | Unit test | Seed agents are a subset of the scenario cast in every run |
| Click spread | Headless test over 200 seeds | For the Becky-Dean pair, attraction spans at least three display bands |
| Profile coverage | Conversion test | All 46 profile ids appear in preset, origin, arrangement, or backstory provenance |
| Genesis blocks on gaps | Unit tests | Each `GEN-001`..`GEN-011` fires on a crafted setup and names the field |

## 12. What is built when

| Item | S2 (minimal) | S3 (full) |
|---|---|---|
| Registry | Dimensions marked S2 | All |
| Presets | Party cast: `wife.*`, `husband.*`, `om.*` presets the Party binds, plus the 4 background presets | All presets from the 46 |
| Origin types | The 15 entries (data is small; all seeded in S2) | Tuned |
| Compatibility rules | 1-6, 12 | All 12 |
| Couple | Type, frequency, satisfaction | + variety, initiative balance |
| Genesis | Steps 1-8, 10; review screen and auto-accept | + interview, click preview with headless what-if, contradiction suggestions |
| Recognizers / basins | `arc.affair`, `arc.discovery`, `arc.sanctioned` with the S2 basins | + `take-her-away`, `revenge`, `she-leaves`, `separation` |

## 13. Acceptance by the operator (G1)

Accepted by the operator on 2026-11-03 without amendments (O-19): the layer list (section 2), the preset lists
(section 4), the origin-type effects (section 5), the compatibility starter set (section 6), the ending-to-basin map
(section 7.2), the review screen (section 8.2), and the conversion map (section 9). This spec is binding for
`DATA-MODEL.md` sections 4, 5, and 7 and for the S2 and S3 plans; later changes go through change control
(ARCHITECTURE-V2 section 25).
