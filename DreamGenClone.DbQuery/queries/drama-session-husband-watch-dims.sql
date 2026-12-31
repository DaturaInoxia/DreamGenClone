-- D-613: the husband agent's watching-trait dimensions (voyeurism / attentiveness / exhibitionism) in the committed state snapshots of one session. {{id}} = Drama session GUID. The agent GUID is hardcoded for this analysis (Ken in c1ffadfb). This SQLite build needs dot-quoted path segments, not bracket subscripts.
SELECT StepIndex,
       json_extract(StateJson, '$.agents."e5043e83-e414-4ced-9f79-239623df0ab3".dims."disposition.voyeurism"') AS voyeurism,
       json_extract(StateJson, '$.agents."e5043e83-e414-4ced-9f79-239623df0ab3".dims."disposition.attentiveness"') AS attentiveness,
       json_extract(StateJson, '$.agents."4a3e7417-119a-4a86-a1b0-2284f9032d0b".dims."disposition.exhibitionism"') AS beckyExhibitionism
FROM DramaStateSnapshots
WHERE SessionId = '{{id}}'
ORDER BY StepIndex;