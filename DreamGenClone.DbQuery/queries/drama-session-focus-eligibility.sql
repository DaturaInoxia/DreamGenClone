-- Selector eligibility for the key beat choices: display/offer, proposition/flirt, first encounter, camera, pounding, finish.
-- {{id}} = Drama session GUID. Candidate JSON is the eligibility report for the step (494 candidates on this night).
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       substr(json_extract(c.value, '$.failedClauses'), 1, 400) AS failedClauses,
       json_extract(c.value, '$.interest') AS interest,
       json_extract(c.value, '$.envelopeFit') AS envelopeFit,
       json_extract(c.value, '$.salience') AS salience,
       json_extract(c.value, '$.blocked') AS blocked
FROM DramaSteps s, json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex IN (3,4,5,10,11,12,13,16)
  AND json_extract(c.value, '$.storyletId') IN (
    'display.kneel.unaware','display.upskirt.daring','om.flirt','om.leading-question','om.proposition',
    'act.touch.clothed.other','brief.slip-away.hungry','act.penetrative.missionary',
    'act.penetrative.missionary.hesitant','frame.camera.plant','act.penetrative.pounding','finish.him',
    'wife.invites','husband.watchful','frame.camera.found','om.pursue','om.follow-her')
ORDER BY s.StepIndex, storylet;
