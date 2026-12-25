-- Genesis seed mode/accepted-by for a session.
SELECT SessionId, Mode, AcceptedBy, AcceptedUtc, Status FROM DramaGenesisSeeds WHERE SessionId='{{id}}';
