-- Selected candidates' eligibility for steps 20-30.
SELECT s.StepIndex, json_extract(c.value,'$.storyletId') AS storyletId, json_extract(c.value,'$.eligible') AS eligible, json_extract(c.value,'$.failed') AS failed, json_extract(c.value,'$.failedClauses') AS failedClauses
FROM DramaSteps s, json_each(json_extract(s.EligibilityJson,'$.candidates')) c
WHERE s.SessionId='{{id}}' AND s.Attempt=1 AND s.StepIndex BETWEEN 20 AND 30
  AND json_extract(c.value,'$.storyletId') IN ('conceal.watcher.trail','frame.camera.found','om.assumes','act.grind.through-cloth','act.penetrative.pounding','display.upskirt.daring','om.opportunity','wife.follow-him')
ORDER BY s.StepIndex, storyletId;
