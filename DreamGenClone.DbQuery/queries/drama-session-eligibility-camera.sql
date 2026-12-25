-- Camera-line and discovery eligibility at selected steps (edit the StepIndex IN list).
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storyletId,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       json_extract(c.value, '$.failedClauses') AS failedClauses
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Attempt = 1
  AND s.StepIndex IN (8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20)
  AND json_extract(c.value, '$.storyletId') IN (
      'frame.camera.plant', 'frame.camera.plant.proving', 'frame.camera.plant.watching',
      'frame.camera.found', 'frame.camera.found.glad', 'frame.camera.found.humiliated',
      'discovery.evidence-appears', 'discovery.evidence-appears.certain',
      'discovery.evidence-appears.unbelieving', 'discovery.someone-notices',
      'conceal.watcher.trail', 'husband.watchful')
ORDER BY s.StepIndex, storyletId;
