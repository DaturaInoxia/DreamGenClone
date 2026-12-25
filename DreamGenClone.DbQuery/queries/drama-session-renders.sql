-- One JSON object per committed step carrying the shared scene, recap and per-position channels.
SELECT json_object(
         'step', d.StepIndex,
         'storylet', json_extract(d.PlanJson, '$.storyletId'),
         'scene', json_extract(d.RendersJson, '$.scene'),
         'summary', json_extract(d.RendersJson, '$.summary'),
         'positions', json_extract(d.RendersJson, '$.positions')
       ) AS beat
FROM DramaSteps d
WHERE d.SessionId = '{{id}}'
  AND d.RendersJson IS NOT NULL
ORDER BY d.StepIndex, d.Attempt;
