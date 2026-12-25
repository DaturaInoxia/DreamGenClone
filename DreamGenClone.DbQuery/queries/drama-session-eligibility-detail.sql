-- Eligibility and crossing bias of the D-554/D-555 names at selected steps (edit the StepIndex IN list).
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storyletId,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       json_extract(c.value, '$.failedClauses') AS failedClauses,
       json_extract(c.value, '$.crossingBias') AS crossingBias,
       ROUND(CAST(json_extract(c.value, '$.interest') AS REAL), 3) AS interest,
       ROUND(CAST(json_extract(c.value, '$.salience') AS REAL), 3) AS salience
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Attempt = 1
  AND s.StepIndex IN (3, 4, 5, 6, 11, 14, 21, 22, 23)
  AND json_extract(c.value, '$.storyletId') IN (
      'om.flirt', 'om.leading-question', 'om.proposition', 'om.assumes', 'om.asks-again', 'om.hovers',
      'wife.flirt', 'wife.proposition', 'wife.invites', 'wife.meet-me', 'wife.waiting', 'wife.performs-for-him',
      'display.upskirt', 'display.bend', 'display.flash.ass', 'display.flash.pussy', 'display.kneel',
      'display.reach-up', 'display.upskirt.daring', 'display.kneel.daring', 'display.self-touch', 'display.unaware',
      'display.kneel.unaware', 'display.bend.unaware', 'display.upskirt.unaware',
      'om.touch', 'act.touch.clothed', 'act.touch.clothed.other', 'act.manual.mutual', 'act.manual.her',
      'act.penetrative.legs-up')
ORDER BY s.StepIndex, storyletId;
