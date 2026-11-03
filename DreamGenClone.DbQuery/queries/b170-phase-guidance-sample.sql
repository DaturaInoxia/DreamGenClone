SELECT Phase,
       substr(GuidanceText, 1, 420) AS GuidanceHead,
       substr(DirectiveText, 1, 260) AS DirectiveHead
FROM RPThemePhaseGuidance
WHERE ThemeId = 'ntr-open-world'
ORDER BY Phase
