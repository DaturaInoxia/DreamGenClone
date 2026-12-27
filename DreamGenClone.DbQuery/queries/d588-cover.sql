-- D-588: was the cover beat eligible, and was anything displaced by the reservation?
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.salience') AS salience,
       json_extract(c.value, '$.failed') AS failed
FROM DramaSteps s, json_each(s.EligibilityJson, '$.candidates') c
WHERE s.SessionId = '{{id}}'
  AND json_extract(c.value, '$.storyletId') IN ('cover.pair.take', 'wife.socialize', 'act.touch.clothed.other')
ORDER BY s.StepIndex, storylet;