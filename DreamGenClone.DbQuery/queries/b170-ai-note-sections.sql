SELECT Section,
       COUNT(*) AS Notes,
       max(substr(Text, 1, 130)) AS TextSample
FROM RPThemeAIGuidanceNotes
GROUP BY Section
ORDER BY Section
