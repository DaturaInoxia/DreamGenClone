SELECT 'scenario' AS Kind, s.Id AS Id, s.Name AS Name,
       json_extract(s.PayloadJson, '$.Setting.TimeFrame') AS Detail
FROM Scenarios s WHERE s.Name = 'The Party'
UNION ALL
SELECT 'scenario-key', s.Id, j.key, substr(CAST(j.value AS TEXT), 1, 160)
FROM Scenarios s, json_each(s.PayloadJson) j WHERE s.Name = 'The Party'
UNION ALL
SELECT 'location', json_extract(l.value, '$.Id'), json_extract(l.value, '$.Name'),
       substr(json_extract(l.value, '$.Description'), 1, 160)
FROM Scenarios s, json_each(s.PayloadJson, '$.Locations') l WHERE s.Name = 'The Party'
UNION ALL
SELECT 'character', json_extract(c.value, '$.Id'), json_extract(c.value, '$.Name'), json_extract(c.value, '$.Role')
FROM Scenarios s, json_each(s.PayloadJson, '$.Characters') c WHERE s.Name = 'The Party'
UNION ALL
SELECT 'character-key', json_extract(c.value, '$.Name'), j.key, substr(CAST(j.value AS TEXT), 1, 160)
FROM Scenarios s, json_each(s.PayloadJson, '$.Characters') c, json_each(c.value) j WHERE s.Name = 'The Party'
UNION ALL
SELECT 'template', t.Id, t.Name, t.TemplateType FROM Templates t
UNION ALL
SELECT 'theme', t.Id, t.Label, t.IsEnabled FROM RPThemes t
UNION ALL
SELECT 'theme-profile', p.Id, p.Name, p.IsDefault FROM RPThemeProfiles p
UNION ALL
SELECT 'theme-profile-assignment', a.ProfileId, a.ThemeId, a.Tier || ' w=' || a.Weight || ' on=' || a.IsEnabled
FROM RPThemeProfileThemeAssignments a
UNION ALL
SELECT 'tone', tp.Id, tp.Name, tp.Intensity FROM ToneProfiles tp
UNION ALL
SELECT 'style', sp.Id, sp.Name, sp.WordTargetMin || '-' || sp.WordTargetMax FROM StyleProfiles sp
UNION ALL
SELECT 'rule-of-thumb', r.Id, r.Phase, substr(r.RuleOfThumbText, 1, 120) FROM PhaseRuleOfThumb r
UNION ALL
SELECT 'climax-beat', b.BeatCode, b.SubBeatName, b.StageNumber || ' ' || b.StageName FROM ClimaxBeatEntries b
UNION ALL
SELECT 'role', r.Id, r.Name, substr(r.Description, 1, 120) FROM RoleDefinitions r
UNION ALL
SELECT 'theme-catalog', tc.Id, tc.Label, tc.Category FROM ThemeCatalog tc
UNION ALL
SELECT 'engine-settings', e.Id, '', substr(e.SettingsJson, 1, 300) FROM ScenarioEngineSettings e
