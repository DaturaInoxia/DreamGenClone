-- Fix: theme 'infidelity-brief-disappearance-v3' carries [ClimaxMode:multi-encounter] and
-- [Aftermath:husband-contrast] in its phase guidance but has no 'encounter-completed' semantic
-- event mapping. The engine fails fast with MissingEncounterCompletedMapping when the
-- multi-encounter Climax flow initializes, so the session cannot continue.
--
-- The mapping mirrors the one shipped on 'exhibitionism-v2' (the only other theme with a
-- multi-encounter mapping): a neutral, zero-delta boundary marker. It lets the engine resolve
-- the event without perturbing the theme score. Idempotent: inserts only when the theme exists
-- and has no case-insensitive 'encounter-completed' mapping yet.
INSERT INTO RPThemeSemanticEventMappings
    (Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, Description, SortOrder)
SELECT
    'exv3-semencountercompleted',
    t.Id,
    'encounter-completed',
    'neutral',
    0,
    0.85,
    1,
    'encounter_peak_reached',
    'multi-encounter-boundary',
    'A sexual encounter concludes.',
    100
FROM RPThemes t
WHERE t.Id = 'infidelity-brief-disappearance-v3'
  AND NOT EXISTS (
      SELECT 1
      FROM RPThemeSemanticEventMappings m
      WHERE m.ThemeId = t.Id
        AND lower(m.EventId) = 'encounter-completed'
  );
