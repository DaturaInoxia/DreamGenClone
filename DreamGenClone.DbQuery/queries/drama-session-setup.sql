SELECT substr(ResolvedSetupJson, 1, 1500) AS SetupHead
FROM DramaSessions
WHERE SessionId = '{{id}}';
