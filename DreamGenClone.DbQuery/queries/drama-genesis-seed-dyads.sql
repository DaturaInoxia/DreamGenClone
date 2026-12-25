-- Genesis seed dyads' origins and history propositions, plus the seed backstory block, for a session.
SELECT json_extract(d.value,'$.a') AS a, json_extract(d.value,'$.b') AS b, json_extract(d.value,'$.originTypeId') AS originTypeId, json_extract(d.value,'$.historyPropositionIds') AS historyIds FROM DramaGenesisSeeds g, json_each(json_extract(g.SeedJson,'$.dyads')) d WHERE g.SessionId='{{id}}';
