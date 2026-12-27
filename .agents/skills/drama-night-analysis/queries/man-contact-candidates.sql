-- Whether a specific other man's contact-act candidates exist and why they fail.
-- {{id}} = Drama session GUID. Edit the StepIndex IN list / storylet list for another session.
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.bindings.other') AS other,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failedClauses') AS failedClauses
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Attempt = 1
  AND s.StepIndex IN (5, 6, 7, 8, 19, 20, 21, 22)
  AND json_extract(c.value, '$.storyletId') IN (
      'act.grind.through-cloth', 'act.grind.through-cloth.other',
      'act.grind.through-cloth.other.hungry', 'act.grind.through-cloth.other.performative',
      'act.touch.clothed', 'act.touch.clothed.other',
      'act.touch.clothed.other.hungry', 'act.touch.clothed.other.performative',
      'act.manual.her', 'act.manual.him', 'act.manual.mutual',
      'act.gaze', 'act.gaze.other', 'act.hand-brush', 'act.hand-brush.other')
ORDER BY s.StepIndex, storylet, other;
