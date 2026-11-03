SELECT Intensity, Name,
       substr(Description, 1, 100) AS DescriptionHead,
       substr(HeatLevelDirective, 1, 120) AS HeatHead,
       substr(FocusDirective, 1, 100) AS FocusHead
FROM ToneProfiles
ORDER BY Intensity
