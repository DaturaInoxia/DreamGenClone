SELECT Phase, substr(GuidanceText, 1, 400) AS GuidanceHead, substr(DirectiveText, 1, 300) AS DirectiveHead
FROM RPThemePhaseGuidance
WHERE ThemeId = '{{id}}'
ORDER BY CASE Phase WHEN 'Opening' THEN 0 WHEN 'BuildUp' THEN 1 WHEN 'Committed' THEN 2 WHEN 'Approaching' THEN 3 WHEN 'Climax' THEN 4 ELSE 5 END;