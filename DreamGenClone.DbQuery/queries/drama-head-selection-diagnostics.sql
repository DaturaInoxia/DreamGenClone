-- Read-only head diagnostics: session policy pins, recent plans/withholding, encounter facts and key candidate gates.
WITH session AS (
    SELECT * FROM DramaSessions WHERE SessionId = '{{id}}'
), steps AS (
    SELECT s.* FROM DramaSteps s JOIN session h ON h.SessionId = s.SessionId
    WHERE s.Status = 'Committed' AND s.StepIndex >= h.HeadStepIndex - 2
), candidates AS (
    SELECT c.value FROM DramaSteps s JOIN session h ON h.SessionId = s.SessionId
    JOIN json_each(s.EligibilityJson, '$.candidates') c
    WHERE s.Status = 'Committed' AND s.StepIndex = h.HeadStepIndex
)
SELECT 'session' AS record, json_object(
    'head', HeadStepIndex, 'updatedUtc', UpdatedUtc, 'engineSchemaVersion', EngineSchemaVersion,
    'settings', json(SettingsJson),
    'policyPins', json_extract(PinnedCatalogJson, '$.VerifierPolicy'),
    'enginePins', json_extract(PinnedCatalogJson, '$.EngineSettings'),
    'snapshotSteps', (SELECT json_group_array(StepIndex) FROM DramaStateSnapshots WHERE SessionId = '{{id}}')
) AS detail FROM session
UNION ALL
SELECT 'step', json_object(
    'step', StepIndex, 'attempt', Attempt, 'storylet', json_extract(PlanJson, '$.storyletId'),
    'brief', json_object(
        'scene', json_extract(PlanJson, '$.brief.sceneNumber'),
        'kind', json_extract(PlanJson, '$.brief.actKind'),
        'budget', json_extract(PlanJson, '$.brief.actBudget'),
        'remaining', json_extract(PlanJson, '$.brief.beatsRemaining'),
        'finishAllowed', json_extract(PlanJson, '$.brief.actFinishAllowed')
    ),
    'withheld', json_extract(VerificationJson, '$.reconciliation.withheldOutcomes'),
    'rungDeviations', (
        SELECT json_group_array(substr(json_extract(d.value, '$.evidence'), 1, 400))
        FROM json_each(VerificationJson, '$.reconciliation.deviations') d
        WHERE json_extract(d.value, '$.evidence') LIKE 'DRAMA-EXT-015 proseRung:%'
    )
) FROM steps
UNION ALL
SELECT 'recent-kind-input', json_object(
    'step', s.StepIndex, 'storylet', c.EntryId, 'version', c.Version, 'tags', json_extract(c.PayloadJson, '$.tags')
)
FROM steps s JOIN session h ON h.SessionId = s.SessionId
JOIN DramaCatalogEntries c ON c.Kind = 'Storylet' AND c.Scope = 'Global'
    AND c.EntryId = json_extract(s.PlanJson, '$.storyletId')
    AND c.Version = json_extract(h.PinnedCatalogJson, '$.Storylet.' || json_quote(c.EntryId))
UNION ALL
SELECT 'fact', json_object('step', f.StepIndex, 'type', f.FactTypeId, 'args', json(f.ArgsJson), 'source', f.Provenance)
FROM DramaFacts f JOIN session h ON h.SessionId = f.SessionId
WHERE (f.StepIndex >= h.HeadStepIndex - 2
  AND (f.FactTypeId IN ('scene-open', 'scene-close', 'intimacy-step', 'intimacy-attempt', 'act-opened', 'act-closed')
       OR f.FactTypeId LIKE 'finish%' OR f.FactTypeId LIKE 'climax%' OR f.FactTypeId LIKE 'thread-%'))
   OR f.FactTypeId IN ('thread-start', 'thread-resolve')
UNION ALL
SELECT 'candidate-at-head', json_object(
    'id', json_extract(value, '$.storyletId'), 'eligible', json_extract(value, '$.eligible'),
    'salience', json_extract(value, '$.salience'), 'failed', json_extract(value, '$.failed'),
    'clauses', json_extract(value, '$.failedClauses')
) FROM candidates
WHERE json_extract(value, '$.storyletId') IN (
    'act.manual.him', 'act.manual.her', 'act.grind.her', 'act.grind.her.hungry',
    'act.bare-skin', 'cover.pair.slip', 'brief.slip-away', 'wife.get-air'
) OR json_extract(value, '$.storyletId') LIKE 'finish.%';
