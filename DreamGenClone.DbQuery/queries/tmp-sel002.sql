SELECT e.EventKind, e.CreatedUtc, e.PayloadJson
FROM RolePlayDebugEvents e
WHERE e.SessionId = '1c4895ea-bade-4696-beae-2e480a3ce098'
ORDER BY e.CreatedUtc DESC
LIMIT 6;
