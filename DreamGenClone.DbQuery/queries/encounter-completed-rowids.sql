-- Insertion order (rowid) of the two encounter-completed mappings: an appended rowid means the row
-- was added after the original theme import (i.e. by a later repair), not shipped with the theme.
SELECT rowid, Id, ThemeId, EventId
FROM RPThemeSemanticEventMappings
WHERE lower(EventId) = 'encounter-completed'
ORDER BY rowid;
