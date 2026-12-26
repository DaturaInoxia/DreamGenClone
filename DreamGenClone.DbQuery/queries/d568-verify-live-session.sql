-- D-568: verify the live harness session landed in the live DB
SELECT s.Id, s.Name, s.SessionType, d.Status, d.ScenarioId
FROM Sessions s LEFT JOIN DramaSessions d ON d.SessionId = s.Id
WHERE s.Id = '170e91a8-3d4f-4198-9ba3-cbeb062fe070';
