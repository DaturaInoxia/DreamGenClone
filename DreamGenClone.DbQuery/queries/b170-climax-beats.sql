SELECT StageNumber, StageName, BeatCode, SubBeatName, MinTurnsBeforeAdvance,
       substr(HintsJson, 1, 160) AS HintsHead
FROM ClimaxBeatEntries
ORDER BY StageNumber, BeatCode
