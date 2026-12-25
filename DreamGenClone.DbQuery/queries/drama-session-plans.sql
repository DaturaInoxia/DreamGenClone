-- One JSON object per Drama step carrying the complete plan, for local inspection.
SELECT json_object('step', d.StepIndex,
                   'attempt', d.Attempt,
                   'plan', json(d.PlanJson)) AS beat
FROM DramaSteps d
WHERE d.SessionId = '{{id}}'
ORDER BY d.StepIndex, d.Attempt;
