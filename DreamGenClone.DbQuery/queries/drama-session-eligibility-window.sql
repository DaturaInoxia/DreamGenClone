-- Eligibility of the pair's lead-up and the watcher's beats at the selected steps (edit the StepIndex IN list).
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storyletId,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       json_extract(c.value, '$.failedClauses') AS failedClauses,
       json_extract(c.value, '$.crossingBias') AS crossingBias,
       ROUND(CAST(json_extract(c.value, '$.interest') AS REAL), 3) AS interest
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex IN (22, 23, 24, 25, 26)
  AND s.Attempt = 1
  AND json_extract(c.value, '$.storyletId') IN (
      'om.opportunity', 'om.flirt', 'om.leading-question', 'om.proposition', 'om.assumes', 'om.asks-again',
      'wife.flirt', 'wife.leading-question', 'wife.invites', 'wife.meet-me',
      'display.upskirt.daring', 'display.upskirt', 'display.kneel', 'display.bend', 'display.flash.pussy',
      'conceal.watcher.trail', 'conceal.watcher.take', 'conceal.watcher.follow',
      'husband.keeps-it-secret', 'husband.watchful', 'conceal.watcher.return',
      'act.touch.clothed.other', 'act.grind.bare')
ORDER BY s.StepIndex, storyletId;
