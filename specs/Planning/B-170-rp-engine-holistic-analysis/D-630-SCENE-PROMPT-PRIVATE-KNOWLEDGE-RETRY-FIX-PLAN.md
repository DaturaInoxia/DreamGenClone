# D-630 - the scene prompt carries private husband knowledge and forbids writing it (retry fix)

**Status:** IMPLEMENTED (2027-01-01), live acceptance owed. Code, tests, four storylets and pack `2.0.53` done; dev DB not
seeded. `wife.composes` had no code private directive, so its line moved to `WifeComposesPrivateClause` on her prompt
(operator ruling). Sections 2-3 describe the behaviour before the fix.

**Separate from** stored fact scope / D-604
([D-604 plan](./D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md)). Neither depends on the other.

## 1. Rule

A prompt does not contain data the writer is told not to write. For private knowledge, both the secret and the
"do not say it" line are absent from the shared-scene prompt. Private knowledge goes only to its owner's prompt.

## 2. Evidence

Session `09085db3`, step 17, `conceal.watcher.return` [journal]:

- The scene writer prompt held "What he has already watched tonight, act by act, and remembers: ... His private may name
  them. The room does not.", the husband-knows-return clause, and the storylet's private-recall sentences.
- The same clauses were in the verifier's **scene** contract.
- Attempt 1 failed for other reasons (a missing walk-back clause; wardrobe).
- Attempt 2 failed on two `mustIncludeMissing` violations against the scene for the private clauses. The public prose
  was being required to deliver what it was also told not to write.
- The step was committed afterwards.

This fix removes the cause of attempt 2's violations. It does not address attempt 1's two failures.

## 3. Root cause [code]

1. `ContractBuilder.cs` (~625-658) adds `HusbandKnowsReturnClause`, `HusbandKnowledgeClause`,
   `HusbandWatchedActsClause` and `HusbandKnowsReturnProhibition` to the husband position's `MustInclude` / `MustNot`.
2. `ContractBuilder.SceneContractFor` (~5062) builds the shared-scene contract from `Positions[0]`, which is the husband
   on a husband-only beat. Its filter `IsPrivateThoughtClause` only recognises wife-side prefixes.
3. Four storylets mix public direction with private direction inside one scene-bound contract (section 4.3).
4. When the filter does drop a clause, `SceneContractFor` appends "her private thought or interiority in the shared
   scene ..." to `MustNot`, which is itself a "do not write it" line.

Facts that keep the fix small:

- The return clause and watched-acts clause are **already** also in `PrivateDirectives` (~1461-1482), which only the
  husband's own prompt renders.
- A cast position of kind `Scene` gets no `mustInclude` in its prompt (`DramaStepOrchestrator.cs` ~3306). So private
  sentences in a storylet's `mustInclude` reach only the scene writer and the verifier. Removing them takes nothing from
  any actor prompt.
- The verifier never receives `PrivateDirectives` (`VerifierPromptTemplate.ContractSummary`) and does not judge a
  position for `mustIncludeMissing` except the watcher sight clause. No working private check is lost.

## 4. Changes

### 4.1 `ContractBuilder.cs` - husband clauses

| Clause | Today | After |
|---|---|---|
| `HusbandKnowsReturnClause` | scene + private | private only |
| `HusbandWatchedActsClause` | scene + private | private only |
| `HusbandKnowledgeClause`, Secret / Mutual, non-return beat | scene only | private only (new line in the `privateDirectives` block) |
| `HusbandKnowledgeClause`, Open | scene only | unchanged: it is acknowledged between them |
| `HusbandKnowsReturnProhibition` | scene must-not | removed, with its constant |

Side effect: on non-return beats the husband's own prompt starts receiving his knowledge clause, which it does not get
today.

### 4.2 `ContractBuilder.SceneContractFor`

Keep the private-clause filter. Delete the appended "her private thought or interiority ..." must-not.

### 4.3 Storylet content

Delete the private wording; keep the public direction. Rewrite a sentence positively where needed.

| Storylet | Remove |
|---|---|
| `conceal.watcher.return` | mustInclude #2's "He knows exactly what he watched ... His private recalls ..." (keep the ordinary man, deliberate movement); mustInclude #3's "with his knowledge hidden behind the face he has chosen" (keep the composed face); must-nots "any line in which the wife knows he watched", "the finish going unremembered in his private" |
| `finishresolve.return` | mustInclude #2's "stays in her private, and the room's words never name ..."; must-nots "the finish going unmentioned in her private thought", "her private thought or the finish named ..." |
| `brief.return-composed` | mustInclude #2's "nothing of the act, the finish or the residue is named ..." and "what she is carrying"; must-not "her private thought or the finish named ..." |
| `wife.composes` | the landed outcome's "The private thought may name what she is covering; the surface does not." |

Kept: plot must-nots such as "the husband finding out" (they say what may not happen, not what may not be written).

Private direction is still delivered by code: `HusbandReturnRecallClause`, `HusbandReturnPretenceClause`,
`HusbandFinishMemoryClause`, `WifeReturnResidueClause`. `brief.return-composed` and `wife.composes` must be checked for
a return-beat private directive during implementation; if either has none, stop and ask.

Then recompute the pack manifest (SessionHarness `pack-manifest`) and check it (`drama-seed --check`). Seeding the dev
DB is a separate approval.

### 4.4 Tests

- `WatcherPovContractTests` (~641, ~771-778, ~819): husband knowledge is in `PrivateDirectives`, not `MustInclude`.
- `ContractBuilderTests` (~1425) and `ReturnToTheHusbandTests` (~111): they assert the removed "named in the room's words
  or dialogue" wording.
- New: for a Secret husband-only return beat and a non-return beat, the built **scene prompt** and **scene verifier
  contract** contain none of the knowledge clauses, watched-act names or "private" direction, and the husband's position
  prompt contains them.
- New: an Open husband still reaches the scene.

Targeted run: `--filter` on `WatcherPovContractTests`, `ContractBuilderTests`, `ReturnToTheHusbandTests`,
`DirectedSelectionIgnitionTests`, `DisplayPerceptionDecisionTests`, `ReturnSettleTests`, `WatcherTrailTests`.

### 4.5 Docs, same pass

Backlog D-630, and the design text that says the husband clauses are on the contract (D-322 / D-325 notes, and
`ENCOUNTER-ENGINE-REFERENCE.md` if it describes them).

## 5. Trade-offs

- The verifier no longer checks "she does not know he saw it". With the knowledge absent from the scene prompt the
  writer has little reason to write it, but the scene memory and other text remain, so this is [inference] until a night
  shows it. Alternative: keep the prohibition for the verifier only; that needs separate writer and verifier contracts.
- The scene writer no longer knows he is performing, so his dialogue could read as merely ordinary, or mildly curious
  about where she was. The public "ordinary man who has been here the whole time" direction stays. [inference]
- "His private recalls the finish" is not verified for the position. It was never verifiable against the public scene.

## 6. Out of scope

- `b5d2f0d1` step 7 (`conceal.watcher.trail`, D-624): different causes.
- Filtering "scene so far" / previous-page text by audience.
- Stored fact scope and the verifier `perceivedContext` leak (D-604).

## 7. Acceptance

Targeted tests pass, then the operator's **new** session: a husband return beat whose stored scene and verifier prompts
contain no private clause, with no private-content violation. Existing sessions are not used.

**Note:** `ContractBuilder.cs`, several tests, content and `pack.json` have uncommitted changes from other work.
Implement on top of the current files.
