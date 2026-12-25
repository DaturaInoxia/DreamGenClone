-- Genesis seed keys, agents' personalities and dyad origins for a session.
SELECT (SELECT group_concat(key, ',') FROM json_each(SeedJson)) AS rootKeys FROM DramaGenesisSeeds WHERE SessionId='{{id}}';
SELECT 'agent' AS which, json_extract(a.value,'$.agentId') AS id, json_extract(a.value,'$.role') AS role, json_extract(a.value,'$.personality') AS personality, json_extract(a.value,'$.presets') AS presets FROM DramaGenesisSeeds g, json_each(json_extract(g.SeedJson,'$.agents')) a WHERE g.SessionId='{{id}}';
