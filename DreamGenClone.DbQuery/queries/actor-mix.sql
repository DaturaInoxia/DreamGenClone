SELECT json_extract(ix.value, '$.actorName') AS Actor, COUNT(*) AS Turns
FROM Sessions s, json_each(s.PayloadJson, '$.interactions') AS ix
WHERE s.Id = '{{id}}' AND json_extract(ix.value, '$.isExcluded') = 0
GROUP BY Actor
ORDER BY Turns DESC;