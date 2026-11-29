SELECT substr(SeedJson, 1, 2000) AS SeedHead
FROM DramaGenesisSeeds
WHERE SessionId = '{{id}}';