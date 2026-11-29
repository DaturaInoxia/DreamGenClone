SELECT substr(ResolvedSetupJson, 1, 3000) AS SetupHead
FROM DramaSessions
WHERE SessionId = '{{id}}';