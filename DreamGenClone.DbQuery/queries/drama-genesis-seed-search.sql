-- Occurrences of the history keys in a session's genesis SeedJson.
SELECT SessionId, instr(SeedJson,'om.old-flame') AS oldFlamePos, instr(SeedJson,'origin.her-ex') AS herExPos, instr(SeedJson,'her-ex') AS herExAny, length(SeedJson) AS len FROM DramaGenesisSeeds WHERE SessionId='{{id}}';
