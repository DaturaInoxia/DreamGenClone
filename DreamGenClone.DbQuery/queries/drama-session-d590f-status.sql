-- D-590f: session status and head progress.
SELECT SessionId, Status, HeadStepIndex, CreatedUtc, UpdatedUtc
FROM DramaSessions
WHERE SessionId = '{{id}}';
