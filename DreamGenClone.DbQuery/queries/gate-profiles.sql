SELECT gp.Id, gp.Name, gp.IsDefault,
       (SELECT COUNT(*) FROM RPThemeNarrativeGateRules r WHERE r.ProfileId = gp.Id) AS RuleCount
FROM NarrativeGateProfiles gp
ORDER BY gp.IsDefault DESC, gp.Name;