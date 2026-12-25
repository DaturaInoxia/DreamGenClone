-- Per committed step: how many act storylets are eligible / fail preconditions (the D-554 pacing gate), whether the
-- gated offers and om.touch are eligible, and the crossingBias the selector wrote on the named storylets (D-555).
SELECT s.StepIndex,
       json_extract(s.PlanJson, '$.storyletId') AS played,
       SUM(CASE WHEN json_extract(c.value, '$.storyletId') LIKE 'act.%'
                 AND json_extract(c.value, '$.eligible') THEN 1 ELSE 0 END) AS acts_eligible,
       SUM(CASE WHEN json_extract(c.value, '$.storyletId') LIKE 'act.%'
                 AND NOT json_extract(c.value, '$.eligible')
                 AND json_extract(c.value, '$.failed') LIKE '%preconditions%' THEN 1 ELSE 0 END) AS acts_precond_failed,
       MAX(CASE WHEN json_extract(c.value, '$.storyletId') = 'om.proposition' THEN json_extract(c.value, '$.eligible') END) AS om_proposition,
       MAX(CASE WHEN json_extract(c.value, '$.storyletId') = 'wife.proposition' THEN json_extract(c.value, '$.eligible') END) AS wife_proposition,
       MAX(CASE WHEN json_extract(c.value, '$.storyletId') = 'om.touch' THEN json_extract(c.value, '$.eligible') END) AS om_touch,
       MAX(CASE WHEN json_extract(c.value, '$.storyletId') = 'om.flirt' THEN json_extract(c.value, '$.crossingBias') END) AS om_flirt_bias,
       MAX(CASE WHEN json_extract(c.value, '$.storyletId') = 'om.assumes' THEN json_extract(c.value, '$.crossingBias') END) AS om_assumes_bias,
       MAX(CASE WHEN json_extract(c.value, '$.storyletId') = 'display.reach-up' THEN json_extract(c.value, '$.crossingBias') END) AS display_reachup_bias
FROM DramaSteps s
JOIN json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Attempt = 1
  AND s.Status = 'Committed'
GROUP BY s.StepIndex
ORDER BY s.StepIndex;
