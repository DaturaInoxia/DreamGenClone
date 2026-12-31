-- Session 262d594f selection-why analysis: per step, the eligible candidates (with every salience term), then the
-- failure-signature census of the rest (one row per distinct failed-clause signature, with its count).
-- Edit the StepIndex IN list and the {{id}} parameter.
SELECT e.StepIndex,
       'ELIGIBLE' AS kind,
       json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.salience') AS salience,
       json_extract(c.value, '$.interest') AS interest,
       json_extract(c.value, '$.intentionStrength') AS intention,
       json_extract(c.value, '$.envelopeFit') AS envelope,
       json_extract(c.value, '$.tendencyBias') AS tendency,
       json_extract(c.value, '$.crossingBias') AS crossing,
       NULL AS failed,
       1 AS n
FROM DramaSteps e, json_each(e.EligibilityJson, '$.candidates') c
WHERE e.SessionId = '{{id}}'
  AND e.Attempt = 1
  AND e.StepIndex IN (2, 6, 8, 14, 47, 54)
  AND json_extract(c.value, '$.eligible') = 1
UNION ALL
SELECT t.StepIndex,
       'FAILED',
       NULL,
       NULL, NULL, NULL, NULL, NULL, NULL,
       t.failed,
       COUNT(*)
FROM (
  SELECT e.StepIndex AS StepIndex,
         (SELECT group_concat(f.value, ' | ') FROM json_each(json_extract(c.value, '$.failed')) f) AS failed
  FROM DramaSteps e, json_each(e.EligibilityJson, '$.candidates') c
  WHERE e.SessionId = '{{id}}'
    AND e.Attempt = 1
    AND e.StepIndex IN (2, 6, 8, 14, 47, 54)
    AND json_extract(c.value, '$.eligible') = 0
) t
GROUP BY t.StepIndex, t.failed
ORDER BY StepIndex, kind, salience DESC, n DESC;
