SELECT 'table' AS Kind, m.name AS Id, '' AS Name, '' AS Detail
FROM sqlite_master m
WHERE m.type = 'table' AND (m.name LIKE '%Persona%' OR m.name LIKE '%Intensity%' OR m.name LIKE '%Steering%')
UNION ALL
SELECT 'template-hit', t.Id, t.Name, t.TemplateType FROM Templates t WHERE t.Id LIKE 'e5043e83%'
UNION ALL
SELECT 'theme-profile-hit', p.Id, p.Name, '' FROM RPThemeProfiles p WHERE p.Id = 'b8d7bf4866f24676a468468c55c2b345'
UNION ALL
SELECT 'party-plot', s.Id, 'plot', json_extract(s.PayloadJson, '$.Plot')
FROM Scenarios s WHERE s.Name = 'The Party'
UNION ALL
SELECT 'party-setting', s.Id, 'setting', json_extract(s.PayloadJson, '$.Setting')
FROM Scenarios s WHERE s.Name = 'The Party'
UNION ALL
SELECT 'party-opening', json_extract(o.value, '$.Id'), json_extract(o.value, '$.Title'), json_extract(o.value, '$.Text')
FROM Scenarios s, json_each(s.PayloadJson, '$.Openings') o WHERE s.Name = 'The Party'
UNION ALL
SELECT 'party-character', json_extract(c.value, '$.Name'), 'description', json_extract(c.value, '$.Description')
FROM Scenarios s, json_each(s.PayloadJson, '$.Characters') c WHERE s.Name = 'The Party'
