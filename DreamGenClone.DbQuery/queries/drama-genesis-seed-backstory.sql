-- Genesis seed backstory propositions for a session.
SELECT json_extract(b.value,'$.factTypeId') AS factTypeId, json_extract(b.value,'$.reasonId') AS reasonId, json_extract(b.value,'$.agentId') AS agentId FROM DramaGenesisSeeds g, json_each(json_extract(g.SeedJson,'$.backstory')) b WHERE g.SessionId='{{id}}';
