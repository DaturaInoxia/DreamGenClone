-- Recent Drama sessions (temporary analysis).
SELECT SessionId, Status, HeadStepIndex, CreatedUtc, UpdatedUtc, length(PinnedCatalogJson) AS PinLen FROM DramaSessions ORDER BY CreatedUtc DESC LIMIT 8;
