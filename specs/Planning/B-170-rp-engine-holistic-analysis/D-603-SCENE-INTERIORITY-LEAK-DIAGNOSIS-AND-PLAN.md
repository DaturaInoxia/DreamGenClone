# D-603 — the scene interiority leak: diagnosis and plan (session `9aed5daa`)

**Status:** IMPLEMENTED at source + targeted tests (2026-12-29); live acceptance owed. The D-602 residue-clause drop is landed and independent; this page is the follow-up.
**Origin:** the operator walked session `9aed5daa-1168-4463-9620-fdeb0bde2cc2` step 14 (`finishresolve.return`), found the return beat fails on the scene narrating Becky's interiority, then compared two models' renders of the same beat (Grok vs DS).
**Authority:** the session journal and the code are the evidence; this page is the index. Every claim is tagged `[journal]`, `[code]` or `[inference]`.

## 1. The session

`9aed5daa-1168-4463-9620-fdeb0bde2cc2`, scenario **The Party**, Running, head **13** (stuck) `[journal: DramaSessions]`. Step 14 `finishresolve.return` (storylet v8, facade, Living and Dining Room, positions Becky + Ken) failed `DRAMA-VER-001` after the repair budget `[journal: DramaSteps step 14]`.

## 2. What the night played

- **Attempts 1–3 (pre-D-602).** The scene contract carried the engine-injected residue clause; the writer narrated the residue + interiority; the verifier rejected `privateInPublic` `[journal: VerificationJson step 14 attempts 1–3]`.
- **D-602 (landed).** `IsPrivateThoughtClause` now drops the residue clause from the scene contract `[code: ContractBuilder.cs:4910-4918]`. Attempt 4 no longer carries the residue clause.
- **Attempt 4 (post-D-602).** Still failed: 2 blocking `[Leak] scene: privateInPublic` — the scene narrates Becky's interiority ("Becky's hands fidgeted in her lap as the pressure inside her pulled sharper… the restless craving…"; "She made her choice to leave the evidence of the encounter exactly where it had landed, the deliberate decision…") `[journal: VerificationJson step 14 attempt 4]`. Attempt 1 of the retry double-reported one sentence ("A nagging weight of guilt flickered through her") as both `participantInteriority` (advisory) and `privateInPublic` (blocking).
- **Grok vs DS.** The operator compared two models' renders of the same beat. Grok states the interiority/residue outright and reads coherent; DS implies it and reads fragmented. The verifier rejects Grok and accepts DS — the stated-vs-implied line is not a real boundary; both put private material in the public scene.

## 3. The diagnosis

### 3.1 What Leak is

`Leak` is the channel-separation guard `[code: VerificationRecord.cs:24]`. The engine renders each beat in three channels: the scene (public — the shared prose everyone present experiences together), each position's private (interiority) and covert (hidden action). Leak fires when private material crosses into a channel that must not carry it: `privateInPublic` (a private thought in the scene's public text), `covertInPublic` (a covert action in the scene's public text), plus the deterministic text-containment checks `[code: DeterministicVerifier.cs:776-856; VerifierPromptTemplate.cs:108-119]`. It is important and stays — without it the narrator states everything and the public-surface / private-interiority structure collapses.

### 3.2 The Grok render is a Leak by the letter, not by the intent

The Grok render states private material in the scene's public text (the residue, the decision, the craving) — so by the rule's letter it is a Leak, and the verifier classified it correctly. But the room (Ken, Priya, Graham, Dana) never learns it: the residue is hidden under her re-dressed body, the interiority is hers. The knowledge boundary Leak exists to protect is not broken. So the Grok render is a **channel** Leak, not a **knowledge** Leak. The DS render is the same kind — "the damp fabric settling snug and cool against her" implies the residue where Grok names it; both put private material in the public scene, differing only in degree.

### 3.3 The advisory classifier never reaches it

The prose-first profile reduces rejections for length and replay/recap, and permits participant emotional colour as advisory `participantInteriority`. But the interiority beyond emotional colour (decisions, cravings) and the residue are `privateInPublic`/`covertInPublic` — `Leak`, which is `RejectStep` — and `ProseFirstAdvisory.Classify` only converts `participantInteriority` and replay/recap; it never converts `privateInPublic` `[code: ProseFirstAdvisory.cs:39-110]`. So the profile's "don't reject" intent never reaches this leak, and the step burns a paid repair round and rejects.

### 3.4 One code path, gated by the profile

The narration authority (`allowParticipantInteriority`) lives under `proseFirst.narration`, so only the prose-first profile builds a narration context and renders the `ParticipantNarrationRule`; the default/Strict profile has no `proseFirst` block, builds no narration, and keeps the `ExternalNarrationRule` ("observable events only, never any character's interior") `[code: DramaStepOrchestrator.cs:3730-3765; DramaScenePromptBuilder.cs:185-192]`. So the fix is one shared code path gated by the profile, not two paths to manage.

## 4. The rulings, as discussed (with the operator's corrections)

1. **The prose is third-person omniscient — fine.** The narrator may reach into a participant.
2. **The point of the boundary is knowledge, not channel.** The residue/decision is not public knowledge to the room; the other actors don't learn it, don't talk about it openly, it's not committed as a fact to them. The channel rule is the mechanism; "not public knowledge" is the point.
3. **The Grok render is the better render.** It reads coherent and states the interiority outright; the operator wants the DS render to move toward it.
4. **Advisory is not even needed.** If the rule is "the scene may narrate a present participant's own interiority/residue that the room can't perceive," the verifier shouldn't raise it at all — there's nothing to downgrade. The fix is the verifier's prompt, not the advisory classifier.
5. **Strict is untouched.** The fix touches prose-first only; Strict keeps rejecting interiority leaks (that is what Strict means).

## 5. The plan

### Change 1 — widen the narration-authority exception (the real fix)

`VerifierPromptTemplate.cs`. Today the scene's narration authority licenses only emotional colour (reported as `participantInteriority`, advisory); anything else the scene states about a participant stays `privateInPublic`/`covertInPublic` (Leak, blocking). Widen it: when the scene carries narration authority, the scene may state a present participant's **own** interiority — thoughts, decisions, cravings — and their **residue**, and the verifier reports **none** of it (not `privateInPublic`, not `covertInPublic`, not `participantInteriority`). The exception stays scoped to present participants' own material in scenes that actually carry narration authority; an outsider's interiority, or a scene with no authority, still leaks exactly as now. Site: `VerifierPromptTemplate.cs` (the `privateInPublic` / `participantInteriority` / `covertInPublic` rules). Class: prompt.

### Change 2 — rewrite `ParticipantNarrationRule` to invite the Grok shape

`DramaScenePromptBuilder.cs`. It currently says "use only that supplied state… do not invent consent, decisions…", which pushes the clipped, implied DS shape. Rewrite it so the omniscient scene may name what each active participant carries and feels — the residue, the decision, the craving — outright and in coherent sentences. Keep the guards that matter: no invented decisions for *others*, no transferring another character's private knowledge, outsiders stay outside. Site: `DramaScenePromptBuilder.cs` (`ParticipantNarrationRule`). Class: prompt.

### Change 3 — advisory classifier safety net (not the fix)

`ProseFirstAdvisory.cs`. If the model still over-reports a scene interiority line as `privateInPublic`/`covertInPublic`, classify it advisory under the same narration-authority condition so it commits with a journaled deviation instead of rejecting. Belt-and-braces, not the primary fix. Site: `ProseFirstAdvisory.cs` (`Classify`). Class: component.

### Change 4 — tests

- Verifier-prompt regression: scene-stated participant interiority/residue is not reported when narration authority is on; an outsider's interiority still is.
- Writer-prompt regression: the narration rule invites stated interiority.
- Advisory-classifier regression: an over-reported scene interiority line commits as advisory.

Targeted `--filter` runs only; pre-existing reds reported separately.

**Trail:** backlog item D-603 (this page is its plan); re-stamp `HOLISTIC-STATE` §2/§4 in the same pass the fix lands; the D-602 residue-clause drop stays as-is (correct and independent).

**Acceptance is a new session** (or a retry of step 14) on the republished build: the return beat's scene carries the public surface, the residue naming stays in Becky's private, and the Grok-style render commits.

## 6. Open questions for the operator

- **Strict profile:** does the operator want the Grok render accepted under Strict too (un-gate the exception from the narration authority), or does Strict keep rejecting interiority leaks? As planned, the fix touches prose-first only and leaves Strict untouched.
- **The residue decision:** confirmed advisory — the room never learns it either way, so there is no separate blocking case hiding in the decision.

## 7. Implementation (2026-12-29)

- **Change 1 — verifier prompt** `[code]`: `VerifierPromptTemplate.cs` now states the narration-authority exception
  (listed present participants' own thoughts/decisions/cravings/feelings and residue are permitted and reported as no
  violation at all — not `privateInPublic`, `covertInPublic`, `knowledgeOutsideView` or `participantInteriority`);
  an outsider's interiority, unattributed findings and scenes with no narration authority still leak.
- **Change 2 — writer narration rule** `[code]`: `DramaScenePromptBuilder.ParticipantNarrationRule` now invites the
  omniscient scene to name a listed participant's residue, decision and craving outright in coherent sentences, while
  keeping the no-invention, no-knowledge-transfer and outsiders-stay-outside guards. Strict's
  `ExternalNarrationRule` is unchanged.
- **Change 3 — advisory safety net** `[code]`: `ProseFirstAdvisory.Classify` now treats a scene `privateInPublic`/
  `covertInPublic` (`Leak`) as advisory when the profile enables narration, the scene carries narration authority,
  and the finding is attributed to a listed present participant's unique render quote. An outsider, an unattributed
  finding, a Strict profile or a scene without narration authority stays blocking.
- **Change 4 — tests** `[test]`: `DramaVerifierClientTests.SystemPrompt_PermitsPresentParticipantInteriorityUnderNarrationAuthority_AndStillLeaksOutsiders`,
  `DramaScenePromptBuilderTests.ParticipantNarrationRule_InvitesStatedInteriorityAndResidue_AndKeepsTheGuards`,
  `ProseFirstVerificationTests.OverReportedSceneInteriority_IsAdvisoryOnlyForAListedPresentParticipant` (5 cases) and
  `ProseFirstVerificationTests.ProseFirst_OverReportedSceneInteriority_CommitsAsAdvisoryWithoutRepair`.
  Targeted runs: `ProseFirstVerificationTests` + `DramaScenePromptBuilderTests` + `DramaVerifierClientTests`
  **103/103**; `DirectedSelectionIgnitionTests` + `ProseFirstPolicyResolutionTests` + `DramaKindDescriptorsTests` +
  `RepairLoopTests` **45/45**; build **0 errors**.
- **Remaining contradiction observed, not changed here** `[code]`/`[journal]`: the writer's scene contract for
  `finishresolve.return` still carries the storylet clause "the room's words never name the act, the finish or the
  residue" and the generated must-not "her private thought or interiority in the shared scene
  (`ContractBuilder.SceneContractFor`)" (`DramaLlmCalls` step 14 attempt 4). The widened narration rule now says the
  opposite for a listed present participant. This is outside the four changes of this plan (content/contract
  scope), so it is left for a separate operator ruling/content change; a Grok-style render can still draw a
  non-blocking `mustNotPresent`/`mustIncludeMissing` deviation against those contract clauses. **Follow-up
  investigation:** [D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md](D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md)
  records the deeper fact/perception leak that must be fixed before those clauses are removed.
- **Acceptance:** still a new session (or a retry of step 14) on the republished build; no live acceptance is claimed
  here.