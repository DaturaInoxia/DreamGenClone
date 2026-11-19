-- The delete was withdrawn after the legacy-engine dependency was found; keep the audit copy honest.
UPDATE _RPThemeSemanticEventMappingsBackup
SET BackupReason = 'delete reverted 2026-11-18: row restored byte-identical after RolePlayEngineService.EnsureEncounterCompletedMappingAsync was found to require it for theme infidelity-brief-disappearance-v3; kept as an audit copy'
WHERE Id = 'exv3-semencountercompleted';
