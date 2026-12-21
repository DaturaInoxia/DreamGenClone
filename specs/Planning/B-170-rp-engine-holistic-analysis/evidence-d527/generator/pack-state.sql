SELECT PackId, PackVersion, PackHash, AppliedUtc, ReportJson
FROM DramaContentPackState
ORDER BY AppliedUtc DESC
LIMIT 1;
