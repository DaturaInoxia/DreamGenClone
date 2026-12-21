SELECT Kind, COUNT(*) AS ActiveRows
FROM DramaCatalogEntries
WHERE Status = 'Active'
GROUP BY Kind
ORDER BY Kind;
