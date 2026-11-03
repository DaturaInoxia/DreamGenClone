SELECT Name,
       length(PayloadJson) AS PayloadChars,
       substr(PayloadJson, 1, 1500) AS PayloadHead
FROM Scenarios
ORDER BY Name
