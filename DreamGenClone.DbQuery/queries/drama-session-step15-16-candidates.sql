-- Inspect full candidate JSON objects for key acts at steps 15 and 16 ({{id}} = session GUID).
SELECT s.StepIndex,
       s.Attempt,
       json_extract(c.value, '$.storyletId') AS storyletId,
       c.value AS candidateJson
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Status = 'Committed'
  AND s.StepIndex IN (15, 16)
  AND json_extract(c.value, '$.storyletId') IN (
      'act.touch.clothed', 'act.grind.her', 'act.oral.him', 'act.oral.her', 'act.manual.her', 'act.manual.him', 'act.penetrative.missionary', 'act.penetrative.legs-up')
ORDER BY s.StepIndex, storyletId;
