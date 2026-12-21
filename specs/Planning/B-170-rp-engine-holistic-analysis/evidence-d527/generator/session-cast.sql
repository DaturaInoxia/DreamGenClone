SELECT DISTINCT AgentId, Role
FROM DramaStateSnapshots,
     json_each(StateJson, '$.agents')
WHERE SessionId = '{{id}}'
ORDER BY AgentId;
