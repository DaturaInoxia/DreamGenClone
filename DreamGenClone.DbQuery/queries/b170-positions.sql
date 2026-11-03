SELECT EscalationTier, Name, substr(ShortDescription, 1, 90) AS ShortDescription
FROM RPPositions
ORDER BY EscalationTier, SortOrder
