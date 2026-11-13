# B-193 - Character, Relationship, and Session-Genesis Model (dedicated design round)

| Field | Value |
|---|---|
| Backlog | B-193 |
| State | `designed` - operator decisions recorded 2026-11-03 (section 7); `DESIGN-SPEC.md` written and **accepted by the operator 2026-11-03** (O-19; G1 check 3 met). Implemented by B-187, B-189, B-192 |
| Parent | B-170 Drama Engine (`specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md`, decisions A-45..A-47) |
| Why | Restores the operator directive in `DESIGN-QUESTIONS-2026-11-02.md` F.11 ("the gaps get their own design discussion ... not squeezed into W3"). Round 4 folded this work into one W3 table row and cut session genesis to a late, optional step (finding X3). |
| Blocks | The agent, dyad, and genesis entities of `DATA-MODEL.md` (planning deliverable P1). The S2 data-model subset cannot freeze (gate G1) until this spec is accepted. |
| Inputs | README Part 1b requirements 2, 4, 6, 9-13; DESIGN-QUESTIONS F.3, F.4, F.5, F.7-F.12; B-174 spec (actor model); the 46 `CharacterProfiles` (section 3; query `DreamGenClone.DbQuery/queries/b170-character-profiles-full.sql`) |

## 1. The operator's requirements (2026-11-02/03, restated 2026-11-03)

- **Every character is an actor.** "All characters should use the actor model or agent; these things need to come from
  the other man profiles and the scenario RP session setup."
- **Where the other man comes from.** He may be the husband's best friend, an acquaintance, a new friend, the wife's
  friend, acquaintance, or coworker, her friend's husband, or a random person in the right place at the right time.
- **What drives him.** "Other men want to have sex with women; it drives them in the world scenario, always looking for
  opportunities. Some will work for it and pursue, others are opportunistic."
- **Click.** Between the wife's personality and an other man, "some may click, others may not".
- **Where it goes.** A fling, catching feelings, or trying to take her away.
- **Not the themes again.** "We do not have to fit what exists into the new"; profiles can be redone, few or many, with
  whatever is needed added. "I don't want to end up with the same thing as the themes V1, V2, V3, just to have similar
  but different outcomes."
- **Session start builds the world.** The RP session start analyses gaps, asks questions, and fills in backstory,
  relationship origins, and character backgrounds - LLM-driven - so the scenario, characters, and backstory have the
  information they need before the session begins. This is where the different outcomes come from.
- **People with a sex life.** Characters have sexual desires, fantasies, and limits. The husband and wife have a sex
  life - vanilla and plain, routine, dead bedroom, or active and regular - and each may be satisfied or not. It
  contributes to the cheating directly or indirectly.
- **Ordinary life depends on the scenario.** A dinner party spanning one night has no supper-time or bedtime routines;
  ordinary life there is two married people interacting at a dinner party.

## 2. Where each concept lives today

| Concept | Recorded in | Binding architecture today | Gap |
|---|---|---|---|
| Every character is an actor | README req 2, 4; F.10 section 1; B-174 Option B | Agents with their own state, knowledge (view), memory, and intentions; the LLM speaks for each character from that character's view; interrogation (W7) | None for the principle. Persistent, always-running LLM agents (B-174 Option A) stay deferred |
| Other-man origin taxonomy | F.10 section 1 | `DyadState.Origin` is a bare field | No origin-type catalog: an origin has no effect on access, trust, stakes, discovery channels, or conscience |
| Base drive + pursuer / opportunist | F.10 section 1 | Initiator intentions (A-39) and `World` opportunities could express it | Not in any contract: no role drive, no explicit strategy dimension |
| Click | F.4, F.5, F.10 | "Dyad attraction/friction computed at genesis" | No compatibility rules |
| Fling / feelings / take her away | F.10 section 1 | Basins (A-42) listed other endings | Entanglement tendency and these endings not modeled |
| Profiles as priors, not scripts | F.11 | Content plan migrated "all 46 priors" as they are | The profile shape was never redesigned (section 3) |
| Session genesis | README req 11; F.11 (7-step design) | Reduced to "v1", placed in S7, then called optional in round 4b | Restored by A-45 / A-46; this spec designs it |
| Sexual self + marital sex life | README req 12; F.12 part 1 | `DyadState.Intimacy` axes; desires, fantasies, limits only in a table note | `AgentState` has no desires, fantasies, libido, or sexual history; no sex-life type |
| Ordinary life is scenario-relative | README req 13; F.12 part 2 | Scenario-scoped storylets, agendas not about the affair (A-39), `World` events | None in principle; this spec defines the agendas per role |
| Supporting cast + leak channels | F.10 section 2 | Background guests generated; told facts and noticing checks | Background profiles: none exist |
| Husband's own needs, love vs satisfaction, power, husband-other-man relation | F.10 section 3 | Needs apply to every agent; dyad vector | Not specified per role |

## 3. Analysis of all 46 character profiles (field level, 2026-11-03)

A profile today is: an archetype name, a one-line description, five stats (Desire, Restraint, Dominance, Loyalty,
SelfRespect), role-specific encounter stats, free-text notes, and a `FullOverride` flag.

### 3.1 Husband (17)

Encounter stats: Awareness, Acceptance, Voyeurism, Participation, Encouragement, RiskTolerance, Attentiveness,
IntimacyAvailability (Hidden Voyeur, Oblivious, Proud Hotwife Partner, and Swinger Fantasy lack the last two; Swinger
Fantasy carries two extra stats).

| What the profile really is | Profiles |
|---|---|
| Personality | Caring / Supportive, Controlling, Young / Inexperienced, Resentful / Bitter, Workaholic |
| Sexual disposition or an already-decided arrangement | Cuckold, Fantasy-Driven / Hotwife, Hidden Voyeur, Proud Hotwife Partner, Stag / Confident, Swinger Fantasy, Swinger |
| A story state the session should reach, not start in | Shocked / Confused (after discovery), Suspicious (mid-story belief), Trying-to-Recover (after years of neglect) |
| An awareness baseline | Oblivious / Inattentive, Oblivious |

- Near-duplicates: the two Oblivious profiles, the two Swinger profiles, Fantasy-Driven / Hotwife vs Proud Hotwife
  Partner - the v1/v2/v3 clone pattern, here in profiles.
- Four notes are render instructions ("do not write them as suspicious", "will NOT interrupt", explicit acts) - script
  text fixed to a profile.
- Missing: his own needs (desire for his wife, stress, validation), desires, fantasies, limits, satisfaction with their
  sex life, love for her, jealousy, conscience, discretion, his relation to the other man, backstory, circumstances
  (the work schedule is baked into "Workaholic").

### 3.2 Wife (16)

Encounter stats (consistent across all 16): DiscoveryCaution, Exhibitionism, EmotionalEngagement, PostEncounterGuilt,
BoundaryFirmness, SeductionReceptivity - a useful disposition vocabulary.

| What the profile really is | Profiles |
|---|---|
| Personality | Curious / Exploring, Drifting, Empowered / Confident, Loyal Good Wife, Manipulative / Calculated, Prude, Religious / Guilt-Ridden, Shy / Reserved |
| Sexual disposition or arrangement | Dutiful / Asexual, Nymphomaniac, Slut Wife / Hotwife, Vixen / Confident (a threesome role, `FullOverride`) |
| A circumstance or a fact about the marriage | Neglected, Trapped / Financially Dependent, Trophy / Status-Conscious |
| A story state | Cheating Wife ("already crossed the line") |

- "Neglected Wife" stores the husband's behavior in her profile: paired with "Caring / Supportive Husband" it
  contradicts itself. Neglect belongs to the marriage and its backstory.
- Missing: needs (attention, intimacy, validation, novelty, security), desires, fantasies, limits, what attracts her,
  satisfaction with marital sex, love for her husband, sexual history (prior partners, prior infidelity), how easily
  she catches feelings, circumstances (children, money, work) as separate data.

### 3.3 Other man (13)

Encounter stats: HusbandAwareness, MarriageContextUse, DiscoveryRisk, PersistencePastLimits.

| What the profile really is | Profiles |
|---|---|
| Personality and tactics | The Bull, The Charmer, The Confident Cocky Guy, The Experienced Older Man, The Jedi Master, The Nerd, The Nice Guy, The Rival, The Vulnerable / Needy Guy, The Young Eager Guy |
| A relationship origin or a role in her life | The Boss / Authority Figure, The Coworker, The Ex-Boyfriend |

- Strategy is only implied by the text (the Nice Guy waits, the Vulnerable Guy never pursues, the Coworker uses
  proximity; the Bull, Cocky Guy, Rival, and Jedi Master push).
- Origin and personality are fused: a "Charmer" who is the husband's best friend, or a "Nice Guy" coworker, would each
  need a new profile - the clone explosion again.
- `PersistencePastLimits` mixes how persistently he pursues with whether he respects her refusal. In the new model
  persistence is a pursuit trait (he tries again later, raises the stakes); her answer is her own seeded check, and
  hard boundaries always hold.
- Missing: the standing drive and opportunity scanning, the strategy as an explicit dimension, origin as separate
  data, what he finds attractive (for click), entanglement tendency (fling / catches feelings / possessive), conscience
  toward the husband (sharper when he is a friend), discretion versus bragging (a leak channel), his own life (single
  or married - "her friend's husband" brings his wife into the cast), his desires, fantasies, and limits, and how he
  takes rejection.

### 3.4 Background (0) and cross-role findings

- No background profiles exist; the supporting cast has nothing to start from.
- The five stats mean different things per role (what is an other man's "Loyalty" to?); the Drama Engine does not use
  them (A-05).
- No profile in any role carries desires, fantasies, limits, backstory, origin, sex life, or circumstances.
- **Verdict.** Good raw material, wrong shape. Each profile fuses up to four different things - personality,
  circumstance, arrangement, and story state - so every new combination needs a new profile. That is the same failure
  as the theme clones.

## 4. Proposed direction (architect's draft for the discussion)

### 4.1 Character layers (every agent, every role)

| Layer | Holds | Comes from |
|---|---|---|
| Identity and voice | Name, age, look, job, life context, speech style | Scenario and character templates |
| Personality | Registry dispositions: warmth, impulse control, assertiveness, jealousy, conscience, guilt proneness, discretion, attentiveness, risk tolerance, exhibitionism, voyeurism, compersion, attachment style | Preset ranges, sampled per session |
| Sexual self | Libido, desires, fantasies, limits (hard / soft), what attracts them, sexual history | Preset ranges + genesis proposals + operator answers |
| Needs | Attention, intimacy, validation, novelty, security, sexual release - baselines and drift | Derived from personality, circumstances, and the marriage |
| Role drive | Role-level agenda defaults. Other man: standing sexual drive, strategy (pursuer / opportunist / mixed), entanglement tendency (fling / feelings / possessive) | Role definition + preset |
| Circumstances | Money, children, work schedule, social circle | Scenario + genesis |
| Relationships | Per pair: origin type, shared history, vector (trust, closeness, attraction, resentment, power); spouses: sex life and love; husband and other man: friendship, rivalry, respect, collusion | Scenario + genesis |
| Starting arrangement | None, secret affair, open, hotwife, swinging | Scenario or genesis - never a profile |

> **Amendment 2026-11-09:** the `voyeurism` personality entry is **genesis state**. The Drama
> voyeur-prompt gate is the scenario character's encounter profile
> (`HiddenVoyeur` / `EncounterStats["Voyeurism"] > 45`), snapshotted as `CastMember.Voyeur` by
> `DramaCastVoyeurResolver`. See `../B-170-rp-engine-holistic-analysis/DRAMA-LOCATION-BRIDGE-PLAN.md`
> §3.4.

### 4.2 Presets instead of profiles

- A preset fills ranges for one layer. Presets combine freely: a "Charmer" personality x "her friend's husband" origin x
  a "possessive" entanglement tendency needs no new profile.
- Conversion of the 46 (by section 3 category): personality profiles -> personality presets; Neglected, Workaholic,
  Trapped, Resentful -> marriage or circumstance presets; Cuckold, Hotwife, Swinger, Stag, Vixen -> sexual-self
  dispositions plus an optional starting arrangement; Cheating Wife, Shocked, Suspicious, Trying-to-Recover ->
  backstory options or states the story can reach, never starting identities; Coworker, Ex-Boyfriend, Boss -> origin
  types plus a personality preset; duplicates merge; render instructions become contract rules derived from state.
- As few or as many presets as needed; all are edited in guided editors.

### 4.3 The other man

- **Drive.** He wants sex with women; the drive is a standing need that makes him scan every situation for an opening.
- **Strategy.** A pursuer makes openings (he initiates situations: invitations, offers, getting her alone). An
  opportunist acts when the world presents one (`World` opportunities: someone leaves the room, the hot tub empties).
  Mixed men do both.
- **Origin types** are a catalog with effects, not a label (list decided in section 7, decision 3). Each sets how often
  they meet, the trust he holds with each spouse, what discovery would destroy, who could notice, and how heavy his
  conscience is.
- **Click.** Compatibility rules (CEL) between her needs, desires, and preferences and his traits and tactics, with
  seeded variance, set the pair's attraction and friction; genesis previews them. No click, no traction.
- **Where it goes.** A fling (physical, ends), he catches feelings (wants more of her time), or he turns possessive and
  tries to take her away (rivalry with the husband, pressure to leave) - from his entanglement tendency and what
  happens.
- Any number of other men, each with his own drive, origin, click, and arc.

### 4.4 The couple and their sex life

- The spouses' sex life is a state with drift: type (vanilla and plain, routine, dead bedroom, active and regular),
  frequency, variety, who initiates, and each partner's satisfaction independently (four different climates).
- Each spouse has a sexual self. Mismatches create reasons: dead bedroom -> neglect; unsatisfied wife -> needs gap;
  kink mismatch -> fantasy seeking; routine -> boredom and drift; unsatisfied husband -> his own temptations or a
  hotwife wish.
- Love is separate from satisfaction: she can love him and still cheat; love sets the size of guilt and regret.
- It feeds reasons, intentions, click, and intensity limits.

### 4.5 Ordinary life depends on the scenario

Ordinary life is what these two people do in this scenario. At a one-night dinner party: how they behave as a couple -
glances, inside jokes, how they present to others. At home for a weekend: meals and chores. At a campground: the
camp's rhythms. Mundane situations are scenario-scoped, and the husband and wife each have agendas that are not about
the affair (ARCHITECTURE-V2 A-39).

### 4.6 Session genesis (the RP session start)

1. The operator picks a scenario; its starting cast comes with it (every scenario carries one - genesis never invents
   the cast, section 7 decision 4).
2. Genesis validates and finds gaps: missing origins, backstory, sex life, desires, fantasies, limits, reasons,
   contradictions (a caring husband with a neglect backstory), and impossible paths (can this wife plausibly cross, and
   through which reasons?). A scenario without its starting cast fails validation.
3. It proposes fills (LLM, `DramaGenesis` role on DeepSeek flash), each with provenance.
4. A review screen shows the proposals (the default); the operator accepts, edits, or asks it to interview him.
   Auto-play and the first-run test use auto-accept.
5. The review shows who clicks with whom, the likely reasons, and the starting climate of the marriage.
6. The accepted result is the session seed, journaled as step 0. Start is blocked, with named diagnostics, while
   required data is missing.

Every session gets its own seed, so the same scenario starts from different backstories, origins, sex lives, and
clicks. Together with the seeded checks, that is where different outcomes come from - not authored variants. The
operator can pin a seed to replay the same world.

### 4.7 Why this does not become themes v1/v2/v3

Authored: dimensions, presets, origin types, compatibility rules, situations. Computed: outcomes. A new kind of story
is a new preset, origin type, or situation - never a cloned profile or theme. The no-script checks
(`EXECUTION-PLAN.md` section 3.1) already measure divergence; this spec adds a check that two sessions of the same
scenario start from different seeds.

## 5. Questions for the operator (all answered 2026-11-03 - see section 7)

1. How many presets per role to start with?
2. Default genesis mode: interview, or a review screen of proposals?
3. Origin types beyond your list?
4. May genesis invent the whole cast when a scenario has none, or should every scenario carry a starting cast?
5. Is the ending repertoire complete?
6. Are desires, fantasies, and limits set per character template, or re-proposed for every session at genesis?

## 6. Deliverable and sequencing

- `DESIGN-SPEC.md` in this folder: the layer schema (registry dimensions), presets and the conversion map for the 46
  profiles, the origin-type catalog, compatibility rules, the other-man model, the couple and sex-life model, per-role
  agendas, the genesis flow and its screens, the session-seed contract, provenance, validation rules, and the added
  checks.
- Must be accepted before `DATA-MODEL.md` freezes the S2 subset (gate G1).
- Genesis is built minimally in S2 (gap analysis, proposals, review screen, auto-accept) and fully in S3 (interview,
  compatibility preview, sexual self).

## 7. Operator decisions (2026-11-03)

| # | Decision | Consequence for the spec |
|---|---|---|
| 1 | Start with **6-8 presets per role**, built from the existing 46 (O-11) | The spec's conversion map names the 6-8 presets per role, plus the marriage, circumstance, and arrangement presets split out of the fused profiles |
| 2 | **Review screen by default**; interview only on request; auto-accept for auto-play and the first run (O-12) | Genesis screens: review (accept, edit, "interview me"); interview flow on demand |
| 3 | **Origin types**: the husband's best friend, acquaintance, or new friend; the wife's friend, acquaintance, or coworker; her friend's husband; a random man in the right place at the right time; a neighbor; her ex-boyfriend; her boss; the husband's boss or coworker; a gym, class, or club acquaintance; a service worker (contractor, trainer, massage therapist); a family friend or a relative's friend (O-13) | The origin-type catalog seeds these 15 types, each with effects on access, trust, stakes, discovery channels, and conscience |
| 4 | **Every scenario carries a starting cast**; genesis never invents the cast and only fills details (O-14) | Validation rejects a scenario without its starting cast; Forbidden Renovation gets a starting cast in the content pack |
| 5 | **Endings**: a fling that ends; he catches feelings; he tries to take her away; she leaves her husband for him; hidden ongoing affair; she recommits; discovered and confronted; the husband discovers and pretends not to know; open arrangement / hotwife; the husband joins in; the husband's revenge affair; the marriage ends - **plus "surprise me"**: the story may end somewhere not on the list (O-15) | Arc recognizers carry these basins; an ending that matches none is recorded and summarized from its facts as an unnamed ending (an explicit catalog entry with its own closing, not a silent default) |
| 6 | **Sexual self per character**: desires and fantasies vary per session within the character's ranges; **hard limits never vary** (O-16) | Presets and characters hold base values and ranges; genesis samples desires and fantasies; hard limits are copied unchanged |
