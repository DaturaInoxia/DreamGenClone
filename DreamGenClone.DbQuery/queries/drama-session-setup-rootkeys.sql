-- Top-level SetupJson keys for a session plus genesis seed row.
SELECT (SELECT group_concat(key, ',') FROM json_each(SetupJson)) AS keys FROM DramaSessions WHERE SessionId='{{id}}';
SELECT GenesisCallId, SeedValue FROM DramaGenesisSeeds WHERE SessionId='{{id}}' LIMIT 1;
